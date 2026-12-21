namespace Waymark.Cli

open System
open System.Diagnostics
open System.IO
open System.Text
open System.Threading
open Markdig
open Markdig.Extensions.AutoIdentifiers
open Markdig.Renderers.Html
open Markdig.Syntax
open Markdig.Syntax.Inlines
open Waymark

module Scan =
    let private gitTimeout = TimeSpan.FromSeconds 30.
    let private maxPageBytes = 1024L * 1024L
    let private utf8 = UTF8Encoding(false, true)

    // Use the commit's object IDs, never paths from a link, as Git arguments.
    let private git (stop: CancellationToken) root args =
        stop.ThrowIfCancellationRequested()
        let start = ProcessStartInfo("git", WorkingDirectory=root, UseShellExecute=false,
                                     RedirectStandardOutput=true, RedirectStandardError=true)
        for key in ["GIT_DIR";"GIT_WORK_TREE";"GIT_INDEX_FILE";"GIT_OBJECT_DIRECTORY";"GIT_COMMON_DIR"] do
            start.Environment.Remove(key) |> ignore
        start.Environment["GIT_TERMINAL_PROMPT"] <- "0"
        start.Environment["GIT_NO_LAZY_FETCH"] <- "1"
        start.ArgumentList.Add "--no-replace-objects"
        start.ArgumentList.Add "-c"
        start.ArgumentList.Add "protocol.allow=never"
        for arg in args do start.ArgumentList.Add arg
        use child = Process.Start start
        use bytes = new MemoryStream()
        let output = child.StandardOutput.BaseStream.CopyToAsync bytes
        let errors = child.StandardError.ReadToEndAsync()
        use deadline = CancellationTokenSource.CreateLinkedTokenSource(stop)
        deadline.CancelAfter gitTimeout
        try
            child.WaitForExitAsync(deadline.Token).GetAwaiter().GetResult()
        with :? OperationCanceledException ->
            try child.Kill true with :? InvalidOperationException -> ()
            child.WaitForExit()
            output.GetAwaiter().GetResult()
            errors.GetAwaiter().GetResult() |> ignore
            stop.ThrowIfCancellationRequested()
            raise (IOException "Git timed out.")
        output.GetAwaiter().GetResult()
        errors.GetAwaiter().GetResult() |> ignore
        if child.ExitCode <> 0 then raise (IOException "Cannot read Git objects. Check the local repository and revision.")
        utf8.GetString(bytes.ToArray())

    let private entry (row:string) =
        match row.Split('\t',2) with
        | [|header; path|] ->
            let value =
                match header.Split(' ',StringSplitOptions.RemoveEmptyEntries) with
                | [|"040000";"tree";_;_|] -> Entry.Folder
                | [|("100644" | "100755");"blob";oid;size|] -> Entry.Document (oid,Int64.Parse size)
                | _ -> Entry.Indirect
            path,value
        | _ -> raise (IOException "Malformed Git tree entry.")

    let private parser = MarkdownPipelineBuilder().UsePipeTables().UsePreciseSourceLocation().Build()
    let private headingParser =
        MarkdownPipelineBuilder().UsePipeTables().UseAutoIdentifiers(AutoIdentifierOptions.GitHub).Build()

    // Adjust only the two introductory headings for screen readers and Word.
    // The print template uses level two to start each task on a new page.
    let screenManual (source:string) =
        let document = Markdown.Parse(source,headingParser)
        let headings = document.Descendants<HeadingBlock>() |> Seq.toList
        let intro =
            headings |> List.takeWhile (fun h -> h.Level <> 2)
            |> List.filter (fun h -> h.Level = 3) |> List.map (fun h -> h.Line)
        let lines = source.Split('\n')
        let screen =
            lines |> Array.mapi (fun i line -> if List.contains i intro then line.Substring(1) else line)
            |> String.concat "\n"
        let text (span:ContainerInline) =
            span.Descendants<LiteralInline>() |> Seq.map (fun t -> t.Content.ToString()) |> String.concat ""
        let outline =
            [ for h in headings do
                let level = if List.contains h.Line intro then 2 else h.Level
                yield h.Span.Start, ManualOutline.Heading (level,h.GetAttributes().Id,text h.Inline)
              for link in document.Descendants<LinkInline>() do
                if not (isNull link.Url) && link.Url.StartsWith('#') then
                    yield link.Span.Start, ManualOutline.Link (link.Url.Substring(1),text link) ]
            |> List.sortBy fst |> List.map snd
        screen,outline

    let headingIds (text: string) =
        Markdown.Parse(text,headingParser).Descendants<HeadingBlock>()
        |> Seq.choose (fun heading -> Option.ofObj (heading.GetAttributes().Id))
        |> Set.ofSeq

    let private resolveLink tree page headings (url: string) =
        let index = url.IndexOf '#'
        let target =
            if Option.isSome headings && (index = 0 || (index > 0 && url[0] = '?')) then
                Finding.Present page
            else Routes.resolve tree page url
        let fragment =
            match headings, target with
            | _ when index < 0 -> Fragment.None
            | Some lookup, Finding.Present path ->
                match Routes.fragmentId (url.Substring(index+1)) with
                | None -> Fragment.Unavailable "empty or malformed fragment"
                | Some id when Routes.validPage path -> Routes.heading id (lookup path)
                | Some _ -> Fragment.Unavailable "target is not a Markdown page"
            | _ -> Fragment.Unchecked
        target,fragment

    let inspectWith headings tree page source =
        let doc = Markdown.Parse(source,parser)
        let links =
            doc.Descendants<LinkInline>()
            |> Seq.map (fun link ->
                let url = Option.ofObj link.Url |> Option.defaultValue ""
                let target,fragment = resolveLink tree page headings url
                { Page=page; Line=link.Line+1; Target=target; Fragment=fragment })
            |> List.ofSeq
        PageResult.Inspected (page,links)

    let inspect tree page source = inspectWith None tree page source

    let private readBlob stop root tree page =
        match Map.tryFind page tree with
        | None -> Error "missing page"
        | Some Entry.Indirect | Some Entry.Folder ->
            Error (if Routes.validPage page then "expected a regular Markdown blob" else "expected a regular index blob")
        | Some (Entry.Document (_,size)) when size > maxPageBytes ->
            Error (if Routes.validPage page then "page exceeds 1 MiB" else "index exceeds 1 MiB")
        | Some (Entry.Document (oid,_)) ->
            try
                let text = git stop root ["cat-file";"blob";oid]
                Ok (text.TrimStart('\uFEFF'))
            with
            | :? DecoderFallbackException -> Error "invalid UTF-8"
            | :? IOException -> Error "unreadable blob"

    let scan stop root revision pages checkHeadings requests =
        let sha = (git stop root ["rev-parse";"--verify";revision+"^{commit}"]).Trim()
        let tree =
            (git stop root ["ls-tree";"-r";"-t";"-z";"-l";"--full-tree";sha]).Split('\000',StringSplitOptions.RemoveEmptyEntries)
            |> Seq.map entry |> Map.ofSeq |> Map.add "" Entry.Folder
        let read = readBlob stop root tree
        // One cache per snapshot. A linked page contributes identifiers, never more links.
        let cache = Collections.Generic.Dictionary<string,Result<Set<string>,string>>()
        let lookup page text path =
            match cache.TryGetValue path with
            | true, ids -> ids
            | false, _ ->
                let ids = (if page = path then Ok text else read path) |> Result.map headingIds
                cache.Add(path,ids)
                ids
        let inspectPage page =
            match read page with
            | Error why -> PageResult.Unavailable(page,why)
            | Ok text ->
                inspectWith (if checkHeadings then Some (lookup page text) else None) tree page text
        let inspected = List.map inspectPage pages
        sha, inspected, List.map (Evidence.verify stop read inspected) requests

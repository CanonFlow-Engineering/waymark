namespace Waymark.Cli

open Argu
open System
open System.IO
open System.Text.Json
open System.Threading
open Waymark

[<RequireQualifiedAccess>]
type CheckArgs =
    | [<Unique>] Repo of directory:string
    | [<Unique>] Revision of sha:string
    | [<Mandatory>] Page of path:string
    | [<Unique>] Headings
    | Bind of index:string * pointer:string * file:string
    interface IArgParserTemplate with
        member x.Usage =
            match x with
            | CheckArgs.Repo _ -> "Local repository directory. Defaults to the current directory."
            | CheckArgs.Revision _ -> "Full commit ID. Defaults to HEAD."
            | CheckArgs.Page _ -> "Repository-relative Markdown file. Repeat for more pages."
            | CheckArgs.Headings -> "Check local Markdown fragments against Markdig GitHub heading IDs."
            | CheckArgs.Bind _ -> "Compare a linked JSON index value at a JSON pointer with the SHA-256 of a local file. Repeat for different pointers."

[<RequireQualifiedAccess>]
type ManualArgs =
    | [<Mandatory; Unique>] Output of path:string
    | [<Unique>] Docker
    interface IArgParserTemplate with
        member x.Usage =
            match x with
            | ManualArgs.Output _ -> "New manual file. Choose Markdown (.md), HTML (.html), Word (.docx), LaTeX (.tex) or PDF (.pdf)."
            | ManualArgs.Docker -> "Use the cached Pandoc and LaTeX image offline instead of local tools."

[<RequireQualifiedAccess>]
type Command =
    | [<CliPrefix(CliPrefix.None)>] Check of ParseResults<CheckArgs>
    | [<CliPrefix(CliPrefix.None)>] Manual of ParseResults<ManualArgs>
    interface IArgParserTemplate with
        member x.Usage =
            match x with
            | Command.Check _ -> "Inspect local Markdown paths in a committed tree. Write JSON."
            | Command.Manual _ -> "Export the bundled user manual. All formats except Markdown use Pandoc."

module Program =
    let private invalidUsage = 64
    let private unavailable = 3
    let private interrupted = 130

    let private validRevision (revision: string) =
        let sha1Width, sha256Width = 40, 64
        revision = "HEAD"
        || ((revision.Length = sha1Width || revision.Length = sha256Width)
            && Seq.forall Uri.IsHexDigit revision)

    let private describe observation =
        let status,path =
            match observation.Target with
            | Finding.Present path -> "present",path
            | Finding.Absent path -> "absent",path
            | Finding.MachineLocal -> "absolute-or-local",""
            | Finding.Outside -> "outside",""
            | Finding.Unsupported -> "unchecked",""
            | Finding.External -> "external",""
        {| line=observation.Line; status=status; path=path; fragmentUnchecked=observation.HasFragment |}

    let private describeLink observation =
        let path = describe observation
        let heading,fragment,reason,uncheckedFragment =
            match observation.Fragment with
            | Fragment.None -> "none","","",false
            | Fragment.Unchecked -> "unchecked","","",true
            | Fragment.Unavailable why -> "unavailable","",why,true
            | Fragment.Found id -> "found",id,"",false
            | Fragment.Missing id -> "missing",id,"",false
        {| path with fragmentUnchecked=uncheckedFragment; heading=heading; fragment=fragment; reason=reason |}

    let private describeBinding binding =
        let status,expected,actual,reason =
            match binding.Digest with
            | Digest.Matched sha -> "matched",sha,sha,""
            | Digest.Mismatch (expected,actual) -> "mismatch",expected,actual,""
            | Digest.Unavailable why -> "unavailable","","",why
        {| index=binding.Index; pointer=binding.Pointer; status=status; expectedSha256=expected
           actualSha256=actual; reason=reason |}

    let private report sha pages headings bindings =
        let label,exit =
            match Routes.assessAll pages bindings with
            | Assessment.Complete -> "complete",0
            | Assessment.Broken -> "broken",1
            | Assessment.Incomplete -> "incomplete",2
        let rows describe =
            pages |> List.map (fun result ->
                let path,links,reason =
                    match result with
                    | PageResult.Unavailable (path,why) -> path,[],why
                    | PageResult.Inspected (path,links) -> path,List.map describe links,""
                {| page=path; links=links; unavailable=reason |})
        let serialize receipt =
            JsonSerializer.Serialize(receipt,JsonSerializerOptions(WriteIndented=true)),exit
        if not headings && List.isEmpty bindings then
            serialize {| schema="waymark-paths/0.1"; revision=sha; result=label; pages=rows describe
                         limits=["local path presence only";"no heading, remote or semantic checks"] |}
        else
            serialize {| schema="waymark-check/0.2"; revision=sha; result=label; pages=rows describeLink
                         headingProfile=(if headings then "markdig-0.41.3-github" else "disabled")
                         bindings=List.map describeBinding bindings
                         limits=["no remote or semantic checks";"digest equality cannot prove provenance"] |}

    let run (stop: CancellationToken) argv (stdout:TextWriter) (stderr:TextWriter) =
        let parser = ArgumentParser.Create<Command>(programName="waymark")
        let reject code message = stderr.WriteLine(string message); code
        try
            let args = parser.ParseCommandLine(inputs=argv,raiseOnUsage=true)
            match args.GetSubCommand() with
            | Command.Manual options ->
                match Manual.export stop (options.GetResult ManualArgs.Output) (options.Contains ManualArgs.Docker) with
                | Ok path -> stdout.WriteLine path; 0
                | Error (Manual.Usage message) -> reject invalidUsage message
                | Error (Manual.Export message) -> reject unavailable message
            | Command.Check options ->
                let repo = options.GetResult(CheckArgs.Repo,defaultValue=".")
                let revision = options.GetResult(CheckArgs.Revision,defaultValue="HEAD")
                let pages = options.GetResults CheckArgs.Page
                let headings = options.Contains CheckArgs.Headings
                let requests = options.GetResults CheckArgs.Bind
                let selectors = requests |> List.map (fun (index,pointer,_) -> index,pointer)
                if not (validRevision revision) then
                    reject invalidUsage "Expected a full commit ID."
                elif String.IsNullOrWhiteSpace repo || pages.IsEmpty || not (List.forall Routes.validPage pages) then
                    reject invalidUsage "Specify a repository and one or more relative .md pages."
                elif not (List.forall Evidence.validRequest requests) || List.distinct selectors <> selectors then
                    reject invalidUsage "Each --bind needs a relative .json index, a unique JSON pointer and a local file."
                else
                    let sha,results,bindings = Scan.scan stop repo revision (List.distinct pages) headings requests
                    let json,exit = report sha results headings bindings
                    stop.ThrowIfCancellationRequested()
                    stdout.WriteLine json
                    exit
        with
        | :? ArguParseException as ex when ex.ErrorCode=ErrorCode.HelpText ->
            stdout.WriteLine ex.Message
            if Array.tryHead argv = Some "manual" then
                // Keep the image digest on one line for the shell.
                stdout.WriteLine $"Cache the optional image once with the following command.\n\ndocker pull {Manual.image}"
            0
        | :? ArguParseException as ex -> reject invalidUsage ex.Message
        | :? OperationCanceledException -> reject interrupted "Cancelled."
        | :? IOException as ex -> reject unavailable ex.Message
        | :? System.ComponentModel.Win32Exception -> reject unavailable "Cannot start Git in this directory."
        | :? System.Text.DecoderFallbackException -> reject unavailable "Git tree contains invalid UTF-8."

    [<EntryPoint>]
    let main argv =
        use stop = new CancellationTokenSource()
        let handler = ConsoleCancelEventHandler(fun _ e ->
            e.Cancel <- true
            stop.Cancel())
        Console.CancelKeyPress.AddHandler handler
        try run stop.Token argv Console.Out Console.Error
        finally Console.CancelKeyPress.RemoveHandler handler

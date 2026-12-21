namespace Waymark.Cli

open System
open System.Diagnostics
open System.IO
open System.Reflection
open System.Threading

/// The manual and its template travel with the CLI. Repository content never reaches the renderer.
module Manual =
    type Failure = Usage of string | Export of string
    type private Format = Markdown | Latex | Pdf | Html | Docx

    let image = "pandoc/latex@sha256:505c16cb042a5cb2e7825da6ea7368278e8eb8fc3aff06062e80f790ca00dec8"

    let private format (path:string) =
        match Path.GetExtension(path).ToLowerInvariant() with
        | ".md" -> Some Markdown
        | ".tex" -> Some Latex
        | ".pdf" -> Some Pdf
        | ".html" -> Some Html
        | ".docx" -> Some Docx
        | _ -> None

    let private materialize directory name =
        use resource = Assembly.GetExecutingAssembly().GetManifestResourceStream("Waymark." + name)
        if isNull resource then raise (IOException $"Missing bundled resource: {name}.")
        use file = File.Create(Path.Combine(directory,name))
        resource.CopyTo file

    let private render (stop:CancellationToken) directory docker options =
        let tool = if docker then "docker" else "pandoc"
        let start = ProcessStartInfo(tool, WorkingDirectory=directory, UseShellExecute=false,
                                     RedirectStandardError=true, RedirectStandardOutput=true)
        let add arguments = List.iter start.ArgumentList.Add arguments
        if docker then
            add [ "run"; "--rm"; "--pull=never"; "--network=none"
                  "--volume"; directory + ":/data"; "--workdir"; "/data"; image ]
        add [ "--from=gfm"; "--standalone"; "--no-highlight"; "--fail-if-warnings" ]
        add options
        add ["manual.md"]
        use child = new Process(StartInfo=start)
        try child.Start() |> ignore
        with :? System.ComponentModel.Win32Exception ->
            raise (IOException $"Cannot start {tool}. Install it and check PATH.")
        let errors = child.StandardError.ReadToEndAsync()
        let output = child.StandardOutput.BaseStream.CopyToAsync Stream.Null
        use deadline = CancellationTokenSource.CreateLinkedTokenSource stop
        deadline.CancelAfter(TimeSpan.FromSeconds 90.)
        try child.WaitForExitAsync(deadline.Token).GetAwaiter().GetResult()
        with :? OperationCanceledException ->
            try child.Kill true with :? InvalidOperationException -> ()
            child.WaitForExit()
            stop.ThrowIfCancellationRequested()
            raise (IOException "Manual export timed out.")
        output.GetAwaiter().GetResult()
        let diagnostic = errors.GetAwaiter().GetResult().Trim()
        if child.ExitCode <> 0 then
            raise (IOException $"{tool} exited with code {child.ExitCode}. {diagnostic}")

    let private build stop folder docker kind =
        materialize folder "manual.md"
        let source = Path.Combine(folder,"manual.md")
        let convert filename options =
            render stop folder docker (options @ ["--output=" + filename])
            Path.Combine(folder,filename)
        match kind with
        | Markdown -> source,[]
        | Latex | Pdf ->
            materialize folder "manual.latex"
            let print = ["--to=latex"; "--template=manual.latex"; "--shift-heading-level-by=-1"]
            if kind = Latex then convert "manual.tex" print,[]
            else convert "manual.pdf" (print @ ["--pdf-engine=pdflatex"; "--pdf-engine-opt=-no-shell-escape"]),[]
        | Html | Docx ->
            let screen,expected = File.ReadAllText source |> Scan.screenManual
            File.WriteAllText(source,screen)
            if kind = Docx then convert "manual.docx" ["--to=docx"],expected
            else
                materialize folder "layout.html"
                convert "manual.html" ["--to=html5"; "--template=layout.html"; "--metadata=pagetitle:Waymark"],expected

    let private validate kind (file:Stream) =
        let signature =
            match kind with
            | Markdown -> "# Waymark"
            | Latex -> "\\documentclass"
            | Pdf -> "%PDF-"
            | Html -> "<!DOCTYPE html>"
            | Docx -> "PK\003\004"
        let expected = Text.Encoding.ASCII.GetBytes signature
        let actual = Array.zeroCreate expected.Length
        if file.Length <= int64 expected.Length then raise (IOException "Incomplete manual output.")
        file.ReadExactly(actual,0,actual.Length)
        if actual <> expected then raise (IOException "Unexpected manual output format.")
        file.Position <- 0L

    // CreateNew reserves the destination even if two exporters passed the initial check.
    let private publish (stop:CancellationToken) kind (source,outline) (target:string) =
        use input = File.OpenRead source
        validate kind input
        match kind with
        | Html -> ManualReader.validate ManualReader.html outline input
        | Docx -> ManualReader.validate ManualReader.docx outline input
        | Markdown | Latex | Pdf -> ()
        input.Position <- 0L
        stop.ThrowIfCancellationRequested()
        let file = File.Open(target, FileMode.CreateNew, FileAccess.Write, FileShare.None)
        try
            use output = file
            input.CopyTo output
            stop.ThrowIfCancellationRequested()
        with _ ->
            File.Delete target
            reraise()

    let export (stop:CancellationToken) output docker =
        stop.ThrowIfCancellationRequested()
        try
            match format output with
            | None -> Error (Usage "Use --output with .md, .html, .docx, .tex or .pdf.")
            | Some Markdown when docker -> Error (Usage "--docker requires .html, .docx, .tex or .pdf output.")
            | Some kind ->
                let target = Path.GetFullPath output
                if File.Exists target || Directory.Exists target then
                    Error (Export "Output already exists. Choose a new filename.")
                elif not (Directory.Exists(Path.GetDirectoryName target)) then
                    Error (Export "Create the output directory first.")
                else
                    let scratch = Directory.CreateTempSubdirectory "waymark-manual-"
                    try
                        let source = build stop scratch.FullName docker kind
                        publish stop kind source target
                        Ok target
                    finally
                        scratch.Delete true
        with
        | :? ArgumentException as ex -> Error (Usage ex.Message)
        | :? UnauthorizedAccessException as ex -> Error (Export ex.Message)
        | :? IOException as ex -> Error (Export ex.Message)

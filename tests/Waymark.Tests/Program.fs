module Waymark.Tests.Program

open System
open System.IO
open Expecto
open Waymark
open Waymark.Cli

let tree =
    [ "", Entry.Folder
      "docs", Entry.Folder
      "README.md", Entry.Document("a",12L)
      "docs/one.md", Entry.Document("b",10L)
      "docs/a b.md", Entry.Document("c",20L)
      "docs/தமிழ்.md", Entry.Document("d",20L)
      "docs/symlink.md", Entry.Indirect ]
    |> Map.ofList

let page = "docs/one.md"
let scan = Scan.inspect tree page

let observe text =
    match scan text with
    | PageResult.Inspected (_,rows) -> rows
    | PageResult.Unavailable (_,why) -> failtest why

let route name url expected =
    testCase name <| fun _ -> Expect.equal (Routes.resolve tree page url) expected url

let command argv =
    use stdout = new StringWriter()
    use stderr = new StringWriter()
    let exit = Program.run Threading.CancellationToken.None argv stdout stderr
    exit,stdout.ToString(),stderr.ToString()

[<Tests>]
let paths = testList "routes" [
    route "same folder" "./one.md" (Finding.Present page)
    route "parent" "../README.md" (Finding.Present "README.md")
    route "root directory" "../" (Finding.Present "")
    route "directory" "." (Finding.Present "docs")
    route "do not reinterpret file as directory" "one.md/" (Finding.Absent "docs/one.md/")
    route "case sensitive" "One.md" (Finding.Absent "docs/One.md")
    route "escape root" "../../outside" Finding.Outside
    route "encoded escape" "%2e%2e/%2E%2E/etc" Finding.Outside
    route "decode exactly once" "a%2520b.md" (Finding.Absent "docs/a%20b.md")
    route "encoded space" "a%20b.md" (Finding.Present "docs/a b.md")
    route "unicode" "தமிழ்.md" (Finding.Present "docs/தமிழ்.md")
    route "query and fragment" "one.md?lang=en#start" (Finding.Present page)
    route "file URL" "FiLe:///private/x" Finding.MachineLocal
    route "absolute path" "/home/example/book" Finding.MachineLocal
    route "drive letter" "C:/notes/secret" Finding.MachineLocal
    route "symlink" "symlink.md" Finding.Unsupported
    route "bad percent" "%ZZ" Finding.Unsupported
    route "control byte" "evil%00.md" Finding.Unsupported
    route "fragment only" "#target" Finding.Unsupported
    route "remote" "https://example.invalid" Finding.External
    route "unrecognized protocol" "custom://store" Finding.Unsupported
]

[<Tests>]
let markdown = testList "Markdown and scope" [
    testCase "ignore examples" <| fun _ ->
        let text = "~~~md\n[skip](/home/x)\n~~~\n\n" + string (char 96) + "[skip](gone)" + string (char 96)
        Expect.isEmpty (observe text) "Code is inert"
    testCase "reference targets" <| fun _ ->
        let observed = observe "[label][ref]\n\n[ref]: ../README.md"
        Expect.equal (List.map _.Target observed) [Finding.Present "README.md"] "Resolve reference definitions"
    testCase "table links and line numbers" <| fun _ ->
        let observed = observe "| Source |\n| --- |\n| [pin](missing.json) |"
        Expect.equal (List.map (fun x -> x.Line,x.Target) observed) [3,Finding.Absent "docs/missing.json"] "Original line"
    testCase "fragment limitation" <| fun _ ->
        let observed = observe "\n\n[link](one.md#late)"
        Expect.equal (List.map (fun (o: Observation) -> o.HasFragment) observed) [true] "No heading verification by default"
    testCase "external only" <| fun _ ->
        Expect.equal (Routes.assess [scan "[x](https://example.invalid)"]) Assessment.Incomplete "No local paths"
    testCase "empty run" <| fun _ -> Expect.equal (Routes.assess []) Assessment.Incomplete "No pages"
    testCase "missing page with a good page" <| fun _ ->
        let result = Routes.assess [scan "[x](one.md)"; PageResult.Unavailable("absent.md","missing")]
        Expect.equal result Assessment.Incomplete "No silent omissions"
    testCase "retain a known failure with missing evidence" <| fun _ ->
        let result = Routes.assess [scan "[x](missing)"; PageResult.Unavailable("no.md","missing")]
        Expect.equal result Assessment.Broken "Failure takes precedence"
    testCase "all present" <| fun _ ->
        Expect.equal (Routes.assess [scan "![diagram](one.md)"]) Assessment.Complete "Image destinations count"
    testCase "one absolute path in a valid guide" <| fun _ ->
        Expect.equal (Routes.assess [scan "[x](one.md) [y](file:///private/x)"]) Assessment.Broken "No local references"
    testCase "reject invalid page input" <| fun _ ->
        for p in ["../README.md";".";"";"/home/notes.md";"README.json";"x//d.md";"x\ny.md"] do
            Expect.isFalse (Routes.validPage p) "Invalid input"
    testCase "valid page" <| fun _ -> Expect.isTrue (Routes.validPage "docs/My notes.md") "Spaces"
]

[<Tests>]
let cli = testList "CLI" [
    testCase "pre-cancelled read" <| fun _ ->
        let stopped = Threading.CancellationToken(true)
        use stdout = new StringWriter()
        let code = Program.run stopped [|"check";"--page";"README.md"|] stdout TextWriter.Null
        Expect.equal (code,stdout.ToString()) (130,"") "Cancellation cannot grant a result"
    testCase "help" <| fun _ ->
        let code,outText,_ = command [|"check";"--help"|]
        Expect.equal code 0 "Help"
        Expect.stringContains outText "--page" "Option"
    testCase "missing page option" <| fun _ ->
        let code,_,_ = command [|"check"|]
        Expect.equal code 64 "Usage"
    testCase "invalid root" <| fun _ ->
        let code,_,_ = command [|"check";"--repo";"missing-repository";"--page";"README.md"|]
        Expect.equal code 3 "Unavailable Git"
    testCase "reject Git options as revision" <| fun _ ->
        let code,_,_ = command [|"check";"--revision";"HEAD~1";"--page";"README.md"|]
        Expect.equal code 64 "Restricted revision"
    testCase "duplicate repository" <| fun _ ->
        let code,_,_ = command [|"check";"--repo";".";"--repo";".";"--page";"README.md"|]
        Expect.equal code 64 "Duplicate"
]

let private withManualDirectory assertion =
    let directory = Directory.CreateTempSubdirectory "waymark-export-test-"
    try assertion (fun (name:string) -> Path.Combine(directory.FullName,name))
    finally directory.Delete true

[<Tests>]
let manual = testList "User manual" [
    testCase "help includes formats and cache command" <| fun _ ->
        let code,text,errors = command [|"manual";"--help"|]
        Expect.equal (code,errors) (0,"") "Help"
        for part in ["--output";".md";".tex";".pdf";".html";".docx";"--docker";"docker pull " + Manual.image] do
            Expect.stringContains text part "Export options"
    testCase "only one output" <| fun _ ->
        let code,_,_ = command [|"manual";"--output";"a.md";"--output";"b.md"|]
        Expect.equal code 64 "Duplicate option"
    testCase "output required" <| fun _ ->
        let code,_,_ = command [|"manual"|]
        Expect.equal code 64 "Missing output"
    testCase "no arbitrary converter input" <| fun _ ->
        let code,_,_ = command [|"manual";"--input";"README.md";"--output";"out.tex"|]
        Expect.equal code 64 "Bundled documents only"
    testCase "unknown extension" <| fun _ ->
        let code,_,_ = command [|"manual";"--output";"manual.rtf"|]
        Expect.equal code 64 "Unsupported format"
    for ext in [".html";".DOCX"] do
        testCase ("preflight and cancellation for " + ext) <| fun _ ->
            withManualDirectory <| fun path ->
                let target = path ("Guide தமிழ்" + ext)
                let args = [|"manual";"--output";target|]
                let stopped = Threading.CancellationToken(true)
                let code = Program.run stopped args TextWriter.Null TextWriter.Null
                Expect.equal (code,File.Exists target) (130,false) "Cancel before running a converter"
                File.WriteAllText(target,"before")
                for options in [args; Array.append args [|"--docker"|]] do
                    let exit,text,_ = command options
                    Expect.equal (exit,text,File.ReadAllText target) (3,"","before") "Never replace an existing file"
                let exit,_,err = command [|"manual";"--output";path ("absent/guide" + ext)|]
                Expect.equal exit 3 "Missing parent"
                Expect.stringContains err "directory" "Fail before conversion"
    testCase "Markdown does not use a renderer" <| fun _ ->
        let code,_,_ = command [|"manual";"--docker";"--output";"example.md"|]
        Expect.equal code 64 "Incompatible switch"
    testCase "export bundled guide to a path with spaces" <| fun _ ->
        withManualDirectory <| fun path ->
            let target = path "Guide தமிழ்.MD"
            let code,text,errors = command [|"manual";"--output";target|]
            Expect.equal (code,text.TrimEnd(),errors) (0,target,"") "Print the output path"
            let guide = File.ReadAllText target
            Expect.stringContains guide "# Waymark user manual" "Bundled document"
            Expect.stringContains guide "waymark manual --output waymark.pdf" "PDF example"
    testCase "never replace an existing destination" <| fun _ ->
        withManualDirectory <| fun path ->
            let target = path "notes.md"
            File.WriteAllText(target,"original")
            let code,text,_ = command [|"manual";"--output";target|]
            Expect.equal (code,text,File.ReadAllText target) (3,"","original") "Keep original bytes"
    testCase "refuse missing directories" <| fun _ ->
        withManualDirectory <| fun path ->
            let target = path "absent/guide.pdf"
            let code,text,errors = command [|"manual";"--output";target|]
            Expect.equal (code,text,File.Exists target) (3,"",false) "No file"
            Expect.stringContains errors "directory" "Report the missing directory before conversion"
    testCase "cancel before export" <| fun _ ->
        withManualDirectory <| fun path ->
            let target = path "manual.md"
            let stopped = Threading.CancellationToken(true)
            let code = Program.run stopped [|"manual";"--output";target|] TextWriter.Null TextWriter.Null
            Expect.equal (code,File.Exists target) (130,false) "No partial manual"
]

let private checkedLink lookup url =
    Scan.inspectWith (Some lookup) tree page ("[inspect](" + url + ")")

let private firstLink = function
    | PageResult.Inspected (_, [row]) -> row
    | _ -> failtest "Expected exactly one link"

[<Tests>]
let headings =
    let ids = Scan.headingIds "## Café **Now**!\n\nRepeat\n---\n## Repeat\n~~~\n# Fake\n~~~"
    let lookup = function
        | "README.md" -> Ok ids
        | "docs/one.md" -> Ok (Set.singleton "here")
        | _ -> Error "invalid UTF-8"
    let verify name url fragment assessment =
        testCase name <| fun _ ->
            let result = checkedLink lookup url
            Expect.equal ((firstLink result).Fragment,Routes.assess [result]) (fragment,assessment) url
    testList "Heading identifiers" [
        verify "same page" "#here" (Fragment.Found "here") Assessment.Complete
        verify "same page query" "?edition=two#here" (Fragment.Found "here") Assessment.Complete
        verify "encoded Unicode" "../README.md#caf%C3%A9-now" (Fragment.Found "café-now") Assessment.Complete
        verify "duplicate Setext heading" "../README.md#repeat-1" (Fragment.Found "repeat-1") Assessment.Complete
        verify "fragment matches case exactly" "../README.md#Repeat" (Fragment.Missing "Repeat") Assessment.Broken
        verify "ignore fenced headings" "../README.md#fake" (Fragment.Missing "fake") Assessment.Broken
        verify "renamed" "#old" (Fragment.Missing "old") Assessment.Broken
        verify "unreadable target" "a%20b.md#here" (Fragment.Unavailable "invalid UTF-8") Assessment.Incomplete
        verify "bad escape" "#a%zz" (Fragment.Unavailable "empty or malformed fragment") Assessment.Incomplete
        verify "folder" "../#here" (Fragment.Unavailable "target is not a Markdown page") Assessment.Incomplete
        verify "file missing" "gone.md#here" Fragment.Unchecked Assessment.Broken
        testCase "no external or indirect reads" <| fun _ ->
            let inspect = checkedLink (fun _ -> failtest "unexpected lookup")
            let rows = ["https://example.invalid/a#x";"symlink.md#x";"file:///private#x"]
            Expect.all (List.map (inspect >> firstLink) rows) (fun r -> r.Fragment=Fragment.Unchecked) "No lookup"
    ]

[<Tests>]
let bindings =
    let sha = String.replicate 64 "a"
    let index = """{"items":[{"a/b":{"~":"%s"}}]}""".Replace("%s",sha.ToUpperInvariant())
    let valid = scan "[x](one.md)"
    let combine digest pages =
        Routes.assessAll pages [{Index="index.json"; Pointer="/sha256"; Digest=digest}]
    let bad name path json =
        testCase name <| fun _ -> Expect.isError (Evidence.readExpected path json) "No usable digest"
    let usage name args =
        testCase name <| fun _ ->
            let code,outText,_ = command (Array.append [|"check";"--page";"README.md"|] args)
            Expect.equal (code,outText) (64,"") "Invalid usage must precede Git access"
    testList "Evidence bindings" [
        testCase "object, array and pointer escapes" <| fun _ ->
            Expect.equal (Evidence.readExpected "/items/0/a~1b/~0" index) (Ok sha) "Normalize the digest"
        bad "duplicate keys" "/a" ("{\"a\":\""+sha+"\",\"a\":\""+sha+"\"}")
        bad "missing pointer" "/absent" index
        bad "invalid JSON" "/a" "{"
        bad "numeric digest" "/a" "{\"a\":0}"
        bad "invalid digest size" "/a" "{\"a\":\"abcd\"}"
        bad "non-hex digest" "/a" ("{\"a\":\""+String.replicate 64 "z"+"\"}")
        bad "ambiguous array index" "/items/00/a~1b/~0" index
        testCase "unlinked index is never opened" <| fun _ ->
            let result = Evidence.verify Threading.CancellationToken.None (fun _ -> failtest "read") [valid] ("other.json","/x","ignored")
            Expect.equal (combine result.Digest [valid]) Assessment.Incomplete "No implicit evidence"
        testCase "digest alone cannot repair a link" <| fun _ ->
            Expect.equal (combine (Digest.Matched sha) [scan "[missing](gone)"]) Assessment.Broken "Retain failure"
        testCase "digest mismatch wins over an unavailable page" <| fun _ ->
            let missing = PageResult.Unavailable("missing.md","absent")
            Expect.equal (combine (Digest.Mismatch(sha,String.replicate 64 "b")) [missing]) Assessment.Broken "Keep mismatch"
        usage "invalid pointer" [|"--bind";"x.json";"~";"file"|]
        usage "invalid escape" [|"--bind";"x.json";"/~3";"file"|]
        usage "outside index" [|"--bind";"../x.json";"/hash";"file"|]
        usage "missing file argument" [|"--bind";"x.json";"/hash"|]
        usage "ambiguous request" [|"--bind";"x.json";"/a";"x";"--bind";"x.json";"/a";"y"|]
        usage "duplicate heading flag" [|"--headings";"--headings"|]
    ]

let private withExample assertion =
    let directory = Directory.CreateTempSubdirectory("waymark test ")
    let path name = Path.Combine(directory.FullName,name)
    let git args =
        let start = Diagnostics.ProcessStartInfo("git", WorkingDirectory=directory.FullName,
                                               UseShellExecute=false,RedirectStandardError=true)
        for key in ["GIT_DIR";"GIT_WORK_TREE";"GIT_INDEX_FILE";"GIT_OBJECT_DIRECTORY";"GIT_COMMON_DIR"] do
            start.Environment.Remove(key) |> ignore
        for arg in args do start.ArgumentList.Add arg
        use child = Diagnostics.Process.Start start
        let errors = child.StandardError.ReadToEnd()
        child.WaitForExit()
        if child.ExitCode <> 0 then failtest errors
    let commit () =
        git ["add";"--";"guide.md";"index.json"]
        git ["-c";"user.name=Waymark test";"-c";"user.email=test@localhost.invalid"
             "commit";"--quiet";"--no-gpg-sign";"-m";"Test input"]
    let run () =
        let code,output,errors =
            command [|"check";"--repo";directory.FullName;"--page";"guide.md";"--headings"
                      "--bind";"index.json";"/example/sha256";path "sample.txt"|]
        if output = "" then failtest errors
        use doc = Text.Json.JsonDocument.Parse output
        let root = doc.RootElement
        let links = root.GetProperty("pages").[0].GetProperty("links")
        let binding = root.GetProperty("bindings").[0]
        code, links.[1].GetProperty("heading").GetString(), binding.GetProperty("status").GetString()
    try
        for name in ["guide.md";"index.json";"sample.txt"] do
            File.Copy(Path.Combine(AppContext.BaseDirectory,"fixtures",name),path name)
        git ["init";"--quiet"]
        commit ()
        assertion path commit run
    finally directory.Delete(true)

[<Tests>]
let endToEnd = testList "Check a committed example" [
    testCase "same-page heading and explicit file" <| fun _ ->
        withExample <| fun path _ run ->
            let firstStep options =
                let args = [|"check";"--repo";Path.GetDirectoryName(path "guide.md" : string);"--page";"guide.md"|]
                let code,text,_ = command (Array.append args options)
                use doc = Text.Json.JsonDocument.Parse text
                code,doc.RootElement.GetProperty("result").GetString()
            Expect.equal (firstStep [||]) (2,"incomplete") "A fragment alone has no path"
            Expect.equal (firstStep [|"--headings"|]) (0,"complete") "Resolve the heading in the guide"
            File.WriteAllText(path "index.json","{}")
            Expect.equal (run ()) (0,"found","matched") "Ignore an uncommitted index edit"
    testCase "file contents changed" <| fun _ ->
        withExample <| fun path _ run ->
            File.AppendAllText(path "sample.txt","changed")
            Expect.equal (run ()) (1,"found","mismatch") "Hash the current local bytes"
    testCase "file unavailable" <| fun _ ->
        withExample <| fun path _ run ->
            File.Delete(path "sample.txt")
            Expect.equal (run ()) (2,"found","unavailable") "Missing bytes cannot establish a match"
    testCase "both defects remain visible" <| fun _ ->
        withExample <| fun path commit run ->
            let guide = path "guide.md"
            File.WriteAllText(guide,File.ReadAllText(guide).Replace("## Review steps","## Renamed"))
            commit ()
            File.WriteAllText(path "sample.txt","changed")
            Expect.equal (run ()) (1,"missing","mismatch") "Independent observations"
]

module Waymark.Tests.ManualTests

open System.IO
open System.IO.Compression
open System.Text
open Expecto
open Waymark
open Waymark.Cli

// Synthetic manual with distinct task labels and titles. No converter is needed.
let private numbers = [1..6]
let private source =
    [ yield "# Manual heading"
      yield "### Choose"
      for i in numbers do yield $"{i}. [Open {i}](#task-{i})"
      yield ""
      yield "### Before"
      yield "[External](https://example.invalid)"
      for i in numbers do yield $"## Task {i}" ]
    |> String.concat "\n"

let private screen,expected = Scan.screenManual source

let private html =
    [ yield """<!DOCTYPE html><html><body><main id="manual">"""
      yield """<h1 id="manual-heading">Manual heading</h1><h2 id="choose">Choose</h2>"""
      for i in numbers do yield $"<a href=\"#task-{i}\">Open {i}</a>"
      yield """<h2 id="before">Before</h2>"""
      for i in numbers do yield $"<h2 id=\"task-{i}\">Task {i}</h2>"
      yield "</main></body></html>" ]
    |> String.concat "\n"

let private word =
    let heading i name level title =
        $"""<w:bookmarkStart w:id="{i}" w:name="{name}" />
    <w:p><w:pPr><w:pStyle w:val="Heading{level}" /></w:pPr><w:r><w:t>{title}</w:t></w:r></w:p>
    <w:bookmarkEnd w:id="{i}" />"""
    [ yield """<w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body>"""
      yield heading 10 "manual-heading" 1 "Manual heading"
      yield heading 11 "choose" 2 "Choose"
      for i in numbers do yield $"<w:p><w:hyperlink w:anchor=\"task-{i}\"><w:r><w:t>Open {i}</w:t></w:r></w:hyperlink></w:p>"
      yield heading 12 "before" 2 "Before"
      for i in numbers do yield heading i $"task-{i}" 2 $"Task {i}"
      yield "</w:body></w:document>" ]
    |> String.concat "\n"

let private checkHtml (text:string) =
    use stream = new MemoryStream(Encoding.UTF8.GetBytes text)
    ManualReader.validate ManualReader.html expected stream

let private checkWord text =
    use stream = new MemoryStream()
    do
        use zip = new ZipArchive(stream,ZipArchiveMode.Create,true)
        for path in ["_rels/.rels";"[Content_Types].xml";"word/document.xml"] do
            use writer = new StreamWriter(zip.CreateEntry(path).Open())
            writer.Write(if path = "word/document.xml" then text else "<test/>")
    stream.Position <- 0L
    ManualReader.validate ManualReader.docx expected stream

[<Tests>]
let navigation = testList "Bundled manual navigation" [
    testCase "cover labels become level two without moving task links" <| fun _ ->
        Expect.stringContains screen "## Choose" "Cover"
        Expect.isFalse (screen.Contains("### ")) "No skipped level"
        Expect.equal expected.Length 15 "Nine headings and six links"
    testCase "accept XML indentation between each Word bookmark and heading" <| fun _ ->
        checkWord word
    testCase "accept standalone HTML with six links" <| fun _ -> checkHtml html
    testCase "reject missing source coverage" <| fun _ ->
        Expect.isError (ManualOutline.verify [] [] []) "Nothing checked"
    testCase "reject every redirection to another real task" <| fun _ ->
        for i in numbers do
            for j in numbers do
                if i <> j then
                    let moved = html.Replace($"href=\"#task-{i}\"",$"href=\"#task-{j}\"")
                    Expect.throwsT<IOException> (fun () -> checkHtml moved) "Wrong HTML target"
                    let changed = word.Replace($"anchor=\"task-{i}\"",$"anchor=\"task-{j}\"")
                    Expect.throwsT<IOException> (fun () -> checkWord changed) "Wrong Word target"
    for label,before,after in
        [ "rebase","<body>","<head><base href=\"other.html\" /></head><body>"
          "duplicate","</main>","<p id=\"task-1\">Other</p></main>"
          "missing","id=\"task-2\"",""
          "renamed","Task 3","Task three"
          "no coverage","href=\"#","href=\"elsewhere#"
          "missing link","href=\"#task-6\"",""
          "wrong label","Open 5","Open 2"
          "wrong level","<h2 id=\"task-6\">Task 6</h2>","<h3 id=\"task-6\">Task 6</h3>"
          "malformed","</main>","" ] do
        testCase ("HTML " + label) <| fun _ ->
            Expect.throwsT<IOException> (fun () -> checkHtml (html.Replace(before,after))) label
    for label,before,after in
        [ "duplicate","</w:body>","<w:bookmarkStart w:id=\"99\" w:name=\"task-1\"/><w:bookmarkEnd w:id=\"99\"/></w:body>"
          "missing","w:name=\"task-2\"",""
          "mismatched end","bookmarkEnd w:id=\"1\"","bookmarkEnd w:id=\"9\""
          "no coverage","w:anchor","w:other"
          "renamed","Task 3","Task three"
          "missing link","w:anchor=\"task-6\"",""
          "wrong level","Heading2","Heading3"
          "malformed","</w:body>","" ] do
        testCase ("Word " + label) <| fun _ ->
            Expect.throwsT<IOException> (fun () -> checkWord (word.Replace(before,after))) label
]

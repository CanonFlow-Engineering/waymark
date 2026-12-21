namespace Waymark.Cli

open System
open System.IO
open System.IO.Compression
open System.Xml
open System.Xml.Linq
open Waymark.ManualOutline

/// Read only the two document structures produced by the bundled Pandoc profiles.
module ManualReader =
    let private broken reason = raise (IOException reason)
    let private xml (stream:Stream) =
        let settings = XmlReaderSettings(DtdProcessing=DtdProcessing.Ignore, XmlResolver=null,
                                         IgnoreWhitespace=true, MaxCharactersInDocument=4194304L)
        use reader = XmlReader.Create(stream,settings)
        XElement.Load reader

    let private attr key (el:XElement) =
        el.Attribute(key) |> Option.ofObj |> Option.map (fun a -> a.Value)

    let private required key el =
        attr key el |> Option.defaultWith (fun () -> broken "Missing navigation attribute.")

    let private plain (text:string) =
        text.Split((null:char[]),StringSplitOptions.RemoveEmptyEntries) |> String.concat " "

    let html stream =
        let root = xml stream
        let name (s:string) = XName.Get s
        if root.Name <> name "html" then broken "Expected the standalone HTML manual."
        if not (Seq.isEmpty (root.Descendants(name "base"))) then broken "Unexpected HTML base URL."
        let anchors = root.DescendantsAndSelf() |> Seq.choose (attr (name "id")) |> Seq.toList
        let main =
            match root.Descendants(name "main") |> Seq.toList with
            | [element] when attr (name "id") element = Some "manual" -> element
            | _ -> broken "Missing or ambiguous manual content."
        let items =
            [ for el in main.Descendants() do
                if el.Name = name "a" then
                    match attr (name "href") el with
                    | Some url when url.StartsWith('#') -> yield Link (url.Substring(1),plain el.Value)
                    | _ -> ()
                elif el.Name.NamespaceName = "" && List.contains el.Name.LocalName ["h1";"h2";"h3";"h4";"h5";"h6"] then
                    yield Heading (int (el.Name.LocalName.Substring(1)),required (name "id") el,plain el.Value) ]
        items,anchors

    let private w local = XName.Get(local,"http://schemas.openxmlformats.org/wordprocessingml/2006/main")
    let private wordText (el:XElement) =
        el.Descendants(w "t") |> Seq.map (fun run -> run.Value) |> String.concat "" |> plain

    let private wordHeading (p:XElement) level =
        match p.PreviousNode with
        | :? XElement as start when start.Name = w "bookmarkStart" ->
            Heading (level,required (w "name") start,wordText p)
        | _ -> broken "Missing bookmark before a Word heading."

    let private checkRanges (body:XElement) =
        let starts = body.Descendants(w "bookmarkStart") |> Seq.toList
        let ids = starts |> List.map (required (w "id"))
        if List.distinct ids <> ids then broken "Duplicate Word bookmark identifier."
        let step stack (el:XElement) =
            if el.Name = w "bookmarkStart" then required (w "id") el :: stack
            elif el.Name = w "bookmarkEnd" then
                match stack with
                | top::tail when top = required (w "id") el -> tail
                | _ -> broken "Mismatched Word bookmark range."
            else stack
        if not (Seq.fold step [] (body.Descendants()) |> List.isEmpty) then
            broken "Unclosed Word bookmark."
        starts |> List.map (required (w "name"))

    let docx (stream:Stream) =
        use archive = new ZipArchive(stream,ZipArchiveMode.Read,true)
        let entry name =
            match archive.Entries |> Seq.filter (fun item -> item.FullName = name) |> Seq.toList with
            | [part] -> part
            | _ -> broken $"Missing or duplicate Word part: {name}."
        entry "[Content_Types].xml" |> ignore
        entry "_rels/.rels" |> ignore
        use part = (entry "word/document.xml").Open()
        let document = xml part
        if document.Name <> w "document" then broken "Invalid Word document."
        let body = document.Element(w "body")
        if isNull body then broken "Missing Word document body."
        let anchors = checkRanges body
        let relationship = XName.Get("id","http://schemas.openxmlformats.org/officeDocument/2006/relationships")
        let items =
            [ for el in body.Descendants() do
                if el.Name = w "p" then
                    for style in el.Descendants(w "pStyle") do
                        match attr (w "val") style with
                        | Some "Heading1" -> yield wordHeading el 1
                        | Some "Heading2" -> yield wordHeading el 2
                        | Some "Heading3" -> yield wordHeading el 3
                        | Some s when s.StartsWith("Heading",StringComparison.Ordinal) -> broken "Unexpected Word heading."
                        | _ -> ()
                elif el.Name = w "hyperlink" then
                    match attr (w "anchor") el with
                    | Some target when isNull (el.Attribute relationship) -> yield Link (target,wordText el)
                    | Some _ -> broken "Ambiguous Word hyperlink."
                    | None -> () ]
        items,anchors

    let validate read expected stream =
        try
            let actual,anchors = read stream
            match verify expected actual anchors with
            | Ok () -> ()
            | Error reason -> broken reason
        with
        | :? XmlException -> broken "Invalid manual markup."
        | :? InvalidDataException -> broken "Invalid Word archive."

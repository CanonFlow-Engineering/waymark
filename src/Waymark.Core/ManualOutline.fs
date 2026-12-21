namespace Waymark

/// The manual has two introductory headings and six ordered task sections.
/// Link labels need not equal their section titles.
module ManualOutline =
    type Item =
        | Heading of level:int * id:string * title:string
        | Link of target:string * label:string

    let private coverMatches items =
        let link = function Link _ -> true | Heading _ -> false
        match items with
        | Heading (1,_,_) :: Heading (2,_,_) :: rest ->
            let links = List.takeWhile link rest
            match List.skip links.Length rest with
            | Heading (2,_,_) :: tasks ->
                let ids = tasks |> List.choose (function Heading (2,id,_) -> Some id | _ -> None)
                let targets = links |> List.choose (function Link (id,_) -> Some id | _ -> None)
                ids.Length = 6 && targets = ids && not (List.exists link tasks)
            | _ -> false
        | _ -> false

    let private outline items =
        // Long subsection names can acquire opaque Word bookmarks.
        items |> List.map (function
            | Heading (3,_,text) -> Heading (3,"",text)
            | item -> item)

    let verify expected actual anchors =
        if not (coverMatches expected) then
            Error "Expected six ordered task links on the manual cover."
        elif List.contains "" anchors || List.distinct anchors <> anchors then
            Error "Missing or duplicate manual destination."
        elif outline actual <> outline expected then
            Error "The exported headings or task links differ from the manual."
        else Ok ()

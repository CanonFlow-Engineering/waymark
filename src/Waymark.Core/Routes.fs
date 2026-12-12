namespace Waymark

open System

/// Paths come from the selected tree. No operating system path lookup occurs here.
[<RequireQualifiedAccess>]
type Entry =
    | Folder
    | Document of objectId: string * size: int64
    | Indirect

[<RequireQualifiedAccess>]
type Finding =
    | Present of path: string
    | Absent of path: string
    | MachineLocal
    | Outside
    | Unsupported
    | External

[<RequireQualifiedAccess>]
type Fragment =
    | None
    | Unchecked
    | Found of id: string
    | Missing of id: string
    | Unavailable of reason: string

type Observation =
    { Page: string
      Line: int
      Target: Finding
      Fragment: Fragment }
    member x.HasFragment = x.Fragment <> Fragment.None

[<RequireQualifiedAccess>]
type PageResult =
    | Inspected of page: string * observations: Observation list
    | Unavailable of page: string * reason: string

[<RequireQualifiedAccess>]
type Assessment = Complete | Broken | Incomplete

[<RequireQualifiedAccess>]
type Digest =
    | Matched of sha256: string
    | Mismatch of expected: string * actual: string
    | Unavailable of reason: string

type Binding =
    { Index: string
      Pointer: string
      Digest: Digest }

module Digests =
    let private sha256Width = 64

    let expected (value: string) =
        if value.Length = sha256Width && Seq.forall Uri.IsHexDigit value then
            Ok (value.ToLowerInvariant())
        else Error "expected a 64-digit SHA-256 value"

    let compareHash expected actual =
        if expected = actual then Digest.Matched actual
        else Digest.Mismatch (expected,actual)

module Routes =
    let private controls (s: string) = s |> Seq.exists Char.IsControl

    let private validPath suffix (s: string) =
        not (String.IsNullOrWhiteSpace s || controls s || s.Contains '\\' || s.Contains ':')
        && s.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)
        && (s.Split('/') |> Array.forall (function "" | "." | ".." -> false | _ -> true))

    let validPage = validPath ".md"
    let validIndex = validPath ".json"

    let private scheme (s: string) =
        let i = s.IndexOf ':'
        if i > 0 && Uri.CheckSchemeName(s.Substring(0, i)) then s.Substring(0,i).ToLowerInvariant()
        else ""

    let private validEscapes (s:string) =
        s |> Seq.mapi (fun i c ->
            c <> '%' || (i + 2 < s.Length && Uri.IsHexDigit s[i+1] && Uri.IsHexDigit s[i+2]))
          |> Seq.forall id

    let private normalize (page:string) (path:string) =
        let rec walk stack = function
            | [] -> Some (stack |> List.rev |> String.concat "/")
            | ("" | ".") :: rest -> walk stack rest
            | ".." :: rest ->
                match stack with
                | [] -> None
                | _ :: parent -> walk parent rest
            | segment :: rest -> walk (segment :: stack) rest
        let parent = page.Split('/') |> List.ofArray |> List.rev |> List.skip 1
        walk parent (List.ofArray (path.Split('/')))

    let resolve tree page (url:string) =
        let raw = url.Split([|'?';'#'|],2)[0]
        let decoded = Uri.UnescapeDataString raw
        match scheme decoded with
        | "file" -> Finding.MachineLocal
        | "https" | "http" | "mailto" -> Finding.External
        | s when s.Length = 1 -> Finding.MachineLocal
        | "" when decoded.StartsWith("/", StringComparison.Ordinal)
                  || decoded.StartsWith("\\", StringComparison.Ordinal) -> Finding.MachineLocal
        | "" when decoded <> "" && validEscapes raw && not (controls decoded)
                  && not (decoded.Contains('\\') || decoded.Contains('\uFFFD')) ->
            match normalize page decoded with
            | None -> Finding.Outside
            | Some path ->
                match Map.tryFind path tree with
                | Some Entry.Indirect -> Finding.Unsupported
                | Some (Entry.Document _) when decoded.EndsWith("/", StringComparison.Ordinal) -> Finding.Absent (path + "/")
                | Some Entry.Folder | Some (Entry.Document _) -> Finding.Present path
                | None -> Finding.Absent path
        | _ -> Finding.Unsupported

    let fragmentId (raw: string) =
        let decoded = Uri.UnescapeDataString raw
        if decoded = "" || controls decoded || not (validEscapes raw) then None
        else Some decoded

    let heading id = function
        | Error why -> Fragment.Unavailable why
        | Ok ids when Set.contains id ids -> Fragment.Found id
        | Ok _ -> Fragment.Missing id

    let linksTo path pages =
        pages |> List.exists (function
            | PageResult.Unavailable _ -> false
            | PageResult.Inspected (_, links) ->
                links |> List.exists (fun link -> link.Target = Finding.Present path))

    let assess pages =
        let blocked = function
            | Finding.MachineLocal | Finding.Outside | Finding.Absent _ -> true
            | Finding.Present _ | Finding.Unsupported | Finding.External -> false
        let broken = function
            | PageResult.Inspected (_, observations) ->
                observations |> List.exists (fun o ->
                    blocked o.Target || match o.Fragment with Fragment.Missing _ -> true | _ -> false)
            | PageResult.Unavailable _ -> false
        let partial = function
            | PageResult.Unavailable _ -> true
            | PageResult.Inspected (_, observations) ->
                observations |> List.exists (fun o ->
                    o.Target = Finding.Unsupported
                    || match o.Fragment with Fragment.Unavailable _ -> true | _ -> false)
                || not (observations |> List.exists (fun o -> match o.Target with Finding.Present _ -> true | _ -> false))
        if List.exists broken pages then Assessment.Broken
        elif List.isEmpty pages || List.exists partial pages then Assessment.Incomplete
        else Assessment.Complete

    let assessAll pages bindings =
        let combine status binding =
            match status, binding.Digest with
            | Assessment.Broken, _ | _, Digest.Mismatch _ -> Assessment.Broken
            | _, Digest.Unavailable _ -> Assessment.Incomplete
            | _, Digest.Matched _ -> status
        List.fold combine (assess pages) bindings

namespace Waymark.Cli

open System
open System.IO
open System.Security.Cryptography
open System.Text.Json
open System.Threading
open Waymark

module Evidence =
    // Plain JSON pointers. URI fragments and percent decoding do not apply here.
    let validPointer (pointer: string) =
        pointer.StartsWith("/", StringComparison.Ordinal)
        && not (Seq.exists Char.IsControl pointer)
        && (pointer |> Seq.mapi (fun i c ->
            c <> '~' || (i+1 < pointer.Length && (pointer[i+1] = '0' || pointer[i+1] = '1')))
            |> Seq.forall id)

    let validRequest (index, pointer, file) =
        Routes.validIndex index && validPointer pointer && not (String.IsNullOrWhiteSpace file)

    let private child (node: JsonElement) (key: string) =
        match node.ValueKind with
        | JsonValueKind.Object ->
            match node.TryGetProperty key with
            | true, value -> Some value
            | false, _ -> None
        | JsonValueKind.Array ->
            match Int32.TryParse key with
            | true, i when i >= 0 && i < node.GetArrayLength() && string i = key -> Some node[i]
            | _ -> None
        | _ -> None

    let readExpected (pointer: string) (text: string) =
        try
            let options = JsonDocumentOptions(AllowDuplicateProperties=false)
            use doc = JsonDocument.Parse(text,options)
            let step current (part: string) =
                let key = part.Replace("~1","/").Replace("~0","~")
                current |> Option.bind (fun node -> child node key)
            match pointer.Substring(1).Split('/') |> Array.fold step (Some doc.RootElement) with
            | Some value when value.ValueKind = JsonValueKind.String -> Digests.expected (value.GetString())
            | _ -> Error "pointer does not select a string"
        with
        | :? JsonException -> Error "invalid or ambiguous JSON index"
        | :? InvalidOperationException -> Error "invalid JSON text"

    // Only the explicitly supplied argument can select a host file.
    let private hashFile (stop: CancellationToken) (path: string) =
        stop.ThrowIfCancellationRequested()
        try
            let file = FileInfo path
            if not file.Exists || Option.isSome (Option.ofObj file.LinkTarget) then
                Error "evidence file unavailable or indirect"
            else
                use stream = file.OpenRead()
                let bytes = SHA256.HashDataAsync(stream,stop).AsTask().GetAwaiter().GetResult()
                Ok (Convert.ToHexStringLower bytes)
        with
        | :? IOException | :? UnauthorizedAccessException
        | :? ArgumentException | :? NotSupportedException -> Error "cannot read evidence file"

    let verify stop readIndex pages (index, pointer, file) =
        let result =
            if Routes.linksTo index pages then
                readIndex index
                |> Result.bind (readExpected pointer)
                |> Result.bind (fun expected -> hashFile stop file |> Result.map (Digests.compareHash expected))
            else Error "no resolved link to this index in the requested pages"
        { Index=index; Pointer=pointer
          Digest=match result with Ok digest -> digest | Error why -> Digest.Unavailable why }

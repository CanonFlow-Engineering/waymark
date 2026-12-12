# How Waymark checks a page

A single commit supplies the source page and the target inventory.
A changed working file cannot make a broken historical link pass.

```mermaid
flowchart TD
    C["Repository, revision and pages"] --> S["Resolve one commit"]
    S --> T["Read tree entries"]
    T --> B["Read selected regular blobs"]
    B --> M["Parse links and images"]
    T --> P["Resolve relative paths"]
    M --> P
    P --> R["Report locations and limits"]
    P --> H["Optional heading lookup in the same tree"]
    H --> R
    P --> I["Explicit pointer in linked JSON blob"]
    F["File supplied by caller"] --> D["Compare digests"]
    I --> D
    D --> R
    B --> U["Record unavailable pages"]
    U --> R
```

## Boundaries

[Scan](src/Waymark.Cli/Scan.fs) calls Git with literal arguments.
The tree supplies the object identifiers. Markdig parses Markdown and pipe tables.
Git lists the tree once per invocation. The default check reads only the requested pages.
Heading checks read linked Markdown blobs and cache their identifiers for that invocation.
They never recursively scan the links in those targets.

[Routes](src/Waymark.Core/Routes.fs) receives values. It resolves paths without opening any target.
A folder counts as present. A symlink or submodule cannot establish a regular destination.
With heading checks enabled, a fragment alone selects the source page.

[Evidence](src/Waymark.Cli/Evidence.fs) selects a digest inside a linked JSON blob.
Only an explicit file argument selects local bytes for hashing.
The index cannot direct the checker to open another file.
See [reference checks](docs/reference-checks.md) for the failure cases.

[The CLI](src/Waymark.Cli/Program.fs) serializes the report and returns the exit code.
It keeps known defects visible when another page cannot load.

## Operating limits

Use trusted, local Git repositories. This tool provides no process sandbox.
The tree inventory uses memory proportional to the number and length of paths.
Each Git invocation has a 30-second timeout.
The parser ignores raw HTML and does not render a hosting platform.
A path starting with a slash depends on the host or site root.
Review those links before treating them as errors for a specific publishing system.

[Contract](docs/contract.md) · [Usage](README.md)

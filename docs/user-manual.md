# Waymark user manual

Will the links in your guide work in a fresh checkout?
Use Waymark to answer that question before you share a commit.
This manual follows one example from the first path check to a comparison of file contents.

### Choose a task

1. [Check the sample page](#first-steps) in the example project.
2. [Select a revision](#select-a-revision) and check more than one page.
3. [Find a missing heading](#find-a-missing-heading) after a section changes.
4. [Compare an evidence file](#compare-an-evidence-file) with a recorded digest.
5. [Interpret a result](#interpret-a-result) and decide what to fix.
6. [Export this manual](#export-this-manual) for reading offline.

### Before you start

The examples use a terminal with POSIX shell syntax, Git and the .NET 10 SDK.
Start in the [Waymark source repository](https://github.com/CanonFlow-Engineering/waymark).
You can read this guide without installing a document converter.

## First steps

A coworker can open a page on your branch only if the commit includes it.
Start with the small example that ships with Waymark.

### Build once

The project pins SDK 10.0.301. Run these commands in the repository root.
The first restore needs package access or a populated local cache.

```sh
dotnet restore Waymark.slnx --locked-mode
dotnet build Waymark.slnx -c Release --no-restore
export PATH="$PWD/src/Waymark.Cli/bin/Release/net10.0:$PATH"
```

The last line makes the executable available in this shell.
Keep the terminal open for the remaining examples.

### Check the example page

Expect exit 2 on the first pass. The guide contains a link to its own heading.

```sh
waymark check --page tests/fixtures/guide.md
```

Look for these fields in the JSON report.

- `revision` identifies the exact commit that Waymark inspected.
- `pages` lists the index on line 3 as `present`. The link on line 4 is `unchecked`.
- `result` reads `incomplete`. A fragment alone gives the default check no path to inspect.

Include headings so that Waymark can resolve the fragment against the current page.

```sh
waymark check --page tests/fixtures/guide.md --headings
```

> Expect exit 0 from the second command. Look for `complete` and a heading result of `found`.

## Select a revision

An editor shows your current files. Waymark reads the committed tree.
Save the commit identifier so that a second reader can repeat the check.

### Pin the commit

```sh
revision=$(git rev-parse HEAD)
waymark check --repo . --revision "$revision" --headings \
  --page README.md \
  --page tests/fixtures/guide.md
```

Use one `--page` argument for each page. Page paths start at the repository root.
Quote any path that contains spaces.
The example checks two pages, including the project introduction. Expect exit 0.

### Use a different checkout

Set `--repo` to the directory of another local Git repository.
For a pinned check, obtain the identifier from that same repository.
Omit `--revision` to use its current `HEAD`.

Waymark accepts full commit identifiers. A branch name or short prefix can change meaning.
Use `git rev-parse` to resolve it first.

### Diagnose a file that exists only on your machine

In the selected checkout, list the paths that Git recorded.

```sh
git ls-tree -r --name-only "$revision" -- tests/fixtures
```

Compare the spelling and letter case with the destination in the report.
A new file in the working directory cannot satisfy a link in an earlier commit.

## Find a missing heading

A link can reach a file and still miss its intended section.
Ask Waymark to check both parts.

```sh
waymark check --page tests/fixtures/guide.md --headings
```

### Read the second link

The example guide contains a link to `#review-steps`.
Find the entry for line 4. These fields describe the result.

```json
{
  "line": 4,
  "status": "present",
  "fragment": "review-steps",
  "heading": "found"
}
```

The path exists and the parser found the heading identifier.
Waymark uses the GitHub heading profile from Markdig 0.41.3.
Other renderers can assign different identifiers.

### Repair a renamed section

Suppose an author renames the section to “Review changes” but keeps the original link.
The status can remain `present` while the heading changes to `missing`.
Check the destination in the reported commit before editing the link.

Update the fragment, commit the correction and repeat the check.
If the target is a file such as a PDF, Waymark cannot check its internal headings.

> A heading result of `unchecked` means the check did not run.
> A result of `unavailable` means Waymark cannot evaluate it.

## Compare an evidence file

A guide can link to an index that records the expected digest of another file.
Use a binding to compare that value with bytes you select.

### Select the three inputs

1. The committed index is `tests/fixtures/index.json`. The guide links to it.
2. The JSON pointer `/example/sha256` selects the expected digest.
3. The local file is `tests/fixtures/sample.txt`. Its current bytes supply the actual digest.

```sh
waymark check --page tests/fixtures/guide.md --headings \
  --bind tests/fixtures/index.json /example/sha256 \
  tests/fixtures/sample.txt
```

A relative local filename starts in the current working directory.
The `--repo` option changes where Waymark reads the commit.
It does not change how Waymark resolves the local filename.

### Read the binding

Look in `bindings` for `status`, `expectedSha256` and `actualSha256`.
Expect `matched` for this example.

- **Matched.** The digest of the selected file equals the recorded value.
- **Mismatch.** Check the file version and the selected index entry.
- **Unavailable.** Check the pointer, index link and local file permissions.

Use a regular local file. Waymark refuses a symbolic link at the file itself.
Repeat `--bind` for other index and pointer pairs. Each pair must be unique.

> Matching digests establish equality for this comparison.
> Verify the source of the index and the authority of its producer separately.

## Interpret a result

Read the exit code alongside the JSON. A known defect takes precedence over an incomplete check.
An error can leave no usable report.

### Save a report and its exit code

```sh
status=0
waymark check --headings --page README.md \
  > waymark-check.json || status=$?
printf 'Waymark exit %s\n' "$status"
```

Use a new filename if you need to keep an earlier report.
The shell redirects standard output. Diagnostics still appear in the terminal.

### Choose the next action

- **0 / complete.** The requested local checks succeeded. Review their scope.
- **1 / broken.** Locate the source line, missing heading or mismatched digest.
- **2 / incomplete.** Inspect unavailable pages, unchecked targets and pages without local paths.
- **3 / tool error.** Check the executable, repository access and revision.
- **64 / usage error.** Run `waymark check --help` and correct the arguments.
- **130 / cancelled.** Discard partial output before trying again.

### Keep the limits with the result

Waymark reads regular Markdown pages and JSON indexes up to 1 MiB each.
It skips external destinations. A page with only web links yields an incomplete check.
Some standalone pages need no local link.

> The result describes the selected commit and the requested checks.
> It cannot establish that a document is accurate or that a release is ready.

## Export this manual

Choose a new file in an existing directory. Waymark prints the path on success.
You can export this guide outside a Git checkout.

### Keep the Markdown source

```sh
waymark manual --output waymark.md
```

The executable contains the source. No converter is necessary.

### Read in a browser or edit in Word

Use Pandoc for both formats. Waymark checks the six task links before saving the file.

```sh
waymark manual --output waymark.html
waymark manual --output waymark.docx
```

### Create LaTeX or PDF

Pandoc creates editable LaTeX. Install pdfLaTeX as well for direct PDF export.

```sh
waymark manual --output waymark.tex
waymark manual --output waymark.pdf
```

To compile the source separately, run pdfLaTeX twice for internal links.

```sh
mkdir print
pdflatex -no-shell-escape -output-directory=print waymark.tex
pdflatex -no-shell-escape -output-directory=print waymark.tex
```

### Use the container instead

Cache the image with the pull command in `waymark manual --help`.
Docker can then run the converter offline.

```sh
waymark manual --docker --output "Offline guide.pdf"
```

The container receives only the bundled guide and layout.

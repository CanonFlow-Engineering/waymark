# Reproduce the checks

## Build and test

Run the [locked build](../README.md#try-the-checker) first.
The test project uses Expecto with Microsoft Testing Platform.
Run this command from a clean checkout with the pinned .NET 10 SDK.

```sh
dotnet test --project tests/Waymark.Tests/Waymark.Tests.fsproj --no-build --no-restore -c Release \
  -- --minimum-expected-tests 72
```

The [policy](../fsassay-policy.lock.json) requires at least 72 cases.
The suite also covers the manual command, including synthetic HTML and Word navigation failures.
Four cases create disposable Git repositories from the [example](../tests/fixtures/guide.md).
They exercise committed headings, uncommitted index edits, changed bytes and unavailable evidence.
Use a separate FsAssay 1.0.4 installation with the .NET 11 runner.
Keep both runtimes and the pinned SDK available. Use a new directory outside the checkout.

```sh
run="$(mktemp -d)"
fsassay verify --configuration Release --out-json "$run/receipt.json" \
  --test-artifacts "$run/tests" Waymark.slnx
```

Retain the invocation, exit, original receipt and test evidence.
The policy admits zero blocking and zero advisory rules.
Inspect experimental observations separately. A passing run cannot establish purity or complete correctness.

## Exercise a clean checkout

Use a disposable repository. Commit a Markdown page with a link to a file containing a space.
Encode the space as `%20`. Record the commit ID.
Rename the target and commit only the rename. Repair the link in the working tree.
The default check must still report the missing committed path.
Use `--revision` with the earlier ID to confirm the original path.

Repeat with an untracked target, a symbolic link, invalid input text and an oversized page.
Confirm that the receipt distinguishes absent paths from unavailable source pages.
Interrupt a long run. Expect exit 130 without a completed result.

## Verify the browser and Word editions

Use the same [export setup](../README.md#export-the-user-manual) as for print.
Run the real converters separately from the tests. Use a fresh directory for each run.

```sh
out="$(mktemp -d)"
waymark manual --output "$out/guide.html"
waymark manual --output "$out/guide.docx"
waymark manual --docker --output "$out/offline.html"
waymark manual --docker --output "$out/offline.docx"
```

Expect exit 0 and a new file for each command. Repeat one command and expect exit 3.
Follow all six task links in each copy. The first link must reach **First steps**.
Check the HTML with a keyboard in both themes at narrow and wide widths.
Inspect the Word headings and bookmarks in a compatible reader.
Check layout separately. Matching the stored outline cannot prove how a reader displays the file.

## Verify the print edition

Use the [export instructions](../README.md#export-the-user-manual) to prepare the executable and image.
Run these checks from the repository root with Poppler utilities available.

```sh
out="$(mktemp -d)"
waymark manual --output "$out/guide.md"
cmp docs/user-manual.md "$out/guide.md"
waymark manual --docker --output "$out/guide.tex"
waymark manual --docker --output "$out/guide.pdf"
pdfinfo "$out/guide.pdf"
pdftoppm -png -scale-to 1200 "$out/guide.pdf" "$out/page"
```

Expect seven A4 pages. Inspect the commands and the last line of each page.
Follow all six task links from the cover.
Compile the exported source twice with pdfLaTeX as described in the [manual](user-manual.md#export-this-manual).
Compare the text with the direct PDF export.
These checks exercise the converter separately from the .NET suite.

## Explore the examples

Build the optional [field guides](../eng/showcase/README.md) to compare two real checkouts.
Keep the pinned example reports separate from your current verification.

## Snapshot identities

| Repository | Commit | Role |
| --- | --- | --- |
| FsAssay | `ed9c35ba4ec0182b172b5864be93f7acd7fdbed7` | Earlier documentation. |
| FsAssay | `8e89ccbe3a1f302be3772d30c80d0c7237322ac4` | Pilot documentation. |
| Playground | `c98d7df78d6e5cc76f785669a1570fb9e74be95b` | Earlier documentation. |
| Playground | `53a7e5791c392ce89ff904596adda0f6d8b69c50` | Pilot documentation. |
| GSTFlow | `9c783773a1e19e32577d9e1b2a7a809ec54daf6d` | Desktop claim. |
| VERA | `03e82e2efac4c5c8bd6d2ea423c4f9992709db51` | Demonstration and persistence. |
| Hallmark | `985d069218a78d0ada5ab52c8eb4744640c41b5c` | Release evidence. |
| CanonForge | `b967f1080adc124a7fa763c2fd02d12770803ae8` | Supporting comparison only. |

The path trial used tracked Markdown in these locations where present.

- Root README, agent instructions, architecture, qualification and sign-off pages.
- The `docs/` and `playground/` trees.
- The VERA walkthrough, GSTFlow desktop README and Playground wallet guide.

The trial omitted `docs/sota/`, `docs/brainstorming/` and `playground/decision-assist/evidence/`.
It measured the selected pages only. CanonForge supplied one comparison record for GSTFlow.

## Search procedure

Use the [questions](reading-test.md) without their numbers.
Search each repository separately. Include CanonForge's comparison only for GSTFlow.
Include tracked Markdown and the available policy, pin, fixture and test sources in the study inventory.
Keep the path as part of each document.

Normalize Unicode to NFC and fold case. Split into Unicode word runs.
Use distinct query tokens without stemming or stop words.
Compute BM25 with k1 of 1.2 and b of 0.75.
For document count N and document frequency df, use `ln(1 + (N - df + 0.5)/(df + 0.5))`.
Drop zero scores. Break ties by filename in ordinal order.

For the follow-up, keep the first three files.
Rank their local links by distinct query words shared with the containing block.
Break ties in document order. Add unique targets until six files remain.
Fill empty places from the original top six.
Retain per-question losses alongside gains.

[Field notes](field-notes.md) · [Pilot contract](contract.md)

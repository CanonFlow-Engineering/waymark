# Check a heading or an evidence file

Start with the [working example](../README.md#check-headings-and-evidence).
Both options work with `check`. Each adds a separate observation to the result.

## Headings

Use `--headings` to check local Markdown fragments.
Waymark reads the destination from the same commit as the source page.
A link such as `#review-steps` selects the source page itself.

Waymark uses the GitHub identifier option in Markdig 0.41.3.
The parser assigns identifiers to Markdown headings, including duplicate headings.
Waymark decodes the fragment once and compares it exactly.
A different renderer can produce different identifiers. Custom HTML anchors fall outside this profile.

| Heading result | Meaning |
| --- | --- |
| `found` | The target has the requested heading identifier. |
| `missing` | The parser found no matching heading. Check the source line and target. |
| `unavailable` | The target or fragment cannot support this check. |
| `unchecked` | Waymark skipped the fragment. Inspect the path status and profile. |
| `none` | The link has no fragment. |

An unreadable target or a fragment on a local non-Markdown file makes the check incomplete.
External links stay outside the check. A broken path remains a defect.

## Evidence files

Use `--bind <index> <pointer> <file>` for each digest you want to compare.

1. Select a repository-relative JSON index linked from a requested page.
2. Supply a JSON pointer to a string containing 64 hexadecimal digits.
3. Supply the local file to hash. Relative file arguments start in the current working directory.

The first two arguments refer to the selected commit. The last selects the current file bytes.
Waymark never opens a filename supplied by the index.
Use trusted regular files. The checker refuses a symbolic link at the file itself.
The report omits the local filename. It includes the index, pointer and any compared digests.

Use `~1` for a slash inside a pointer segment and `~0` for a tilde.
Array positions start at zero. Check the selected role whenever an array changes order.
Each index and pointer pair must be unique.

For example, the FsAssay refresh index contains separate integration and package records.
Run this command from Waymark after setting the three shell variables to your own paths.
`repo` selects the FsAssay checkout. `integration` and `package` select the retained reports.

```sh
dotnet run --project src/Waymark.Cli -c Release --no-build -- check \
  --repo "$repo" --revision d49260e8af49fc6f19f3e9e6f959c6a604e0caa7 \
  --page docs/refresh/retrospective.md \
  --bind docs/refresh/qualification-index.json /integration/sha256 "$integration" \
  --bind docs/refresh/qualification-index.json /artifacts/0/sha256 "$package"
```

This example requires the local repair commit and both original reports.
The second pointer selects the `package-consumer` record at this revision.
A `matched` result establishes digest equality only.
Verify the source, producer and approval separately.

## Interpret the report

The default output retains `waymark-paths/0.1`. Either option selects `waymark-check/0.2`.
Look for `headingProfile`, the heading status on each link and the `bindings` array.
Each binding reports `matched`, `mismatch` or `unavailable`.

- Exit 1 includes missing headings and digest mismatches. Inspect every finding.
- Exit 2 includes unavailable evidence, ambiguous JSON and missing pointers.
- Exit 64 indicates invalid arguments, including duplicate selectors.

Known defects take precedence over incomplete checks.
The [original exit table](../README.md#read-a-result) covers other cases.
The 1 MiB limit applies to each committed page and index. Local evidence files stream separately.

## What the follow-up found

We replayed the [repair trial](repair-trial.md) with both checks available.
The renamed heading and substituted digest each produced exit 1.
Both corrected cases returned exit 0. The default reports stayed unchanged across 213 pages.

The heading check found 28 matching identifiers and one missing identifier.
At Hallmark revision `985d069218a78d0ada5ab52c8eb4744640c41b5c`, inspect `ARCHITECTURE.md` at line 102.
The link requests `QUALIFICATION.md#archived-f-preview`. That page contains no such heading.
Six VERA links led to HTML pages. Those fragments remain unverified.

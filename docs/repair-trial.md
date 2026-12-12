# What did the repairs change?

All six edited pages passed the path check. Ten defects disappeared across three repositories.
A renamed heading and a stale digest still escaped the check.

We built Waymark once from `fcc4accdaa36bc2a4933766176e48b1feadbc288`.
We used the [original revisions and page selection](verification.md) for the three affected repositories.
Each original report matched the first trial. Each repair changed documentation alone.

## Repair results

| Repository | Pages | Edited | Defects | Pages without local paths |
| --- | --- | --- | --- | --- |
| GSTFlow | 9 | 4 | 4 → 0 | 5 of 9. |
| VERA | 17 | 1 | 4 → 0 | 4 of 17. |
| FsAssay | 166 | 1 | 2 → 0 | 120 of 166. |

All three full selections moved from `broken` to `incomplete`.
Across 192 pages, 129 had no local path to check.
Waymark found 324 present paths. It left 122 external destinations and 63 fragments unchecked.
A link can contribute to both counts. The 186 unchanged pages kept their original observations.

### What replaced each pointer?

- **GSTFlow** at `7ac4e74a6e31a946b0aeafe4e39e6669a9fad715`.
  The tracked architecture explains decimal formats. Three reports now link to the repository root.
  We did not compare the private original byte for byte.
- **VERA** at `9ddae32598092e93eb60bea1ce713be2ce657dbd`.
  The review record identifies the experiment and optional files.
  Three local skill files matched its digests.
  The skills repository omitted those files at `23fc232aee1aa289285e9c93c7b9254c04245ebd`.
  We resolved the pinned FsAssay guide against a local Git tree. Network access remains untested.
- **FsAssay** at `d49260e8af49fc6f19f3e9e6f959c6a604e0caa7`.
  Two retained reports matched their original indexed digests and source identities.
  The index travels with the checkout. The reports remain local.

These are local commits. A separate STEAssay scan covered the six complete pages.
It returned `Fail` before and after the repairs, with 264 and 257 observations respectively.
No new rule and message pair appeared within any page.
The glossary still flags the property testing guide's filename. We kept the exact filename.

## Stress tests

Each exercise used a disposable branch. Only commits affected the path check.

| Edit | Exit | Observation |
| --- | --- | --- |
| Move the architecture file | 1 | The GSTFlow README still names the old path. |
| Correct only the working copy | 1 | The committed path remains absent. |
| Commit that correction | 0 | The new path resolves. |
| Keep the original Waymark heading | 0 | The file exists. The fragment stays unchecked. |
| Rename the heading alone | 0 | The old heading is gone. The file still exists. |
| Correct the fragment | 0 | The heading matches again. The path report stays unchanged. |
| Use a fragment alone | 2 | The reference supplies no file path. |
| Substitute the integration digest for the package digest | 0 | A separate digest comparison catches the mismatch. |
| Restore the package digest | 0 | The original index matches the retained copy. |
| Remove the index | 1 | Both citations identify the missing path. |

### Repeat the heading test

Use a disposable Waymark checkout at the revision above. Follow the [locked build instructions](../README.md).
Run the following command before and after each commit.

```sh
dotnet run --project src/Waymark.Cli -c Release --no-build -- check --page docs/verification.md
```

1. Find the link to `../README.md#try-the-checker` in the verification guide.
2. Change the README heading from `Try the checker` to `Run the checker`. Commit the edit.
3. Confirm the old heading is absent. Update the link to `#run-the-checker` while keeping its path.
4. Commit the correction. Compare the three link lists and their revision fields.

All three runs report `fragmentUnchecked=true` for that link. Only the revisions change.
The [follow-up checks](reference-checks.md) repeat these tests with heading and digest verification enabled.
Keep receipt identity checks separate. File presence alone cannot establish which report a digest identifies.

[Original field notes](field-notes.md) · [Command contract](contract.md)

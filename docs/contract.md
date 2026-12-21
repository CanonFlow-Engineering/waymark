# Pilot contract

An author wants to know which Markdown links travel with a Git commit.
A local file may exist on one computer and disappear from a clean checkout.

## Scope

Accept one trusted local repository and one or more repository-relative Markdown paths.
Use HEAD by default. Allow a full commit identifier for reproduction.
Resolve the commit once. Inspect its tree and blobs without checking it out.
Keep tracked files separate from untracked and ignored files.

## Decisions

| Observation | Required behavior |
| --- | --- |
| Ordinary relative link | Resolve from the containing page against the same tree. |
| Parent segments | Allow a trip to a sibling. Reject a trip above the root. |
| Local absolute path or file URI | Report a nonportable link without printing the private target. |
| Absent file | Name the source line. Say only that this tree lacks the path. |
| Unsupported scheme or symlink | Keep the limit visible. Give no assurance about the destination. |
| Local fragment | Leave unchecked by default. Check Markdown headings with `--headings`. |
| Explicit binding | Compare the indexed digest with the file supplied through `--bind`. |
| Missing input, invalid text or no local observations | Report incomplete scope even when other pages pass. |
| Multiple problems | Keep every finding alongside incomplete observations. |

Use actual Markdown links. Ignore code fences, inline examples and raw HTML.
Never execute linked commands, follow symlinks, fetch remotes or read arbitrary host targets.
Preserve case. Decode escaped path bytes once. Exclude query strings and fragments from path lookup.

## Limits

A tracked destination proves presence only. It cannot establish authority, freshness, release status or comprehension.
The [optional checks](reference-checks.md) cover one heading profile and explicit file digests.
The checker makes no claim about external links or the meaning of prose.
Waymark supplies no Assay verdict. Its exit status describes the requested checks alone.

## Manual export

`waymark manual --output <path> [--docker]` exports the bundled [guide](user-manual.md).
Choose `.md` for the source, `.html` for offline reading or `.docx` for editing.
Use `.tex` for standalone LaTeX or `.pdf` for typeset pages.
The extension ignores case. The command works outside a Git checkout.
All formats except Markdown use Pandoc and support the offline Docker option.

Before saving HTML or Word, Waymark compares the outline and six task links with the source.
It checks heading order, levels, text, link labels and destinations.
Each task needs a unique destination on the correct heading.
Missing, duplicated or misdirected destinations stop the export with exit 3.
The check covers the bundled HTML layout and Pandoc Word bookmarks only.
It does not validate general documents, external links, rendering or edits after export.
The [print checks](verification.md#verify-the-print-edition) examine PDF destinations separately.

Success prints the absolute path and returns 0. Failures send diagnostics to standard error.
Invalid options or formats return 64. Cancellation returns 130.
File errors, missing tools, converter failures and a 90-second conversion timeout return 3.
The parent directory must exist. The command preserves existing files.

[Run the checker and interpret its exit codes](../README.md)

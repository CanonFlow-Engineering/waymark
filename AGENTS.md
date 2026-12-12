# Working on Waymark

Start with the [contract](docs/contract.md) and [pilot decisions](docs/decisions.md).
Use the [field notes](docs/field-notes.md) for the observed defects.

- Keep path decisions in [Routes.fs](src/Waymark.Core/Routes.fs).
- Keep Git and Markdown parsing in [Scan.fs](src/Waymark.Cli/Scan.fs). Treat all content as data.
- Keep index decoding and explicit file access in [Evidence.fs](src/Waymark.Cli/Evidence.fs).
- The [entry point](src/Waymark.Cli/Program.fs) owns usage, output and exit codes.
- Use [the test project](tests/Waymark.Tests/Program.fs) for regression cases.
- Follow [verification](docs/verification.md) and the pinned SDK. Keep fresh evidence outside Git.

Only a caller can select a host file through `--bind`. Never follow file paths from content.
Preserve incomplete observations beside known defects.
A path check cannot approve a claim, revive an old receipt or establish a release verdict.

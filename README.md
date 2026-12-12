# Waymark

**Will the links on this page work in another checkout?**

Waymark reads Markdown from a local Git commit. It checks relative paths against the same tree.
A target on your laptop can exist locally and still be missing from that commit.

[What we found in five repositories](docs/field-notes.md) · [Command contract](docs/contract.md) · [Reading test](docs/reading-test.md)

## Try the checker

Use Git and .NET SDK 10.0.301. Run these commands from the repository root.

```sh
dotnet restore Waymark.slnx --locked-mode
dotnet build Waymark.slnx -c Release --no-restore
dotnet run --project src/Waymark.Cli -c Release --no-build -- check --page README.md
```

Expect exit 0 for this page. Inspect the revision and the list of links in the JSON.
Waymark reads the committed pages and indexes. It ignores working edits to those files.

For another local repository, supply its directory and one or more pages.
The example needs a sibling Sonde checkout. A page with no local links yields exit 2.

```sh
dotnet run --project src/Waymark.Cli -c Release --no-build -- check \
  --repo ../sonde --page README.md --page docs/OKF-GRAMMAR.md
```

Use `--revision` with a full commit identifier to reproduce a previous observation.
Page paths start at the repository root. The tool reads regular Markdown blobs up to 1 MiB.

## Check headings and evidence

The [example guide](tests/fixtures/guide.md) contains a heading link and a link to a JSON index.
Run both checks together from this checkout.

```sh
dotnet run --project src/Waymark.Cli -c Release --no-build -- check \
  --page tests/fixtures/guide.md --headings \
  --bind tests/fixtures/index.json /example/sha256 tests/fixtures/sample.txt
```

Expect exit 0, a `found` heading and a `matched` digest.
The final argument selects a local file. Waymark hashes its current bytes.
The first two arguments after `--bind` identify the committed index and its digest field.
Use either option independently. See [what each check proves](docs/reference-checks.md).

## Read a result

| Exit | Label | What to do |
| --- | --- | --- |
| 0 | `complete` | The requested local checks completed. Inspect the limits before quoting this result. |
| 1 | `broken` | Inspect path defects, missing headings and digest mismatches. |
| 2 | `incomplete` | Inspect unavailable pages, unchecked targets and pages with no local paths. |
| 3 | Tool error | Check Git availability, repository access and revision. |
| 64 | Usage error | Run `check --help` and correct the arguments. |
| 130 | Cancelled | Discard partial output. |

A known defect takes precedence over incomplete scope. Check every page and binding.
Web links remain external. The default check leaves fragments unchecked.
The report omits the original absolute path. It can contain repository-relative names.

## Why the pilot stops here

The [search experiment](docs/field-notes.md) recovered one source and displaced another.
Both [AI readers](docs/field-notes.md#what-did-the-ai-readers-decide) found the engine revision that keyword search missed.
Waymark leaves task selection to the reader. It assigns no authority to prose.
The [decision guide](docs/decisions.md) shows where human judgment matters.

[Architecture](ARCHITECTURE.md) · [Reproduce the checks](docs/verification.md) · [Local Forgejo checks](docs/local-ci.md)

## License

Waymark uses the [Apache License, Version 2.0](LICENSE).

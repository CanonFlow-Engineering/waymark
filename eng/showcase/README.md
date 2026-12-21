# Build the CanonFlow field guides

Start with the [Waymark build](../../docs/user-manual.md#build-once).
Put the built executable and the native [manual converters](../../README.md#export-the-user-manual) on your path.
Use Node 20.20.2 or Node 24.19.0. The builder uses the standard library.
This optional example leaves the checker and its dependencies unchanged.

## Build one local copy

Use trusted local checkouts that contain the two commits below.
Run this command from the Waymark root. Choose a new destination outside both checkouts.

```sh
node eng/showcase/build.js /path/to/Loupe /tmp/field-guides
```

Open `index.html` in the destination. You can also serve that directory under a subpath.
The build creates two guides, three manual editions and three example reports.
The search covers eleven topics. Without scripts the links and both recorded observations remain available.

| Guide | Source commit | Expected result |
| --- | --- | --- |
| Waymark | `35d1428bfc1776f72483e5f84f86ca8611765bbe` | Paths only returns 2. With headings returns 0. |
| Loupe | `37d443ad74750a5d9f2cd08d16addd70a9d868d0` | Two links leave the tree. One file is absent. Exit 1. |

The examples use these commits even when the guide source changes.
The builder compares each report and exit code with the pinned example.
A changed report or manual HTML stops the build. Review the changes before updating a digest.
The builder trusts the local executable and its converters. Verify PDF and Word navigation separately.
The manual contains an external source link. The guides need no network service.

## Optional diagram

Add the path to the reviewed Loupe `overview.architecture.json` as the final argument.
Only the pinned file can add a confirmation beside the text diagram.
A missing or changed file leaves the explanation available.
The site includes no generated viewer scripts, source excerpts from Loupe or machine paths.

## Recheck

Run `node --test eng/showcase/test.js` and the [repository verification](../../docs/verification.md).
Open each guide from disk and under `/waymark/`. Check links, search, keyboard focus and both themes.
Test narrow displays and disabled scripts. Check the downloaded editions against their task headings.
The example covers the selected pages. It cannot certify either project or authorize publication.

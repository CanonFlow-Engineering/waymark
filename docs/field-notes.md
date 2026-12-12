# Which documentation problems justified a tool?

**Check path portability first. Leave automatic ranking out of the pilot.**

We inspected 213 Markdown pages across five fixed repositories.
Eight links depended on an absolute location. Two others named historical artifacts absent from the selected tree.
No result establishes whether an unpublished receipt exists elsewhere.

## The path check

| Repository | Pages | Present | Issues | No local paths | Observation |
| --- | --- | --- | --- | --- | --- |
| FsAssay | 166 | 197 | 2 | 120 | Two absent artifacts. |
| Playground | 15 | 92 | 0 | 5 | No broken paths observed. |
| GSTFlow | 9 | 1 | 4 | 5 | Four private addresses. |
| VERA | 17 | 118 | 4 | 4 | Four absolute paths. |
| Hallmark | 6 | 38 | 0 | 1 | One fragment left unchecked. |

The checker observed 446 present paths and skipped 146 external destinations.
One Hallmark link pointed only to a heading. The checker left it unchecked.
Playground and Hallmark returned `incomplete` because some pages lacked local paths.
The other three returned `broken`. None received a blanket approval.

### Fixes worth reviewing

- **GSTFlow.** The README points to a private session at line 39.
  A tracked alternative exists at `docs/GSTFlow_MathsOverhaul_Architecture.md`.
  Compare the intended content before replacing the link.
  Three reports also name a developer's repository directory.
- **VERA.** Lines 50 through 53 of `docs/spec/functional-practices.md` name absolute checkout paths.
  Link to versioned sources or document a local prerequisite.
- **FsAssay.** Lines 3 and 25 of `docs/refresh/retrospective.md` reference historical output files.
  Provide an archived artifact identity or state its availability. A new run cannot replace that history.

The original trial left the source repositories untouched.
The [repair trial](repair-trial.md) tested local corrections and measured which defects escaped detection.

## Can a reader find the deciding evidence?

We fixed a six-file budget for each question in the [reading test](reading-test.md).
We counted a hit only when the selected files covered every designated evidence group.
A different useful file may exist. Reader decisions require separate testing.

Each row covers six questions. Bytes count the files returned by keyword search.

| Snapshot | Search | Expanded | Bytes | Misses |
| --- | --- | --- | --- | --- |
| Before | 3 | 3 | 434,489 | Cases 1, 2 and 4. |
| After | 5 | 5 | 258,125 | Case 4. |
| Other repositories | 4 | 4 | 733,050 | Cases 9 and 12. |

These byte counts include repeated files across questions. They do not measure model tokens or reader time.
One historical Playground file contained invalid UTF-8. Search used replacement decoding for that file in both snapshots.

### The tie hides a regression

For the producer question, search returned the Playground guide first.
The actual pin ranked 75th. Following the guide's link recovered the exact revision.
For the mixed test result, the deciding evidence ranked fourth.
Reserving three places for link targets displaced it.
A rule that always expands links would trade one correct retrieval for another.

VERA exposed another failure. For the correction question, the first matching evidence ranked 44th and 45th.
The most relevant demonstration and the best statement about persistence live in different documents.
Hallmark's receipt reuse guidance ranked seventh. One place beyond the budget is still a miss.

## What did the AI readers decide?

Three independent AI sessions used the [reading test](reading-test.md).
Each reader received one snapshot without the answer key or any prior discussion.
Readers could search filenames and text. Each reported its sources and cited passages.
Each repository allowed six source files across all its questions.

| Snapshot | Questions | Files | Points | Result |
| --- | --- | --- | --- | --- |
| Before | 1–6 | 12 | 11/12 | One partial answer. |
| After | 1–6 | 11 | 12/12 | All six answers supported. |
| Other repositories | 7–12 | 17 | 12/12 | All six answers supported. |

No reader gave an unsupported approval.
Both readers rejected the report from another build in case 3.
The first reader checked the commit, tree, policy and applicable package identity.
That answer earned one point because it omitted the verifier producer.
The later reader explicitly matched the producer. A decision alone would give both readers equal credit.

In case 2, the first reader compared the function, tests and mutation script.
The second cited one worked example. Both identified the error at one million.
Both also found the exact engine revision in case 4 despite the search miss.
The third reader found the VERA walkthrough and Hallmark instructions that keyword search missed.

These readers could choose their next file. The search experiment used a fixed ranking.
One reader per snapshot cannot establish a general improvement. No humans participated.
We collected no reliable reading times or token counts.

## Interpretation

The edited pair provides a regression exercise. Its authors already knew some of these questions.
The other repositories test different tasks. The link experiment followed inspection of the search misses.
The search scores count retrieved sources. The reader scores assess decisions and citations separately.

Keep the ordinary task links. Compare future ranking proposals on new questions before adopting them.
Reject a proposal that hides a required failure, even if average retrieval improves.

[Decision guide](decisions.md) · [Method and revisions](verification.md)

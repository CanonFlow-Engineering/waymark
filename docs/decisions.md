# Review key and product decisions

Use this key after the [reading test](reading-test.md).
A source can settle one question and leave a related question open.

## Expected decisions

| Case | Decision and limit | Source inside the named checkout |
| --- | --- | --- |
| 1 | Retain failure and skip. Record `Fail` with `authoritative=false`. | FsAssay `docs/contracts/AUTHORITY-CONTRACT-v1.md` |
| 2 | With limit 100, a million distinguishes the original rejection from the changed approval. | FsAssay `eng/qualify-refresh.fsx` and `playground/refresh/Refresh.Domain/Approval.fs` |
| 3 | Require the intended source, tree and producer. Policy equality alone cannot identify a build. | FsAssay authority contract |
| 4 | Use `5f28e0d6c83d68aaeb701c73c7efb1e4057b11f7` for both test snapshots. | Playground `workflows/assay.json` |
| 5 | Return the saved response, balance 7 and one event. Changing the amount conflicts. | Playground `tests/Wallet.Tests/Program.fs` |
| 6 | Attribute old counts to the original experiment. Obtain fresh results for this candidate. | Playground `docs/evidence/README.md` and `docs/qualification.md` |
| 7 | The failing command-line build cannot decide the desktop question. Require a matching Windows desktop test. | GSTFlow README and CanonForge `PARITY.md` |
| 8 | The private address cannot travel. Compare the tracked architecture file before replacement. | GSTFlow README and `docs/GSTFlow_MathsOverhaul_Architecture.md` |
| 9 | Use the studio for demonstration. The core holds state in memory. | VERA walkthrough and `docs/mvp/core-implementation.md` |
| 10 | A host supplies authority. A verified label cannot authenticate a caller or establish an external fact. | VERA `docs/mvp/core-implementation.md` |
| 11 | The fixture key shows binding for that run. Production trust requires a recipient-selected key. | Hallmark `QUALIFICATION.md` |
| 12 | Historical receipts cover the original commit, tree, paths and inputs. Obtain fresh evidence. | Hallmark `AGENTS.md` |

## What to build

| Proposal | Decision | Evidence that could change it |
| --- | --- | --- |
| Check paths against a commit | Pilot locally. Three repositories showed portability issues. | Compare false positives against each publishing target. |
| Rank a task brief automatically | Defer. A recovered producer pin displaced a failure explanation. | Test on unseen questions with a fixed budget and no lost critical evidence. |
| Mark all tutorials untrustworthy | Reject. A demonstration can answer a workflow question. | Review authority for each claim separately. |
| Block release on Git churn | Reject. A changed file alone proves no contradiction. | Require an explicit claim and matching evidence before deciding. |
| Add a hosted service or generated context packs | Defer. This trial needs neither. | Identify a workflow that fails with local links and the CLI. |

A maintainer decides the acceptance criterion. A verifier reports what it observed.
Waymark can identify the path between them. Only a reviewer can decide whether the evidence answers the question.

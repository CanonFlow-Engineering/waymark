# Verify a push on local Forgejo

The private `arun/waymark` repository runs the [workflow](../.forgejo/workflows/waymark.yml) on pushes and manual dispatch.
Use the `forgejo` remote for local work. Check its address before pushing a branch.

```sh
git remote get-url --push forgejo
git push forgejo HEAD:refs/heads/review
```

The local address is `http://localhost:3000/arun/waymark.git`.
Open [Waymark Actions](http://localhost:3000/arun/waymark/actions) and match the run to your commit.
Wait for that run to finish before pushing again. A newer push can cancel the older run.

## What runs

The checkout step verifies the event commit before running [the verification script](../eng/verify.sh).
A locked restore and Release build come first.
After that, the job records three independent exit codes.

| Stage | Expected result |
| --- | --- |
| Waymark | All tracked Markdown pages and headings pass. The [example digest](../tests/fixtures/index.json) matches. |
| Tests | Run at least 72 tests and save the test report. |
| FsAssay | Run the registered suite under the [locked policy](../fsassay-policy.lock.json). Keep the raw receipt. |

Every check must succeed. A page without local paths makes the Waymark check incomplete.
A failed check and a cancelled job each leave the commit without a successful run.
A successful job covers this commit and the selected checks only.
The workflow does not publish packages or change branch protection.

For a local rehearsal, use a clean checkout and the [verification toolchain](verification.md).
Put `fsassay` on the command search path. Run `bash eng/verify.sh` from the repository root.

## Find the evidence

Copy the evidence directory name from the job log. It includes the commit and a unique suffix.
On the Docker host, substitute that name for `run_directory` in this example.

```sh
destination=$(mktemp -d)
docker cp cf-waymark-ci:/evidence/run_directory/. "$destination"
cat "$destination/source" "$destination/exit"
```

Compare the first line of `source` with the event commit. The second line identifies the tree.
Read `waymark.json` for the page, line, heading status and binding results.
Inspect `tests/`, `fsassay.json`, `assessment.json` and `registered/` for the other checks.
A cancelled run can leave partial files. Use the Forgejo run status when reviewing those files.

## Maintain the local runner

The runner uses the [container definition](../.forgejo/runner/Containerfile) and [runner settings](../.forgejo/runner/runner.yaml).
The runner label is `waymark-dotnet-10`. Jobs run inside the persistent runner container.
Restrict push access to trusted maintainers. Jobs share the runner identity and evidence volume.
The container has no Docker socket or developer home mount.

| Resource | Purpose |
| --- | --- |
| `cf-waymark-ci` container | Runs one job at a time as a non-root user. |
| `cf-waymark-ci` internal network | Connects the runner to Forgejo through the `forgejo-waymark` alias. |
| `cf-waymark-ci-state` volume | Holds private runner registration. Keep it read-only during jobs. |
| `cf-waymark-ci-evidence` volume | Stores separate run directories. Monitor disk use and archive records before removal. |

Use `docker stop cf-waymark-ci` to pause the runner after active jobs finish.
Use `docker start cf-waymark-ci` to resume it.
If Forgejo replaces its server container, check the network alias before restarting the runner.

The image contains SDK 10.0.301, runtime 11.0.0, FsAssay 1.0.4 and runner 13.2.2.
It restores from an offline feed. Refresh the feed when a package lock changes.
Runner image changes require a local rebuild. Editing the container definition alone leaves running jobs unchanged.

### Prepare an offline build

Use a private staging directory outside the checkout. Copy the container definition and runner settings there.
Add these inputs for Linux x64.

- `forgejo-runner` contains the verified executable.
- `fsassay/` contains the installed tool and its hidden `.store/` directory.
- `runtime/` contains the .NET 11 host, `host/fxr/11.0.0/` and `shared/Microsoft.NETCore.App/11.0.0/`.
- `feed/` contains the package archives for all three lock files, including transitive dependencies.

Keep registration data outside this directory. Use a distinct tag for each trial image.
With the pinned base image cached, run this command from the staging directory.

```sh
docker build --network=none --pull=false -f Containerfile -t canonflow/waymark-ci:trial .
```

Test the new image with a clean checkout before replacing the active runner.
Keep the previous image and evidence volume available for recovery.

## Check another repository

Each repository has its own [workflow](../.forgejo/consumer/waymark.yml.in) and registered runner.
Use **Actions** to open **Waymark documentation**. Match the run to the event commit.

| Event | What a successful job means |
| --- | --- |
| Push | No new local observations against either reference commit. Read the candidate result for existing problems. |
| Manual run | Waymark returned zero. The selected pages and headings passed. |

For a full check, select **Run workflow** and choose the branch.
The manual job returns Waymark's exit code. Zero means complete, one means broken and two means incomplete.
A setup failure can also stop a job. Check the log and the saved files.

The [fetch script](../.forgejo/consumer/fetch.sh) gets the event commit from local Forgejo.
The [review script](../.forgejo/consumer/review.sh) reads every tracked Markdown page with a `.md` extension, ignoring extension case.
It checks local paths and Markdown headings. It runs no project code.
It does not check external destinations or bind evidence files.

On push, the workflow compares the candidate with the commit before installation.
It also compares with the previous branch tip when Forgejo supplies a different, nonzero identifier.
This second comparison detects a problem that returns after a repair.
A new branch can lack that second reference.
A missing required commit stops the job.

The [comparison rules](../.forgejo/consumer/findings.jq) count each occurrence, including duplicates.
They compare page, line, status and available target details. Moving a broken link can fail the job.
A new page without a local path also fails the comparison.
Review the page before adding a link. Standalone text can be useful without a local link.

### Read the results

Find the repository number in Forgejo. For repository 11 the container is `cf-waymark-r11`.
Copy the evidence as above, using that container name.
Read `source` for the engine revision, repository, event, candidate and any reference commits.

| File | Contents |
| --- | --- |
| `candidate.json` and `candidate.exit` | Full Waymark report and original exit code |
| `candidate.issues.json` | Every open observation, including pages without local paths |
| `reference-1.new.json` | New observations since installation |
| `reference-2.new.json` | New observations since the previous tip |
| `exit` | Job exit code after comparison or strict review |

The log shows a sample. Keep the full files for review.

### Install and maintain a reader

Use the [reader image](../.forgejo/consumer/Containerfile) with the [reader settings](../.forgejo/consumer/runner.yaml).
Stage the settings, both runtime scripts and the comparison rules beside the container definition.
Copy the Release command output into `cli/`. Use the revision in `WAYMARK_SOURCE`.
Include `jq` and its libraries `lib/libjq.so.1` and `lib/libonig.so.5`.
The image checks the hashes of the Waymark assembly and `jq`.
Run [the comparison tests](../.forgejo/consumer/test.sh) with Git, Bash, Waymark and `jq` available.

```sh
bash .forgejo/consumer/test.sh
```

Build offline as above with a separate image tag.
Register one runner per repository with the label `waymark-reader-v1:host`.
Use the internal network and the same trust restrictions as the Waymark runner.
Mount the registration volume read-only at `/state` and the evidence volume at `/evidence`.
Use a read-only root filesystem and writable temporary storage at `/tmp`.
Keep the registration token outside the image, repository and logs.

Replace `__BASE__` in the template with the full commit identifier before installation.
Save the result as `.forgejo/workflows/waymark.yml`. Check existing workflow discovery before installing.
Forgejo can prefer this directory over `.github/workflows`.
Only pushes to branches containing the workflow trigger this check.
A failed job blocks a merge only when branch protection requires the check.
Keep the original reference when updating the workflow.
Test reader upgrades on a trial branch before replacing the active image.

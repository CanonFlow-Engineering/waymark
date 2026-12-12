#!/usr/bin/env bash
# Run from a clean Waymark checkout. Leave receipts outside the source tree.
set -euo pipefail

revision=$(git rev-parse --verify HEAD)
if [[ $revision != "${FORGEJO_SHA:-$revision}" ]]; then
    printf 'The event commit differs from the checkout.\n' >&2
    exit 3
fi
status=$(git status --porcelain)
if [[ -n $status ]]; then
    printf 'Use a clean checkout for verification.\n' >&2
    exit 3
fi

root=${WAYMARK_EVIDENCE_ROOT:-${TMPDIR:-/tmp}}
out=$(mktemp -d -- "$root/waymark-$revision.XXXXXXXX")
printf 'Evidence directory %s\n' "$out"
trap 'printf "%s\n" "$?" > "$out/exit"' EXIT
git rev-parse HEAD 'HEAD^{tree}' > "$out/source"
dotnet --version > "$out/sdk"
cat -- "$out/source" "$out/sdk"

dotnet restore Waymark.slnx --locked-mode
dotnet build Waymark.slnx -c Release --no-restore

git ls-tree -r -z --name-only "$revision" > "$out/tree.nul"
pages=()
while IFS= read -r -d '' path; do
    case $path in
        *.[mM][dD]) pages+=(--page "$path") ;;
    esac
done < "$out/tree.nul"
if ((${#pages[@]} == 0)); then
    printf 'The commit has no Markdown pages.\n' >&2
    exit 2
fi
printf 'Checking %d Markdown pages, headings and the example digest.\n' "$((${#pages[@]} / 2))"
docs=0
if dotnet src/Waymark.Cli/bin/Release/net10.0/waymark.dll check \
    --revision "$revision" "${pages[@]}" --headings \
    --bind tests/fixtures/index.json /example/sha256 tests/fixtures/sample.txt > "$out/waymark.json"; then
    printf 'Waymark complete for %s\n' "$revision"
else
    docs=$?
    cat -- "$out/waymark.json"
    printf 'Waymark returned %d. See the page, line and binding details above.\n' "$docs" >&2
fi
printf '%d\n' "$docs" > "$out/waymark.exit"

# A fixture change can break both the documentation and an application test.
# Record each result even when a previous check failed.
tests=0
dotnet test --project tests/Waymark.Tests/Waymark.Tests.fsproj --no-build --no-restore \
    -c Release -- --minimum-expected-tests 72 --report-trx --results-directory "$out/tests" || tests=$?
printf '%d\n' "$tests" > "$out/tests.exit"
assay=0
fsassay verify --configuration Release --out-json "$out/fsassay.json" \
    --assessment-json "$out/assessment.json" --test-artifacts "$out/registered" Waymark.slnx || assay=$?
printf '%d\n' "$assay" > "$out/fsassay.exit"
printf 'Exit codes for Waymark %d, tests %d, FsAssay %d\n' "$docs" "$tests" "$assay"
if ((assay != 0)); then exit "$assay"; fi
if ((tests != 0)); then exit "$tests"; fi
exit "$docs"

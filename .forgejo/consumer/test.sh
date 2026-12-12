#!/usr/bin/env bash
# Exercise the deployed comparison script with real commits and a real Waymark executable.
set -euo pipefail
here=$(dirname -- "${BASH_SOURCE[0]}")
temp=$(mktemp -d)
trap 'rm -rf -- "$temp"' EXIT
repo="$temp/pages"
git init -q "$repo"
git -C "$repo" config user.name 'Waymark test'
git -C "$repo" config user.email 'test@localhost.invalid'
git -C "$repo" config commit.gpgsign false

snapshot() {
    git -C "$repo" add --all
    git -C "$repo" commit -qm "$1"
    git -C "$repo" rev-parse HEAD
}

expect_review() {
    local name=$1 expected=$2 raw=$3 code=0
    shift 3
    local evidence="$temp/$name"
    mkdir "$evidence"
    bash "$here/review.sh" "$repo" "$evidence" "$@" > "$evidence/log" 2>&1 || code=$?
    if [[ $code != "$expected" || $(cat "$evidence/exit") != "$expected" ||
          $(cat "$evidence/candidate.exit") != "$raw" ]]; then
        cat "$evidence/log" >&2
        printf '%s: got job exit %d, expected %d and Waymark exit %d\n' "$name" "$code" "$expected" "$raw" >&2
        exit 1
    fi
    printf '%s job %d, Waymark %d\n' "$name" "$code" "$raw"
}

page="$repo/Read me.MD"
printf '# Start\n\n[Start](#start)\n' > "$page"
good=$(snapshot complete)
expect_review strict-complete 0 0 "$good"

printf '# Start\n\n[Lost](#absent)\n' > "$page"
broken=$(snapshot missing)
expect_review strict-broken 1 1 "$broken"
expect_review inherited 0 1 "$broken" "$broken"
jq -e 'length == 0' "$temp/inherited/reference-1.new.json" > /dev/null
expect_review repaired 0 0 "$good" "$broken"
expect_review reintroduced 1 1 "$broken" "$broken" "$good"
jq -e 'length == 1 and .[0][2] == "missing"' "$temp/reintroduced/reference-2.new.json" > /dev/null

printf '# Start\n\n[Lost](#absent) [Lost](#absent)\n' > "$page"
duplicate=$(snapshot duplicate)
expect_review duplicate 1 1 "$duplicate" "$broken"
jq -e 'length == 1 and .[0][1] == 3' "$temp/duplicate/reference-1.new.json" > /dev/null

printf '# Start\n\n[Start](#start)\n' > "$page"
printf '# Alone\n' > "$repo/New page.md"
alone=$(snapshot incomplete)
expect_review strict-incomplete 2 2 "$alone"
expect_review new-incomplete 1 2 "$alone" "$good"
jq -e '. == [["New page.md",0,"no-local-path"]]' "$temp/new-incomplete/reference-1.new.json" > /dev/null

printf '\377\n' > "$repo/New page.md"
invalid=$(snapshot unavailable)
expect_review invalid-input 1 2 "$invalid" "$alone"
jq -e '.[0][2] == "unavailable"' "$temp/invalid-input/reference-1.new.json" > /dev/null

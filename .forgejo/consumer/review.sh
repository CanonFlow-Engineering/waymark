#!/usr/bin/env bash
# Arguments are a bare repository, fresh evidence directory and one to three commit IDs.
set -euo pipefail
repo=${1:?}
out=${2:?}
shift 2
(( $# >= 1 && $# <= 3 ))
here=$(dirname -- "${BASH_SOURCE[0]}")
trap 'printf "%d\n" "$?" > "$out/exit"' EXIT

inspect_revision() {
    local label=$1 revision=$2 path code=0
    local -a pages=()
    [[ $revision =~ ^[0-9a-f]{40}$ ]]
    git -C "$repo" ls-tree -r -z --name-only "$revision" > "$out/$label.nul"
    while IFS= read -r -d '' path; do
        case $path in
            *.[mM][dD]) pages+=(--page "$path") ;;
        esac
    done < "$out/$label.nul"
    if ((${#pages[@]} == 0)); then
        printf 'No Markdown input in %s.\n' "$revision" >&2
        exit 2
    fi
    waymark check --repo "$repo" --revision "$revision" --headings "${pages[@]}" > "$out/$label.json" || code=$?
    printf '%d\n' "$code" > "$out/$label.exit"
    ((code <= 2)) || exit "$code"
    jq -e --arg sha "$revision" --argjson count "$((${#pages[@]} / 2))" --argjson code "$code" '
        .schema == "waymark-check/0.2" and .revision == $sha and
        .headingProfile == "markdig-0.41.3-github" and (.pages | length) == $count and
        .result == ["complete", "broken", "incomplete"][$code]' "$out/$label.json" > /dev/null
    jq -f "$here/findings.jq" "$out/$label.json" > "$out/$label.issues.json"
    printf '%s %s, pages %d, Waymark %s, exit %d\n' "$label" "$revision" \
        "$((${#pages[@]} / 2))" "$(jq -r .result "$out/$label.json")" "$code"
    if ((code != 0)) && ! jq -e 'length > 0' "$out/$label.issues.json" > /dev/null; then
        printf 'Unclassified nonzero result.\n' >&2
        exit 3
    fi
}

inspect_revision candidate "$1"
printf 'Open observations by category\n'
jq -c 'group_by(.[2]) | map({kind: .[0][2], count: length})' "$out/candidate.issues.json"
jq -c '[.[] | select(.[2] != "no-local-path")][:30][]' "$out/candidate.issues.json"
if (($# == 1)); then
    printf 'Strict dispatch uses the full Waymark exit code.\n'
    exit "$(cat "$out/candidate.exit")"
fi

# Compare each occurrence count with both the adoption commit and the previous push.
shift
number=0
changed=0
for revision in "$@"; do
    number=$((number + 1))
    key="reference-$number"
    inspect_revision "$key" "$revision"
    jq -s '
        def counts: group_by(.) | map({key:(.[0]|tojson),value:length}) | from_entries;
        (.[1] | counts) as $old |
        [.[0] | group_by(.)[] | .[($old[.[0]|tojson] // 0):][]]
    ' "$out/candidate.issues.json" "$out/$key.issues.json" > "$out/$key.new.json"
    if jq -e 'length > 0' "$out/$key.new.json" >/dev/null; then
        printf 'New observations against %s\n' "$revision"
        jq -c '.[:30][]' "$out/$key.new.json"
        changed=1
    fi
done
if ((changed)); then exit 1; fi
printf 'No new local observations. The full result above still applies.\n'

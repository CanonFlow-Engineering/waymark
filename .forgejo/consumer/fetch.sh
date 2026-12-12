#!/usr/bin/env bash
set -euo pipefail

[[ ${FORGEJO_REPOSITORY:?} =~ ^arun/[A-Za-z0-9._-]+$ ]]
[[ ${WAYMARK_SOURCE:?} == adcfa604eb1ee3f569af952c545ae0c12bbf0e82 ]]
[[ ${WAYMARK_EVENT:?} == push || $WAYMARK_EVENT == workflow_dispatch ]]
candidate=${FORGEJO_SHA:?}
revisions=("$candidate")
if [[ $WAYMARK_EVENT == push ]]; then
    revisions+=("${WAYMARK_BASE:?}")
    if [[ -n ${WAYMARK_BEFORE:-} && ! $WAYMARK_BEFORE =~ ^0+$ && $WAYMARK_BEFORE != "$WAYMARK_BASE" ]]; then
        revisions+=("$WAYMARK_BEFORE")
    fi
fi
for revision in "${revisions[@]}"; do
    [[ $revision =~ ^[0-9a-f]{40}$ ]]
done

out=$(mktemp -d "/evidence/waymark-$candidate.XXXXXXXX")
printf 'Evidence directory %s\n' "$out"
printf '%s\n' "$WAYMARK_SOURCE" "$FORGEJO_REPOSITORY" "$WAYMARK_EVENT" "${revisions[@]}" > "$out/source"
printf 'Engine %s. Repository %s. Event %s. Commit %s.\n' "$WAYMARK_SOURCE" "$FORGEJO_REPOSITORY" "$WAYMARK_EVENT" "$candidate"
git init --bare --quiet objects.git
auth=$(printf 'x-access-token:%s' "${FORGEJO_TOKEN:?}" | base64 -w0)
GIT_CONFIG_COUNT=1 GIT_CONFIG_KEY_0=http.extraHeader \
    GIT_CONFIG_VALUE_0="Authorization: Basic $auth" GIT_TERMINAL_PROMPT=0 \
    git -C objects.git -c http.followRedirects=false fetch --quiet --depth=1 --no-tags \
    "http://forgejo-waymark:3000/$FORGEJO_REPOSITORY.git" "${revisions[@]}"
unset auth FORGEJO_TOKEN GITHUB_TOKEN
exec /opt/reader/review.sh objects.git "$out" "${revisions[@]}"

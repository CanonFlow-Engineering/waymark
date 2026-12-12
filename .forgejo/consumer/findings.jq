# One row per unresolved local observation. Retain duplicate occurrences.
[
  .pages[] as $p |
  if $p.unavailable != "" then
    [$p.page, 0, "unavailable", $p.unavailable]
  elif ([$p.links[] | select(.status != "external")] | length) == 0 then
    [$p.page, 0, "no-local-path"]
  else
    $p.links[] |
    if .status != "external" and .status != "present" then
      [$p.page, .line, .status, .path]
    elif .heading == "missing" or .heading == "unavailable" then
      [$p.page, .line, .heading, .path, .fragment, .reason]
    else empty end
  end
] | sort

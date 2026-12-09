#!/usr/bin/env bash
set -uo pipefail
cd "$(dirname "$0")/../.."

planted=tools/conventions-planted
expected=$planted/expected
conventions=(dotnet "tools/Sofa.Conventions/bin/${CONFIGURATION:-Release}/net11.0/Sofa.Conventions.dll")
failed=0

refused_as_expected() {
  local name=$1
  shift
  local reported
  reported=$("$@")
  if [ $? -eq 0 ]; then
    echo "::error::$name passed its planted violations"
    failed=1
  fi
  if ! diff -u "$expected/$name.txt" <(printf '%s\n' "$reported" | grep '^::'); then
    echo "::error::$name reported other than its planted violations, as above"
    failed=1
  fi
}

branches() {
  local refused=0 branch
  while read -r branch; do
    "${conventions[@]}" branch "$branch" || refused=1
  done < "$planted/branches.txt"
  return $refused
}

refused_as_expected code "${conventions[@]}" code "$planted/src" "$planted/web/src"
refused_as_expected commits "${conventions[@]}" commits < "$planted/commits.txt"
refused_as_expected branches branches
refused_as_expected comments node web/conventions/comments.ts "$planted/web/src"
refused_as_expected vendors node web/conventions/vendors.ts "$planted/web/src"
refused_as_expected components web/node_modules/.bin/oxlint --format github -c web/.oxlintrc.json "$planted/web/src"
refused_as_expected clones node web/conventions/clones.ts "$planted/clones/src/Sofa.Flow" "$planted/clones/src/Sofa.Code"

exit $failed

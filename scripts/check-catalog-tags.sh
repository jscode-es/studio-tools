#!/usr/bin/env bash
# Checks that every module of catalog/modules.json has its tag <package>-v<version> in the remote repository
# and that the catalog version matches the package.json of the package. Exits with 1 when something is missing:
# the Module Manager cannot install a version without its tag.
# Usage: bash scripts/check-catalog-tags.sh [remote]   (default remote: origin)
set -euo pipefail

cd "$(git rev-parse --show-toplevel)"
remote="${1:-origin}"

tags="$(git ls-remote --tags "$remote" | sed -n 's#.*refs/tags/\(.*\)$#\1#p' | sed 's/\^{}$//' | sort -u)"
status=0

while IFS='|' read -r name version; do
  tag="${name}-v${version}"
  manifest="Packages/${name}/package.json"
  actual="$(sed -n 's/.*"version"[[:space:]]*:[[:space:]]*"\([^"]*\)".*/\1/p' "$manifest" | head -n 1)"

  if [ "$actual" != "$version" ]; then
    echo "MISMATCH ${name}: catalog ${version}, package.json ${actual}"
    status=1
  fi

  if printf '%s\n' "$tags" | grep -qx -- "$tag"; then
    echo "ok       ${tag}"
  else
    echo "MISSING  ${tag}"
    status=1
  fi
done < <(
  tr -d '\n' < catalog/modules.json \
    | grep -o '"packageName"[^}]*' \
    | sed -n 's/.*"packageName"[[:space:]]*:[[:space:]]*"\([^"]*\)".*"version"[[:space:]]*:[[:space:]]*"\([^"]*\)".*/\1|\2/p'
)

exit "$status"

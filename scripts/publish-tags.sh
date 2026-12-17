#!/usr/bin/env bash
# Creates the tag <package>-v<version> for every package in Packages/ that does not have it yet,
# on the current commit, and pushes only those tags. Run it on main after the merge.
# Usage: scripts/publish-tags.sh [--dry-run]
set -euo pipefail

dry_run=false
if [ "${1:-}" = "--dry-run" ]; then
  dry_run=true
fi

cd "$(git rev-parse --show-toplevel)"

branch="$(git rev-parse --abbrev-ref HEAD)"
if [ "$branch" != "main" ]; then
  echo "You are on '$branch'. Tags go on main after the merge: run 'git checkout main && git pull' first." >&2
  exit 1
fi

if [ -n "$(git status --porcelain)" ]; then
  echo "The working tree has changes. Commit or stash them first." >&2
  exit 1
fi

created=()
for manifest in Packages/*/package.json; do
  name="$(sed -n 's/.*"name"[[:space:]]*:[[:space:]]*"\([^"]*\)".*/\1/p' "$manifest" | head -n 1)"
  version="$(sed -n 's/.*"version"[[:space:]]*:[[:space:]]*"\([^"]*\)".*/\1/p' "$manifest" | head -n 1)"
  tag="${name}-v${version}"

  if git rev-parse -q --verify "refs/tags/${tag}" >/dev/null; then
    echo "exists   ${tag}"
    continue
  fi

  echo "creating ${tag}"
  if [ "$dry_run" = false ]; then
    git tag -a "${tag}" -m "${name} ${version}"
    created+=("${tag}")
  fi
done

if [ "$dry_run" = true ]; then
  echo "Dry run: nothing was created or pushed."
  exit 0
fi

if [ "${#created[@]}" -eq 0 ]; then
  echo "No new tags."
  exit 0
fi

git push origin "${created[@]}"
echo "Pushed ${#created[@]} tag(s)."

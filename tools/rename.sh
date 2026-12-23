#!/usr/bin/env bash
# Renames the project: package ids, namespaces, assemblies, files, and directories.
# Usage: tools/rename.sh <Name>
# <Name> is a dotted C# identifier, for example Contoso.Enums.
# The current name comes from the solution file. Type names such as SmartEnum<T> do not change.
set -euo pipefail
export LC_ALL=C

new="${1:-}"
if ! [[ "$new" =~ ^[A-Za-z_][A-Za-z0-9_]*(\.[A-Za-z_][A-Za-z0-9_]*)*$ ]]; then
  echo "usage: tools/rename.sh <Name>, where <Name> is a dotted C# identifier" >&2
  exit 2
fi

cd "$(dirname "${BASH_SOURCE[0]}")/.."
if [[ -n "$(git status --porcelain)" ]]; then
  echo "error: commit your changes first, so that you can review and undo the rename" >&2
  exit 1
fi

solutions=(*.sln)
old="${solutions[0]%.sln}"
[[ "$old" != "$new" ]] || { echo "error: the name is already $new" >&2; exit 1; }

export OLD="$old" NEW="$new"
git grep -lzIF -e "$old" -- ':!LICENSE' | xargs -0 perl -pi -e 's/\Q$ENV{OLD}\E/$ENV{NEW}/g'
# A Markdown link to a heading has the name in lowercase and without dots.
OLD="$(tr -d . <<< "$old" | tr '[:upper:]' '[:lower:]')" NEW="$(tr -d . <<< "$new" | tr '[:upper:]' '[:lower:]')" \
  perl -pi -e 's/\(#[^)]*\K\Q$ENV{OLD}\E/$ENV{NEW}/g' README.md

# Move the deepest paths first, so that each parent directory still exists.
git ls-files -z | perl -0ne 'chomp; while (length) { $seen{$_}++ or print "$_\0"; s{/?[^/]*$}{} }' \
  | perl -0e 'chomp(@p = <>); print map "$_\0", sort { ($b =~ tr{/}{}) <=> ($a =~ tr{/}{}) } @p' \
  | while IFS= read -r -d '' path; do
      base="$(basename "$path")"
      renamed="${base//"$old"/$new}"
      [[ "$base" == "$renamed" ]] || git mv "$path" "$(dirname "$path")/$renamed"
    done

git add -A
echo "Renamed $old to $new. Delete the old bin and obj directories, build, and review the staged changes."

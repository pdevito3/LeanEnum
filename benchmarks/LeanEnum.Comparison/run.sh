#!/usr/bin/env bash
# Compares Ardalis.SmartEnum 8.2.0 from NuGet with this repository.
# Usage: benchmarks/LeanEnum.Comparison/run.sh [runs]
# Builds both sides in Release, then alternates them. Prints the median and range of each metric in TSV.
set -euo pipefail
export LC_ALL=C

runs="${1:-10}"
project="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
results="$(mktemp -d)"
trap 'rm -rf "$results"' EXIT

dotnet build "$project" -c Release --nologo -v quiet -clp:ErrorsOnly -p:Upstream=true >&2
dotnet build "$project" -c Release --nologo -v quiet -clp:ErrorsOnly >&2

upstream="$(find "$project/bin/upstream/Release" -name LeanEnum.Comparison.dll | head -1)"
fork="$(find "$project/bin/Release" -name LeanEnum.Comparison.dll | head -1)"

for ((run = 1; run <= runs; run++)); do
  # Swap the order in each run, so that neither side always runs first.
  if ((run % 2)); then
    dotnet "$upstream" >> "$results/upstream"
    dotnet "$fork" >> "$results/fork"
  else
    dotnet "$fork" >> "$results/fork"
    dotnet "$upstream" >> "$results/upstream"
  fi
done

summarize() {
  sort -t $'\t' -k1,1 -k2,2n "$1" | awk -F '\t' '
    function flush() { if (n) printf "%s\t%s\t%s\t%s\n", metric, (n % 2 ? v[(n + 1) / 2] : (v[n / 2] + v[n / 2 + 1]) / 2), v[1], v[n] }
    $1 != metric { flush(); metric = $1; n = 0 }
    { v[++n] = $2 }
    END { flush() }'
}

echo "runs per side: $runs"
printf 'metric\tupstream median\tmin\tmax\tfork median\tmin\tmax\n'
join -t $'\t' <(summarize "$results/upstream") <(summarize "$results/fork")

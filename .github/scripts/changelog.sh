#!/usr/bin/env bash
set -euo pipefail
sed '1s/^\xEF\xBB\xBF//; s/\r$//' CHANGELOG.md | awk -v v="$1" '
  /^# / { if (p) exit; p = ($0 == "# " v); next }
  p'
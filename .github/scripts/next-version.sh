#!/usr/bin/env bash
set -euo pipefail

# The project sets the first version of each series. Further pushes increment the patch.
base=$1
previous=${2:-}
pattern='^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$'
[[ $base =~ $pattern && ( -z $previous || $previous =~ $pattern ) ]] || exit 1
if [[ -z $previous ]] || ! printf '%s\n' "$base" "$previous" | sort -V -C; then
  echo "$base"
elif [[ ${previous%.*} == "${base%.*}" ]]; then
  echo "${previous%.*}.$((10#${previous##*.} + 1))"
else
  echo "Project series behind latest release $previous" >&2
  exit 1
fi

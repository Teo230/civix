#!/usr/bin/env bash
set -euo pipefail

next() { bash .github/scripts/next-version.sh "$@"; }
[[ $(next 0.4.0 0.3.9) == 0.4.0 ]]
[[ $(next 0.4.0 0.4.0) == 0.4.1 ]]
[[ $(next 0.3.0) == 0.3.0 ]]
[[ $(next 0.3.0 0.2.0) == 0.3.0 ]]
[[ $(next 0.3.0 0.2.12) == 0.3.0 ]]
[[ $(next 0.3.0 0.3.0) == 0.3.1 ]]
[[ $(next 0.3.0 0.3.9) == 0.3.10 ]]
[[ $(next 0.3.5 0.3.2) == 0.3.5 ]]
if next 0.3.0 0.4.0 2>/dev/null; then exit 1; fi
if next 0.3.invalid; then exit 1; fi

#!/bin/sh
# every check, side by side. sh checks/all.sh [--prove] [--today <the ferry rig as delivered>]
cd "$(dirname "$0")/.." || exit 1
T=$(mktemp -d); P=""; [ "$1" = "--prove" ] && { P="--prove"; shift; }
for c in region seams shores ways sea land rooms handover day ferry terminal pictures; do ( node checks/$c.cjs $P "$@" > "$T/$c" 2>&1 || echo "NOT ALL WELL: $c" >> "$T/$c" ) & done
[ -z "$P" ] && ( node checks/hull-layout-check.mjs 2>&1 | grep -E 'FAIL|RESULT' > "$T/layout" ) &
wait; cat "$T"/*; ! grep -q 'NOT ALL WELL\|FAIL' "$T"/*; r=$?; rm -r "$T"; exit $r

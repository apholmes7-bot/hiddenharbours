#!/bin/sh
# One ship: her walk written, both checkers and the broken-on-purpose run, her sheets; parts side by side.  sh checks/all.sh <hull id>
cd "$(dirname "$0")/.." || exit 1
T=${TMPDIR:-/tmp}
node checks/hull-walk.mjs --hull "$1" --write
node checks/hull-layout-check.mjs --hull "$1" > "$T/$1.layout" 2>&1 &
(node checks/ship-checks.mjs --hull "$1" > "$T/$1.own" 2>&1; node checks/ship-checks.mjs --hull "$1" --break > "$T/$1.break" 2>&1) &
(node checks/sheets.mjs --hull "$1" --part ad > "$T/$1.sheets" 2>&1) &
(node checks/sheets.mjs --hull "$1" --part bc > "$T/$1.sheets2" 2>&1) &
wait
grep -E "FAIL|threw|weight|walk it|gear r|colours" "$T/$1.own" | cut -c1-420; grep -E "FAIL|/30 +berth" "$T/$1.layout" | grep -v " 30/30" | cut -c1-260; grep -E "NOT CAUGHT|RESULT" "$T/$1.break" | cut -c1-160; grep -i error "$T/$1.sheets" "$T/$1.sheets2"

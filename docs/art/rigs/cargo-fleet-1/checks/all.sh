#!/bin/sh
# One ship: walk written, both checkers, her sheets.  sh checks/all.sh <hull id>
cd "$(dirname "$0")/.." || exit 1
node checks/hull-walk.mjs --hull "$1" --write
node checks/ship-checks.mjs --hull "$1" > "/tmp/$1.own" 2>&1 & node checks/hull-layout-check.mjs --hull "$1" > "/tmp/$1.layout" 2>&1 & node checks/sheets.mjs --hull "$1" > "/tmp/$1.sheets" 2>&1 & wait
grep -E "FAIL|threw|weight|walk it|gear r|colours" "/tmp/$1.own" | cut -c1-420; grep -E "FAIL|/30 +berth" "/tmp/$1.layout" | grep -v " 30/30" | cut -c1-260; grep -i error "/tmp/$1.sheets"

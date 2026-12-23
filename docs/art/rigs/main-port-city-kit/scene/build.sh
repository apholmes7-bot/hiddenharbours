#!/usr/bin/env bash
# Draw the scene from its rigs. build.sh <workDir> <gate|key> [cells|ground|compose ...]   (no step named: all three)
# Four processes at a time; a cell already in <workDir>/cells is kept unless FORCE=1. The gate takes about 2 minutes, the key scene about 4.
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"; work="$(mkdir -p "$1" && cd "$1" && pwd)"; plan="$2"; shift 2; steps="${*:-cells ground compose}"; cd "$here"
strips=2; [ "$plan" = key ] && strips=6
for step in $steps; do case $step in
  cells) seq 0 3 | xargs -P 4 -I{} node scene.cjs "$plan" "$work/cells" {}/4 ;;
  ground) { for i in $(seq 0 $((strips - 1))); do echo "floor $i/$strips"; done; echo "sea day"; echo "sea dusk"; } | xargs -P 4 -L 1 node ground.cjs "$plan" "$work/ground-$plan" ;;
  compose) node plan.cjs "$plan" > "$work/$plan.json"; printf 'day\ndusk\n' | xargs -P 2 -I{} python3 compose.py "$work/$plan.json" "$work/ground-$plan" "$work/out" "$plan-{}" {} "$work/cells" ;;
esac; done

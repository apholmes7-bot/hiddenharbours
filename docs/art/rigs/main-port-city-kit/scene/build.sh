#!/usr/bin/env bash
# Draw a scene from its rigs. build.sh <workDir> <gate|key|quay|fish|mole|marina|port|region> [cells|ground|compose ...]   (no step named: all three)
# port is the joined waterfront: its ground is drawn in blocks and its pictures are the mini regions, plus strips across every cut for the join check.
# region is the whole 1,280 x 720 m: squares of open country under the same blocks, every mini region, the cuts, and 48 windows that make the picture of the whole. Allow two hours.
# Four processes at a time; a cell already in <workDir>/cells is kept unless FORCE=1. The gate takes about 2 minutes, the key scene about 4.
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"; work="$(mkdir -p "$1" && cd "$1" && pwd)"; plan="$2"; shift 2; steps="${*:-cells ground compose}"; cd "$here"
if [ "$plan" = port ]; then for step in $steps; do case $step in
  cells) seq 0 3 | xargs -P 4 -I{} node scene.cjs port "$work/cells" {}/4 ;;
  ground) node shore.cjs port "$work/ground-port"; seq 0 $(($(node -p "const p = require('./plan.cjs').port; p.floors.length + p.waters.length") - 1)) | xargs -P 4 -I{} node ground.cjs port "$work/ground-port" block {} ;;
  compose) node plan.cjs port > "$work/port.json"; mkdir -p "$work/out"
    { node -p "Object.entries(require('./plan.cjs').port.regions).map(([n, b]) => n + ' ' + b.join(' ')).join('\n')"
      sed -n "s/^    CUTS = //p" sheets.py | python3 -c "import ast, sys; [print('cut-' + n, *b) for n, b in ast.literal_eval(sys.stdin.read()).items()]"
    } | while read -r n b; do for h in day dusk; do printf '%s\0%s\0%s\0' "$n" "$b" "$h"; done; done |
      xargs -0 -P 4 -n 3 sh -c 'WINDOW="$4" python3 compose.py "$1/port.json" "$1/ground-port" "$1/out" "port-$3-$5" "$5" "$1/cells"' sh "$work" - ;;
esac; done; exit; fi
if [ "$plan" = region ]; then g="$work/ground-region"; for step in $steps; do case $step in
  cells) seq 0 3 | xargs -P 4 -I{} node scene.cjs region "$work/cells" {}/4 ;;
  ground) node shore.cjs port "$g"; node shore.cjs region "$g"; seq 0 3 | xargs -P 4 -I{} node groundRegion.cjs "$g" {}/4
    seq 0 $(($(node -p "const p = require('./plan.cjs').region; p.floors.length + p.waters.length") - 1)) | xargs -P 4 -I{} node ground.cjs region "$g" block {} ;;
  compose) node plan.cjs region > "$work/region.json"; mkdir -p "$work/out"; python3 sheets.py "$work/out" - windows | xargs -0 -P 4 -n 3 sh -c 'WINDOW="$4" python3 compose.py "$1/region.json" "$1/ground-region" "$1/out" "region-$3-$5" "$5" "$1/cells"' sh "$work" - ;;
esac; done; exit; fi
read -r strips seas < <(node -p "const p = require('./plan.cjs')['$plan']; (p.strips ? p.strips.length - 1 : 2) + ' ' + (p.seas ? p.seas.length : 1)")
for step in $steps; do case $step in
  cells) seq 0 3 | xargs -P 4 -I{} node scene.cjs "$plan" "$work/cells" {}/4 ;;
  ground) { for i in $(seq 0 $((strips - 1))); do echo "floor $i/$strips"; done; for k in $(seq 0 $((seas - 1))); do echo "sea day $k"; echo "sea dusk $k"; done; } | xargs -P 4 -L 1 node ground.cjs "$plan" "$work/ground-$plan" ;;
  compose) node plan.cjs "$plan" > "$work/$plan.json"; printf 'day\ndusk\n' | xargs -P 2 -I{} python3 compose.py "$work/$plan.json" "$work/ground-$plan" "$work/out" "$plan-{}" {} "$work/cells" ;;
esac; done

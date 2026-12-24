#!/usr/bin/env bash
# Every sheet of proofs/, four at a time: all.sh <workDir> <day|dusk|winter> . About five minutes a set.
set -euo pipefail; cd "$(dirname "$0")"; w="$1"; case $2 in day) h=day s=summer ;; dusk) h=dusk s=summer ;; winter) h=day s=winter ;; esac
node -e "require('./lib/land.cjs').build()"; seq 0 13 | xargs -P 4 -I{} node whole.cjs $h $s {}/14 "$w"; node whole.cjs $h $s join "$w"
{ for c in cut-mill cut-landing cut-bend cut-marsh; do echo "$c $h 0.9 $s"; done; if [ $s = summer ]; then echo "cut-bridge $h 0.9"; for n in bridge landing; do echo "$n $h 2.2"; echo "$n $h -2.2"; done; fi
  if [ $2 = day ]; then for n in leases leases:2; do echo "$n day 2.2"; echo "$n day -2.2"; done; echo "mill_brook day 0.9"; echo "landing day 0.9 summer new"; fi; if [ $2 = dusk ]; then echo "mill_brook dusk 0.9"; echo "leases dusk 0.9"; fi; } | xargs -P 3 -L1 node sheet.cjs

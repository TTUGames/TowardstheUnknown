#!/bin/bash
# place.sh <Ability ...|all>: applies the lines of place.txt, the ability's settings ("@field=value", by timing.py) then the objects of
# its Anniversary VFX prefab (AttackPlace.cs). Out of Play mode; a line can be applied again after a change
cd "$(git -C "$(dirname "$0")" rev-parse --show-toplevel)" || exit 2
A=.claude/skills/attack-inspect/scripts
[ "$1" = all ] && set -- $(grep -v '^#' $A/place.txt | cut -d' ' -f1)
for name in "$@"; do
  settings=$(grep "^$name " $A/place.txt | tr ' ' '\n' | sed -n 's/^@//p')
  [ -n "$settings" ] && { python3 $A/timing.py "$name" $settings || exit 1; $A/probe.sh Reload "[\"$name\"]"; }
done
python3 .claude/skills/unity-playtest/scripts/run.py $A/AttackPlace.cs AttackPlace.Run "[\"$(IFS=,; echo "$*")\"]"

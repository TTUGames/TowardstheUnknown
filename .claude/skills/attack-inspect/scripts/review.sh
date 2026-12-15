#!/bin/bash
# Films abilities from close (AttackReview.cs: the game's angle and a side view) in the CombatSandbox, which must be playing, deployed.
#   review.sh <folder> [Ability...]      all the artifacts and patterns without a name; <folder>/<Ability>/{game,side}-000.jpg, frames.txt and {game,side}.mp4
# The place, the length and the frame of each are in review.txt: ability, enemy, distance, seconds, half height
cd "$(git -C "$(dirname "$0")" rev-parse --show-toplevel)" || exit 2
HERE=".claude/skills/attack-inspect/scripts"; RUN="python3 .claude/skills/unity-playtest/scripts/run.py $HERE/AttackReview.cs"
out="$1"; shift
grep -v '^#' "$HERE/review.txt" | while read -r name enemy distance seconds size; do
  [ -z "$name" ] && continue
  if [ $# -gt 0 ] && [[ " $* " != *" $name "* ]]; then continue; fi
  # Along the free row z = 3.5: the player at x = -0.5, the enemy to its right
  x=$distance; [ "$distance" = 0 ] && x=3
  $RUN AttackReview.Stage "[\"$enemy\", -1, 4, $x, 4]" </dev/null >/dev/null || { echo "$name: staging failed, is the CombatSandbox still playing?"; exit 1; }
  sleep 1.5
  rm -f "$out/$name"/{game,side}-*.jpg "$out/$name/frames.txt"
  echo "$name: $($RUN AttackReview.Shoot "[\"$name\", \"$out/$name\", 0.016667, $seconds, $size]" </dev/null | tail -1)"
  for _ in $(seq 1 240); do [ -f "$out/$name/frames.txt" ] && break; sleep 0.5; done
  [ -f "$out/$name/frames.txt" ] || { echo "$name: the film never ended"; exit 1; }
  for view in game side; do
    ffmpeg -nostdin -loglevel error -y -framerate 60 -i "$out/$name/$view-%03d.jpg" -c:v libx264 -crf 21 -preset slow -pix_fmt yuv420p -movflags +faststart -g 10 "$out/$name/$view.mp4"
  done
  sleep 1.5
done

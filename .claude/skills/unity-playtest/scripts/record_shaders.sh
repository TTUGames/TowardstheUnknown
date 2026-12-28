#!/bin/bash
# Records the shader variants each edition shows, for ShaderWarmup (the splash and the switch warm them):
#   record_shaders.sh [Anniversary|Classic]   both editions by default
# For each edition: traces what the game draws (ShaderVariants.cs, a GraphicsStateCollection trace per scene) through the
# menu and its options, every room of the RoomGallery, a combat (deploy, casts, the enemies' turn, the inventory, the pause,
# the kills, the results), every artifact cast on the CombatSandbox's dummy and the enemy showcase, then saves the variants as Data/Editions/<Edition>Shaders and sets them on
# the edition's profile. About 8 minutes an edition. Run it again after adding a shader, a material keyword or a room
cd "$(git rev-parse --show-toplevel)" || exit 2
HERE=".claude/skills/unity-playtest/scripts"
P="$HERE/playtest.sh"
R=".claude/skills/room-inspect/scripts/room.sh"
FILM=".claude/skills/attack-inspect/scripts/AttackFilm.cs"
run() { python3 "$HERE/run.py" "$HERE/ShaderVariants.cs" "ShaderVariants.$1" ${2:+"$2"}; }
# Plays a scene with its trace on, then the steps given
scene() { $P start "$1" 4 >/dev/null; run Begin >/dev/null; sleep "${2:-8}"; }
for edition in ${1:-Anniversary Classic}; do
  unity command editor.playmode stop >/dev/null 2>&1
  $P Editions.Set "[\"$edition\"]" >/dev/null
  run Clear >/dev/null
  scene Assets/Scenes/Game/1-Menu.unity 6
  $P Menus.Options '[1]' >/dev/null; sleep 2
  echo "$edition menu: $(run End)"
  scene Assets/Scenes/Tests/RoomGallery.unity 8
  for room in $($R list | awk '{print $(NF-1)}'); do $R go "$room" >/dev/null; sleep 2; done
  echo "$edition rooms: $(run End)"
  scene Assets/Scenes/Tests/RoomTestScene.unity 8
  $P Combat.Deploy >/dev/null; sleep 2
  for i in 0 1 2 3; do $P Combat.Cast "[$i]" >/dev/null; sleep 3; done
  $P Combat.EndTurn >/dev/null; sleep 12
  $P Bag.Toggle >/dev/null; sleep 1; $P Bag.Toggle >/dev/null
  $P Menus.Pause '[true]' >/dev/null; sleep 1; $P Menus.Pause '[false]' >/dev/null
  $P Combat.HitAll '[999]' >/dev/null; sleep 8
  $P Menus.Results '[false]' >/dev/null; sleep 2
  echo "$edition combat: $(run End)"
  scene Assets/Scenes/Tests/CombatSandbox.unity 8
  $P Combat.Deploy >/dev/null; sleep 1
  cast=0
  for data in Assets/Data/Artifacts/*.asset; do
    name=$(basename "$data" .asset); [ "$name" = ArtifactCatalog ] && continue
    # A dash or a push moved them: next to each other again, two tiles apart
    python3 "$HERE/run.py" "$FILM" AttackFilm.Approach '[2]' >/dev/null
    # Refused while the previous attack still plays
    for try in 1 2 3 4 5 6; do
      result=$(python3 "$HERE/run.py" "$FILM" AttackFilm.Cast "[\"$name\"]")
      [[ "$result" == filming* ]] && { cast=$((cast + 1)); break; }
      sleep 1
    done
    [[ "$result" == filming* ]] || echo "$edition: $name not cast: $result"
    sleep 1.5
  done
  sleep 2
  echo "$edition attacks: $cast cast, $(run End)"
  scene Assets/Scenes/Tests/EnemyShowcase.unity 12
  echo "$edition enemies: $(run End)"
  unity command editor.playmode stop >/dev/null
  run Save "[\"Assets/Data/Editions/${edition}Shaders.shadervariants\", \"$edition\"]"
done
$P Editions.Set '["Anniversary"]' >/dev/null

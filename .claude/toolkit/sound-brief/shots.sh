#!/bin/bash
# The shots of the sound brief, as filmed on 2026-10-02 (the delivered sounds' shots dropped on 2026-12-02): run from the repo root with the editor and Wwise open.
#   .claude/toolkit/sound-brief/shots.sh [shot ...]   (a shot is a function name below)
# Each REC ... STOP pair writes <work>/clips/<name>.mp4, .wav (the Wwise capture) and .json (the voices that started, from
# the profiler). Check each STOP's list: the placeholder must be in it. Then compose.py and make_site.py.
cd "$(git rev-parse --show-toplevel)" || exit 2
# December 2026 completed the last batch. Keep the shot recipes below for explicit re-recordings.
if [ "$#" -eq 0 ]; then
    echo "No pending shots."
    exit 0
fi
source .claude/toolkit/sound-brief/lib.sh

test_room() {
    SCENE Assets/Scenes/Tests/RoomTestScene.unity 15
    BEGIN
    # The deploy, the turns' banners, the refusals, the orbs and the pause have their final sounds (2026-12-02): not filmed
    PT Combat.Deploy >/dev/null; sleep 4
    # The finisher: the enemies at 1 health, the first killed off camera, the last one filmed
    S EnemyHealth 1; APPROACH '1'; CAST BasicDamage; sleep 5
    APPROACH '1'; M "screen 0.75 0.3 0.5" 1
    REC 03_finisher_victoire; sleep 1.5; CAST BasicDamage; sleep 9; STOP
}

gallery() {
    # The gallery's row: SpawnRoom01, Antechamber, TreasureRoom01, CombatRoom01, CombatRoom10 (pools), CombatRoom11 (cliff) to 19, 02 to 09, BossRoom01 (pools, drops)
    SCENE Assets/Scenes/Tests/RoomGallery.unity 20
    BEGIN
    M "screen 0.62 0.75 0.3" 0.5
    REC 13_ambiance_grotte; sleep 14; STOP
    REC 14_sortie_et_transition; sleep 1; M "exit EAST 1.5; wait 1.5; click" 3; sleep 9; STOP
    M "screen 0.62 0.78 0.5" 1
    REC 15_ambiance_onirique; sleep 14; STOP
    for i in 1 2 3; do PT World.Move '["EAST"]' >/dev/null; sleep 6; done
    REC 17_vers_la_falaise; sleep 1; M "exit EAST 1.5; wait 0.8; click" 3; sleep 16; STOP
    # The drips are only in the boss room since be1c82ec: the gallery's last room, 17 rooms further east
    for i in $(seq 17); do PT World.Move '["EAST"]' >/dev/null; sleep 5; done
    M "screen 0.62 0.78 0.5" 1
    REC 16_eau_et_gouttes; sleep 16; STOP
}

game() {
    # A real run: the map is random, Studio.Neighbours tells which exit of the spawn leads to a combat room
    SCENE Assets/Scenes/Game/2-Game.unity 20
    BEGIN
    local exit=$(S Neighbours | tr ' ' '\n' | grep -m1 ':COMBAT' | cut -d: -f1)
    if [ -z "$exit" ]; then echo "no combat room next to the spawn: start the scene again"; return 1; fi
    M "screen 0.5 0.4 0.3" 0.5
    REC 18_entree_en_combat; sleep 1; M "exit $exit 1.5; wait 0.6; click" 3; sleep 9; M "hud Action 0 0.5 1.2; wait 0.4; click" 2.5; sleep 5; STOP
    M "screen 0.8 0.25 0.6" 1
    REC 19_victoire_et_portails; sleep 1.5; PT Combat.HitAll '[999]' >/dev/null; sleep 9; M "exit ANY 1.5" 3; sleep 1; STOP
}

for shot in "$@"; do $shot; done
END

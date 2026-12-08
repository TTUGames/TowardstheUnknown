# Review capture helpers: source from the repo root
ROOT=/Users/bastienokonski/Documents/TowardstheUnknown; cd $ROOT
OUT=$HOME/Downloads/TTU_Review/media; RAW=/private/tmp/claude-501/s/790122390898/scratchpad/review; mkdir -p $OUT $RAW
RUN=$ROOT/.claude/skills/unity-playtest/scripts/run.py; P=$ROOT/.claude/skills/unity-playtest/scripts/playtest.sh
RM=$ROOT/.claude/skills/room-inspect/scripts/room.sh; RC=/private/tmp/claude-501/s/790122390898/scratchpad/review/Rec2.cs; A=$ROOT/.claude/skills/attack-inspect/scripts
CAPTURES="$HOME/Library/Application Support/TTU Games/Towards the Unknown"
S() { python3 $RUN $ROOT/.claude/skills/unity-playtest/scripts/Playtest.cs "Studio.$1" "${@:2}"; }
M() { S Mouse_ "\"$1\"" >/dev/null; sleep "${2:-0}"; }
U() { python3 $RUN "$@"; }
SCENE() { $P stop >/dev/null 2>&1; sleep 1; $P start "$1" "${2:-15}" >/dev/null; U $RC Rec2.Focus >/dev/null; S Cursor true >/dev/null; }
REC() { CLIP=$1; U $RC Rec2.Focus >/dev/null; U $RC Rec2.Start "\"$RAW/$CLIP\"" "\"$CLIP.wav\"" >/dev/null; }
STOP() { U $RC Rec2.Stop >/dev/null; sleep 2.5; local w="$CAPTURES/$CLIP.wav"
  if [ -f "$w" ]; then ffmpeg -v error -y -i "$RAW/$CLIP.mp4" -i "$w" -map 0:v -map 1:a -vf scale=1280:-2 -c:v libx264 -crf 27 -preset veryfast -c:a aac -b:a 128k -shortest "$OUT/$CLIP.mp4"; rm -f "$w"
  else ffmpeg -v error -y -i "$RAW/$CLIP.mp4" -vf scale=1280:-2 -c:v libx264 -crf 27 -preset veryfast -an "$OUT/$CLIP.mp4"; fi
  echo "$CLIP.mp4 $(du -h "$OUT/$CLIP.mp4" | cut -f1)"; }
SHOT() { unity command capture game_view --source screen --output-path "$RAW/$1.png" >/dev/null; sleep 0.3; ffmpeg -v error -y -i "$RAW/$1.png" -q:v 3 "$OUT/$1.jpg"; echo "$1.jpg"; }
FRAME() { ffmpeg -v error -y -ss "$2" -i "$OUT/$1.mp4" -frames:v 1 -vf scale=960:-1 "$RAW/f_$1_$2.png"; echo "$RAW/f_$1_$2.png"; }
D="$HOME/Library/Application Support/TTU Games/Towards The Unknown"
BACKUP() { mkdir -p $RAW/bak; for f in settings runs discoveries; do [ -f "$D/$f-editor.json" ] && cp "$D/$f-editor.json" $RAW/bak/; done; ls $RAW/bak; }
RESTORE() { for f in $RAW/bak/*; do cp "$f" "$D/"; done; rm -f "$D/run.json" "$D/display-editor.json"; }
LOUD() { U $RAW/Loud.cs Loud.On >/dev/null; }
GAME() { SCENE Assets/Scenes/Game/2-Game.unity; sleep 3; $P Seeds.Start "[${1:-626262}]" >/dev/null; sleep 16; LOUD; }
STRIP() { local d=$(ffprobe -v error -show_entries format=duration -of csv=p=0 "$OUT/$1.mp4"); local n=${2:-8}; ffmpeg -v error -y -i "$OUT/$1.mp4" -vf "fps=$n/$d,scale=480:-1,tile=4x$(( (n+3)/4 ))" -frames:v 1 "$RAW/strip_$1.png"; echo "$RAW/strip_$1.png"; }

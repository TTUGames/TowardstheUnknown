#!/usr/bin/env bash
# Builds the Windows player from the open editor: the Addressables content first, then the player (Release, the scenes
# of the build settings) into a folder outside the project, with steam_appid.txt so that it runs with Steam without
# being launched by it. Usage: build.sh [output folder] [--dev]
# BUILD_TARGET=StandaloneOSX builds the macOS player instead (a Mac editor has no Windows module): a smoke test of the
# build's content there, into ../Builds/TowardstheUnknown-macOS by default
set -euo pipefail
cd "$(git rev-parse --show-toplevel)"
here=.claude/skills/unity-build/scripts
target="${BUILD_TARGET:-StandaloneWindows64}"
name="Towards the Unknown.exe"; platform=Windows
[[ "$target" == StandaloneOSX ]] && name="Towards the Unknown.app" && platform=macOS
out="${1:-../Builds/TowardstheUnknown-$platform}"
mkdir -p "$out"
out="$(cd "$out" && pwd -W 2>/dev/null || pwd)"
opts=()
# A development build starts from a clean build cache: a Release build caches Hot Reload's settings asset without its
# script, which only development builds ship, and the player then logs « different serialization layout » at launch
[[ "${2:-}" == "--dev" ]] && opts=(--options '["Development","CleanBuildCache"]')

echo "Addressables..."
r=$(unity --json command script run --file "$here/BuildAddressables.cs" --entry BuildAddressables.Run --timeout 1800 --result-only)
echo "$r"
grep -qE "FAILED|\"success\": false" <<<"$r" && exit 1

echo "Player -> $out"
# The CLI 1.0 names the parameter --output-path, the earlier ones --outputPath; an empty array is unbound for bash 3.2
unity command build run --target "$target" --output-path "$out/$name" ${opts[@]+"${opts[@]}"} --confirm true --result-only >/dev/null 2>&1 \
  || unity command build run --target "$target" --outputPath "$out/$name" ${opts[@]+"${opts[@]}"} --confirm true --result-only >/dev/null
# The report is too large for an argument: read from a file
report=$(mktemp)
while :; do
  unity --json command build status --result-only > "$report" 2>/dev/null || echo '{}' > "$report"
  [[ "$(python3 "$here/report.py" "$report" --status 2>/dev/null)" == completed ]] && break
  sleep 15
done
python3 "$here/report.py" "$report"
cp steam_appid.txt "$out/"
echo "$out/$name"

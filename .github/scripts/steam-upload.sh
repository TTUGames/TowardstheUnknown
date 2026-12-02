#!/usr/bin/env bash
# Uploads the CI's builds to Steam and sets them live, from the WSL distribution `ttu-steam` of the Corsair (docs/tech/ci.md).
# Usage: steam-upload.sh <content folder, Windows path> <branch> <description>
#   <content>/windows : the Windows player -> depot STEAM_DEPOT_WINDOWS
#   <content>/macos   : Towards the Unknown.app -> depot STEAM_DEPOT_MACOS
# Why WSL: NTFS keeps no executable bit, so the Windows steamcmd would upload the app's binaries without it and macOS would
# refuse to launch them. Seen through /mnt, every file is rwx, which the Linux steamcmd uploads as is. The app built on
# Windows is not signed either: rcodesign signs it ad hoc (enough for Steam, which sets no quarantine attribute).
# The Linux steamcmd uses the cached session of STEAM_USERNAME (/root/Steam/config/config.vdf).
set -euo pipefail
content=$(wslpath -u "$1")
branch=$2
desc=$3
app="$content/macos/Towards the Unknown.app"

[[ -x "$app/Contents/MacOS/Towards the Unknown" ]] || { echo "app missing or not executable: $app"; exit 1; }

# Editor-only native libraries that the vendored packages import for the players too: Wwise's project database (its
# assembly is Editor only) and Hot Reload's helper. Removed here rather than in their .meta, which a Wwise or Hot Reload
# update would overwrite; before the signature, so that the app's seal lists exactly what ships
echo "Removing the editor-only libraries"
find "$content" \( -name 'WwiseProjectDatabase.dll' -o -name 'libWwiseProjectDatabase.dylib' -o -name 'HotReloadNativeHelper.dylib' \) -print -delete

echo "Ad hoc signature of the app"
# rcodesign verify is unreliable (it says so) and rejects an ad hoc signature, which has no CMS: checked with codesign on a Mac
rcodesign sign "$app" >/dev/null

vdf="$content/app_build.vdf"
cat > "$vdf" <<VDF
"AppBuild"
{
  "AppID" "$STEAM_APP_ID"
  "Desc" "$desc"
  "SetLive" "$branch"
  "ContentRoot" "$content"
  "BuildOutput" "/tmp/steam-output"
  "Depots"
  {
    "$STEAM_DEPOT_WINDOWS"
    {
      "FileMapping" { "LocalPath" "windows/*" "DepotPath" "." "recursive" "1" }
      "FileExclusion" "*_BurstDebugInformation_DoNotShip*"
      "FileExclusion" "*_BackUpThisFolder_ButDontShipItWithYourGame*"
      "FileExclusion" "*.pdb"
    }
    "$STEAM_DEPOT_MACOS"
    {
      "FileMapping" { "LocalPath" "macos/*" "DepotPath" "." "recursive" "1" }
      "FileExclusion" "*_BurstDebugInformation_DoNotShip*"
      "FileExclusion" "*_BackUpThisFolder_ButDontShipItWithYourGame*"
      "FileExclusion" "*.dSYM"
    }
  }
}
VDF

# NoPromptForPassword: an expired session fails instead of waiting for a password until the timeout. steamcmd's exit code
# says nothing reliable: its output is read
log=$(mktemp)
/opt/steamcmd/steamcmd.sh +@NoPromptForPassword 1 +login "$STEAM_USERNAME" +run_app_build "$vdf" +quit 2>&1 | tee "$log"
grep -q "Successfully finished AppID" "$log" || { echo "Steam upload failed (expired steamcmd session? see docs/tech/ci.md)"; exit 1; }

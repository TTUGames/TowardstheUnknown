# CI: Steam builds of the Anniversary

Every push on `anniversary-edition` builds the Windows and macOS players and puts them live on the Steam branch `anniversary-edition` of the app 2232100: public, without a password, any owner of the game picks it in Properties > Betas. `default` is never touched (Valve wants a mobile confirmation to set a build live there). A push touching only `docs/`, `.claude/` or Markdown files builds nothing; the workflow can also be run by hand (Actions > Steam (anniversary-edition) > Run workflow), on any branch: with `deploy` off (`gh workflow run steam-anniversary.yml --ref <branch> -f deploy=false`) it builds both players without sending anything to Steam, to try a branch before merging it. The concurrency group is per ref: a new push cancels the build of the same branch only.

| Piece | Where | Role |
|---|---|---|
| `.github/workflows/steam-anniversary.yml` | repo | Checks out, builds both players, uploads, sets live |
| `Laconiq.Build.BuildCommand.Windows`, `.Mac` (package `com.laconiq.build`), with `BuildSteps` | `Assets/Scripts/Editor/BuildSteps.cs` | Batch-mode build of one platform: first the `BuildCommand.BeforeBuild` step of `BuildSteps`, the Addressables content of the platform (the ClassicSkin group, which the player build does not build); then the player (Release, the build settings' scenes) at `-buildOutput` (the `.exe` or `.app` itself), without `steam_appid.txt`. The version gets the workflow's run number (`GITHUB_RUN_NUMBER`, read by the package) and the commit's short sha (`git rev-parse`): `bundleVersion` `2.0.0+412.abc1234`, the run number as the macOS build number, both given back to the Player Settings after the build (read by `BuildInfo`, see [version](../features/run-and-platforms.md#version)); a commit with a tag takes the tag (`v2.0.1` gives `2.0.1`). The method exits Unity itself, 1 on failure (no `-quit`) |
| `.github/scripts/steam-upload.sh` | repo, run in WSL | Removes the editor-only native libraries the vendored packages ship to the players (Wwise's `WwiseProjectDatabase`, Hot Reload's `HotReloadNativeHelper.dylib`: in the script, not in their `.meta`, which an update would overwrite), signs the app ad hoc (`rcodesign`), writes the `app_build.vdf` of both depots and runs the Linux steamcmd |
| Runner `corsair-ttu` (label `ttu-corsair`) | Corsair, `S:\runners\ttu\runner` | The only machine the job runs on; its workspace `S:\runners\ttu\w` keeps `Library` between runs |
| Scheduled task `ttu-runner` | Corsair | Starts the runner at logon, not elevated (Unity 7 refuses to run as admin); log in `S:\runners\ttu\runner.log` |
| WSL distribution `ttu-steam` | Corsair | Ubuntu 24.04 with steamcmd (`/opt/steamcmd`) and `rcodesign` (`/usr/local/bin`), run as root; the build account's cached session is in `/root/Steam/config/config.vdf`: no Steam secret in the repo |
| Repo variable | GitHub | `STEAM_USERNAME`: the account logged in steamcmd |

The players' bundle identifier is `com.TTUGames.TowardsTheUnknown` (Player Settings, Standalone). Steamworks side: depot 2232101 « Towards the Unknown Content » is Windows only, depot 2232102 « Towards the Unknown macOS » macOS only, both in the packages 800138 to 800141; launch option 0 starts `Towards the Unknown.exe` on Windows (the `-buildOutput` the workflow gives `BuildCommand.Windows`; the option still read `Towards The Unknown.exe`, which Windows matches regardless of case but a script or Proton may not: to align in Steamworks > Installation > General, then publish), launch option 1 `Towards the Unknown.app` on macOS.

## How a run goes

1. `actions/checkout` with `clean: false` (its `git clean -ffdx` would delete `Library`, 10 GB and about an hour of import), then `git reset --hard` and `git clean -ffd`: this gives back the files the build rewrites (Wwise plugin metas, URP settings, `ProjectSettings.asset`, see the `unity-build` skill) and keeps the ignored ones.
2. Unity, the version of `ProjectSettings/ProjectVersion.txt`, runs twice in batch mode: `-buildTarget Win64 -executeMethod Laconiq.Build.BuildCommand.Windows`, then `-buildTarget OSXUniversal -executeMethod Laconiq.Build.BuildCommand.Mac`, into `steam-content\windows` and `steam-content\macos` of the job's temp folder. Each target takes the first editor of that version holding its module (`PlaybackEngines\windowsstandalonesupport`, `MacStandaloneSupport`): the Hub's, in `C:\Program Files\Unity\Hub\Editor`, else a copy in `S:\UnityEditors\<version>`. The job prints the `[Build]` and `[BuildSteps]` lines and the compiler errors; nothing is stored on GitHub (the builds go straight to Steam), except the whole Unity logs of a failed run, its `unity-build-logs` artifact (7 days).
3. `steam-upload.sh` runs in `ttu-steam`. A player built on Windows has two flaws for macOS: NTFS keeps no executable bit, so the Windows steamcmd would upload the app's binaries without it and macOS would not launch them; and the app is not signed. Seen through `/mnt`, every file is `rwx`, which the Linux steamcmd uploads as is, and `rcodesign` signs the app ad hoc, enough for Steam, which sets no quarantine attribute. The `app_build.vdf` (without the Burst debug and IL2CPP backup folders, `.pdb` and `.dSYM`) sets the build live on `anniversary-edition`; the job fails unless steamcmd prints `Successfully finished AppID`. The Steam build's description is `anniversary-edition <sha> (run <n>)`.

A push that follows another cancels the running build (`concurrency`).

A failed build, a build stopped by its `timeout-minutes` or cancelled by hand posts in the `#ci` Discord channel: the last job, `alerte`, calls `.github/workflows/alerte-ci.yml` on a GitHub-hosted runner (secret `DISCORD_WEBHOOK_CI`), so the alert goes out even when the Corsair runner died. A build cancelled by a newer push stays silent.

## Upkeep

- **Corsair off**: the job waits in the queue (24 h at most) for the runner. `corsair on` from the Mac powers it on (auto-logon starts the runner).
- **New Unity version**: the `unity-upgrade` skill installs it on the Corsair; add the macOS module (`unity install-modules -e <version> -m mac-coreclr --accept-eula`), which asks for the administrator's confirmation (UAC). Until then a run fails at once on « Unity <version> avec le module … absent du Corsair ».
- **Nobody to confirm the UAC** (the module can't go into Program Files): copy the editor out of it and install the module there without elevation. The installer's URL is in the editor's `modules.json`; `/D` is the version's folder, not its `Editor`:
  ```powershell
  robocopy "C:\Program Files\Unity\Hub\Editor\<version>" "S:\UnityEditors\<version>" /E /MT:16 /XD WebGLSupport
  $env:__COMPAT_LAYER = 'RunAsInvoker'   # the installer runs without asking for elevation
  Start-Process .\UnitySetup-Mac-CoreCLR-Support-for-Editor-<version>.exe -ArgumentList '/S','/D=S:\UnityEditors\<version>' -Wait
  ```
  The CI takes that copy for the target whose module the Hub's editor lacks; delete it once the module is in the Hub's.
- **Expired steamcmd session** (the run fails on the login, nothing uploaded): log in again by hand, Steam Guard included, from the Mac: `ssh -t corsair 'wsl -d ttu-steam -u root /opt/steamcmd/steamcmd.sh +login <account> +quit'`.
- **Runner gone** (`gh api repos/TTUGames/TowardstheUnknown/actions/runners` lists no `corsair-ttu`): `Start-ScheduledTask ttu-runner` on the Corsair, and read `runner.log`. To register it again, `config.cmd --unattended --replace --url https://github.com/TTUGames/TowardstheUnknown --token <registration token> --name corsair-ttu --labels ttu-corsair --work S:\runners\ttu\w` in `S:\runners\ttu\runner`.
- The repo is public and the runner self-hosted: workflows of pull requests from forks wait for a maintainer's approval (Actions setting « Require approval for all external contributors »). Approve only after reading what the pull request changes in `.github/`.

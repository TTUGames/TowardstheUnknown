# CI: Steam builds of the Anniversary

Every push on `anniversary-edition` builds the Windows player and puts it live on the Steam branch `anniversary-edition` of the app 2232100: public, without a password, any owner of the game picks it in Properties > Betas. `default` is never touched (Valve wants a mobile confirmation to set a build live there). A push touching only `docs/`, `.claude/` or Markdown files builds nothing; the workflow can also be run by hand (Actions > Steam (anniversary-edition) > Run workflow).

| Piece | Where | Role |
|---|---|---|
| `.github/workflows/steam-anniversary.yml` | repo | Checks out, builds, uploads, sets live |
| `CiBuild.Windows` | `Assets/Scripts/Editor/CiBuild.cs` | Batch-mode build: the Addressables content (the ClassicSkin group, which the player build does not build), then the Windows player (Release, the build settings' scenes) into `-ciOutput`, without `steam_appid.txt`; exits 1 on failure |
| Runner `corsair-ttu` (label `ttu-corsair`) | Corsair, `S:\runners\ttu\runner` | The only machine the job runs on; its workspace `S:\runners\ttu\w` keeps `Library` between runs |
| Scheduled task `ttu-runner` | Corsair | Starts the runner at logon, not elevated (Unity 7 refuses to run as admin); log in `S:\runners\ttu\runner.log` |
| steamcmd | Corsair, `S:\runners\steamcmd` | Uploads with the build account's cached session: no Steam secret in the repo |
| Repo variables | GitHub | `STEAM_USERNAME` (the account logged in steamcmd), `STEAM_DEPOT_ID` (optional, default 2232101) |

## How a run goes

1. `actions/checkout` with `clean: false` (its `git clean -ffdx` would delete `Library`, 10 GB and about an hour of import), then `git reset --hard` and `git clean -ffd`: this gives back the files the build rewrites (Wwise plugin metas, URP settings, `ProjectSettings.asset`, see the `unity-build` skill) and keeps the ignored ones.
2. Unity, the version of `ProjectSettings/ProjectVersion.txt` from `C:\Program Files\Unity\Hub\Editor`, runs `-batchmode -quit -buildTarget Win64 -executeMethod CiBuild.Windows`. The job prints the `[CiBuild]` lines and the compiler errors; the whole log is the run's `unity-build-log` artifact (7 days).
3. A generated `app_build.vdf` (one depot, the whole folder, without the Burst debug and IL2CPP backup folders nor `.pdb`) is run by steamcmd with `SetLive anniversary-edition`; the job fails unless steamcmd prints `Successfully finished AppID`. The Steam build's description is `anniversary-edition <sha> (run <n>)`.

A push that follows another cancels the running build (`concurrency`).

## Upkeep

- **Corsair off**: the job waits in the queue (24 h at most) for the runner. `corsair on` from the Mac powers it on (auto-logon starts the runner).
- **New Unity alpha**: the `unity-upgrade` skill installs it on the Corsair, which is all the CI needs; until then a run fails at once on « Unity <version> absent du Corsair ».
- **Expired steamcmd session** (the run fails on the login, nothing uploaded): open it again by hand, Steam Guard included, from the Mac: `ssh -t corsair 'S:\runners\steamcmd\steamcmd.exe +login <account> +quit'`.
- **Runner gone** (`gh api repos/TTUGames/TowardstheUnknown/actions/runners` lists no `corsair-ttu`): `Start-ScheduledTask ttu-runner` on the Corsair, and read `runner.log`. To register it again, `config.cmd --unattended --replace --url https://github.com/TTUGames/TowardstheUnknown --token <registration token> --name corsair-ttu --labels ttu-corsair --work S:\runners\ttu\w` in `S:\runners\ttu\runner`.
- The repo is public and the runner self-hosted: workflows of pull requests from forks wait for a maintainer's approval (Actions setting « Require approval for all external contributors »). Approve only after reading what the pull request changes in `.github/`.

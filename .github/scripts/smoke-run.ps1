# Lance la build Windows sans fenetre ni son de bureau (-batchmode -nographics) jusqu'au menu principal, et echoue si elle
# plante, n'y arrive pas ou journalise une erreur (exception, DLL ou son Wwise introuvable). Le rendu n'est pas verifie.
param([Parameter(Mandatory)][string]$Game, [Parameter(Mandatory)][string]$Log, [int]$TimeoutSeconds = 90)
$ErrorActionPreference = 'Stop'

# Une seule instance du jeu a la fois (Player Settings) : si quelqu'un joue sur le PC, on ne lance rien
if (Get-Process 'Towards the Unknown' -ErrorAction SilentlyContinue) {
  Write-Host "::warning::Le jeu tourne deja sur le Corsair : build envoyee sans avoir ete lancee"
  exit 0
}
$folder = Split-Path $Game
# Sans lui, le jeu demande a Steam de le relancer. Lu dans le dossier de travail ; retire apres, il ne doit pas etre envoye
$appId = Join-Path $folder 'steam_appid.txt'
$env:STEAM_APP_ID | Set-Content $appId -NoNewline
# Le jeu est arrete de force : son verrou ferait croire a un plantage au prochain lancement du joueur de ce PC
$lock = Join-Path $env:USERPROFILE 'AppData\LocalLow\TTU Games\Towards the Unknown\session.lock'
$hadLock = Test-Path $lock
if (Test-Path $Log) { Remove-Item $Log }

$errors = 'Exception|Crash!!!|Could not post event|Event ID not found|Bank Load Failed|WwiseUnity: \(ERROR\)|SteamAPI_Init failed'
$ready = $false
$p = Start-Process $Game -PassThru -WorkingDirectory $folder -ArgumentList '-batchmode', '-nographics', '-logFile', "`"$Log`""
try {
  $clock = [Diagnostics.Stopwatch]::StartNew()
  while (-not $p.HasExited -and -not $ready -and $clock.Elapsed.TotalSeconds -lt $TimeoutSeconds) {
    Start-Sleep 1
    $ready = (Test-Path $Log) -and (Select-String $Log -Pattern '[MainMenu] Ready' -SimpleMatch -Quiet)
  }
  # Le menu tourne un peu : ses sons, ses premieres images
  if ($ready) { Start-Sleep 5 }
  $alive = -not $p.HasExited
  # Port du profileur de Wwise : ouvert par sa DLL Profile, jamais par la Release (BuildSteps). Le pare-feu de Windows
  # demanderait au joueur d'autoriser le jeu, par-dessus le menu
  $profiler = @(Get-NetUDPEndpoint -OwningProcess $p.Id -LocalPort 24024 -ErrorAction SilentlyContinue).Count -gt 0
}
finally {
  if (-not $p.HasExited) { Stop-Process -Id $p.Id -Force; $p.WaitForExit() }
  Remove-Item $appId -ErrorAction SilentlyContinue
  if (-not $hadLock) { Remove-Item $lock -ErrorAction SilentlyContinue }
}
$found = @(if (Test-Path $Log) { Select-String $Log -Pattern $errors })
if ($profiler) { throw "La build embarque la DLL Profile de Wwise : elle ecoute sur le reseau (UDP 24024)" }
if (-not $alive -or -not $ready -or $found.Count -gt 0) {
  $found | Select-Object -First 20 | ForEach-Object { Write-Host $_.Line }
  if (Test-Path $Log) { Write-Host '--- fin du Player.log'; Get-Content $Log -Tail 40 }
  throw "La build Windows ne passe pas le lancement (vivante : $alive, menu atteint : $ready, erreurs : $($found.Count))"
}
Write-Host "Menu atteint en $([int]$clock.Elapsed.TotalSeconds) s, aucune erreur dans le Player.log"

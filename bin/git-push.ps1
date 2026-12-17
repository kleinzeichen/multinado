# Commit und Push ohne lokales .git im Projektordner (Vorgabe Multinado).
# Klont das Repo in einen Temp-Ordner, spiegelt den Projektordner hinein (.gitignore filtert),
# committet, pusht und loescht den Temp-Ordner wieder.
# Aufruf: powershell -File bin\git-push.ps1 -Nachricht "Build 0.10.0: ..." [-Tag live]
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Nachricht,
    [string]$Tag
)
$ErrorActionPreference = 'Stop'
$Projekt = Split-Path -Parent $PSScriptRoot
$Repo    = 'https://github.com/kleinzeichen/multinado.git'
$Tmp     = 'D:\Dev\tmp\multinado-push'

if (Test-Path $Tmp) { Remove-Item -Recurse -Force $Tmp }
git clone -q $Repo $Tmp
if ($LASTEXITCODE) { throw 'git clone fehlgeschlagen' }
git -C $Tmp config core.autocrlf false
try {
    # Grosse, nie versionierte Ordner gar nicht erst kopieren; .git im Ziel schuetzen.
    $xd = @('.git', '.vs', 'Auslieferung', 'Fehlerberichte', 'daten', 'publish', 'bin\Debug', 'obj')
    $xdPfade = @("$Tmp\.git") + ($xd | ForEach-Object { Join-Path $Projekt $_ })
    robocopy $Projekt $Tmp /MIR /NFL /NDL /NJH /NJS /NP /XD $xdPfade '.git' 'bin' 'obj' /XF 'ZUGAENGE_GEHEIM.md' | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "robocopy Fehler $LASTEXITCODE" }
    # robocopy /XD 'bin' schliesst auch den Projekt-Skriptordner aus: gezielt nachkopieren.
    robocopy (Join-Path $Projekt 'bin') (Join-Path $Tmp 'bin') /MIR /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "robocopy bin Fehler $LASTEXITCODE" }

    Push-Location $Tmp
    git add -A
    $sperr = 'ZUGAENGE_GEHEIM.md', '.env*', 'secrets.*', '*.key', '*.pem', 'zugang*', '*config.php'
    $treffer = git diff --cached --name-only | Where-Object { $n = Split-Path $_ -Leaf; $sperr | Where-Object { $n -like $_ } }
    if ($treffer) { throw "ABBRUCH Sperrliste: $($treffer -join ', ')" }
    git diff --cached --quiet
    if (-not $LASTEXITCODE) { Write-Host 'Nichts zu committen.'; Pop-Location; return }
    git -c user.name=kleinzeichen -c user.email=kleinzeichen@users.noreply.github.com commit -q -m $Nachricht
    if ($LASTEXITCODE) { throw 'git commit fehlgeschlagen' }
    $hash = git rev-parse --short HEAD
    for ($i = 1; $i -le 4; $i++) {
        git push -q origin main
        if (-not $LASTEXITCODE) { break }
        if ($i -eq 4) { throw 'git push fehlgeschlagen' }
        Start-Sleep -Seconds (2 * $i)
    }
    if ($Tag) {
        git tag -f $Tag $hash
        git push -q -f origin $Tag
    }
    Pop-Location
    Write-Host "Gepusht: $hash"
}
finally {
    Set-Location $Projekt
    if (Test-Path $Tmp) { Remove-Item -Recurse -Force $Tmp }
}

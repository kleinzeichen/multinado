# Paket bauen: Tests, Publish (self-contained, win-x64), Velopack -> Auslieferung\releases, danach shared\.
# Aufruf: powershell -File bin\paket.ps1   (Version kommt aus src\Directory.Build.props)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$env:DOTNET_CLI_HOME = 'D:\Dev\dotnet-home'; $env:NUGET_PACKAGES = 'D:\Dev\nuget\packages'; $env:DOTNET_NOLOGO = '1'
$dn = 'D:\Dev\dotnet\dotnet.exe'
$vpk = 'D:\Dev\tools\vpk\vpk.exe'
$app = Join-Path $root 'src\Multinado.App'

[xml]$props = Get-Content (Join-Path $root 'src\Directory.Build.props')
$ver = ($props.Project.PropertyGroup | Where-Object { $_.Version } | Select-Object -First 1).Version
if (-not $ver) { throw 'Version nicht gefunden' }

# 1. Versionsverlauf.md muss einen Abschnitt fuer diese Version haben; daraus versionsverlauf.json fuer shared\
$md = Get-Content (Join-Path $app 'Versionsverlauf.md') -Encoding UTF8
$versionen = New-Object System.Collections.Generic.List[object]
$akt = $null
foreach ($z in $md) {
    if ($z -match '^##\s+(\d+\.\d+\.\d+)') { $akt = [ordered]@{ version = $Matches[1]; aenderungen = New-Object System.Collections.Generic.List[string] }; $versionen.Add($akt) }
    elseif ($akt -and $z -match '^\s*-\s+(.+)$') { $akt.aenderungen.Add($Matches[1].Trim()) }
}
if (-not ($versionen | Where-Object { $_.version -eq $ver })) { throw "Versionsverlauf.md hat keinen Abschnitt '## $ver'" }
$json = [ordered]@{ _hinweis = 'Erzeugt von bin\paket.ps1 aus src\Multinado.App\Versionsverlauf.md. Nicht von Hand aendern.'; versionen = $versionen }
[IO.File]::WriteAllText((Join-Path $app 'Resources\versionsverlauf.json'), (($json | ConvertTo-Json -Depth 5) + "`n"), (New-Object Text.UTF8Encoding($false)))

# 2. Tests
& $dn test (Join-Path $root 'src\Multinado.Tests\Multinado.Tests.csproj') -c Release -o 'D:\Dev\build\mn-test' --nologo
if ($LASTEXITCODE -ne 0) { throw 'Tests fehlgeschlagen' }

# 3. Publish
$pub = 'D:\Dev\build\publish\Multinado'
if (Test-Path $pub) { Remove-Item $pub -Recurse -Force }
& $dn publish (Join-Path $app 'Multinado.App.csproj') -c Release -r win-x64 --self-contained true -o $pub -p:DebugType=none -p:DebugSymbols=false --nologo
if ($LASTEXITCODE -ne 0) { throw 'publish fehlgeschlagen' }

# 4. releases\ leeren (ausser .htaccess) und Velopack-Paket bauen
$out = Join-Path $root 'Auslieferung\releases'
New-Item -ItemType Directory -Force $out | Out-Null
Get-ChildItem $out | Where-Object Name -ne '.htaccess' | Remove-Item -Recurse -Force
$ht = Join-Path $out '.htaccess'
if (-not (Test-Path $ht)) {
    [IO.File]::WriteAllText($ht, "# Update-Dateien nie zwischenspeichern`n<IfModule mod_headers.c>`n  Header set Cache-Control `"no-cache, no-store, must-revalidate`"`n</IfModule>`n", (New-Object Text.UTF8Encoding($false)))
}
$env:DOTNET_ROOT = 'D:\Dev\dotnet'
try {
& $vpk pack --packId Multinado --packTitle 'Multinado' --packAuthors 'kleinzeichen' --packVersion $ver --packDir $pub --mainExe Multinado.exe `
    --outputDir $out --runtime win-x64 --icon (Join-Path $app 'Assets\Multinado.ico') --shortcuts 'Desktop,StartMenuRoot' --noPortable --delta None
if ($LASTEXITCODE -ne 0) { throw 'vpk pack fehlgeschlagen' }
} finally { Remove-Item Env:\DOTNET_ROOT -ErrorAction SilentlyContinue }
# Velopack legt assets.*.json und Portable ab; nur Setup, Full-Paket, RELEASES/releases.*.json bleiben
Get-ChildItem $out -File | Where-Object { $_.Name -like 'assets.*.json' -or $_.Name -like '*Portable*' } | Remove-Item -Force
Get-ChildItem $out -File | Select-Object Name, @{ n = 'MB'; e = { [math]::Round($_.Length / 1MB, 1) } } | Format-Table -AutoSize | Out-String | Write-Host

# 5. Uebergabe an das Webseiten-Projekt
powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'shared.ps1') -Projekt $root
if ($LASTEXITCODE -ne 0) { throw "shared.ps1 meldet Fehler (Exit $LASTEXITCODE)" }
Write-Host "Paket $ver fertig."

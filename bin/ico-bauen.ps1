# Baut das Programm-Icon (Multinado.ico) aus den Einzel-PNGs in Medien\ (16, 32, 48, 256 px).
# Die PNGs werden unveraendert als ICO-Eintraege eingebettet (Windows Vista+ Format).
# Aufruf: powershell -File bin\ico-bauen.ps1
$ErrorActionPreference = 'Stop'
$Projekt = Split-Path -Parent $PSScriptRoot
$Ziel = Join-Path $Projekt 'src\Multinado.App\Assets\Multinado.ico'
$groessen = 16, 32, 48, 256
$daten = foreach ($g in $groessen) {
    $p = Join-Path $Projekt "Medien\Multinado Basis Icon ${g}x${g}.png"
    if (-not (Test-Path -LiteralPath $p)) { throw "Fehlt: $p" }
    , [IO.File]::ReadAllBytes($p)
}
$ms = New-Object IO.MemoryStream
$w = New-Object IO.BinaryWriter($ms)
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$groessen.Count)
$offset = 6 + 16 * $groessen.Count
for ($i = 0; $i -lt $groessen.Count; $i++) {
    $g = $groessen[$i]; $b = $daten[$i]
    $w.Write([byte]($g % 256)); $w.Write([byte]($g % 256))   # 256 wird als 0 kodiert
    $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$b.Length); $w.Write([uint32]$offset)
    $offset += $b.Length
}
foreach ($b in $daten) { $w.Write($b) }
$w.Flush()
[IO.File]::WriteAllBytes($Ziel, $ms.ToArray())
"Icon geschrieben: $Ziel ($($ms.Length) Bytes)"

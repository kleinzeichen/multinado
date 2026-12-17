# Erzeugt shared\ (Uebergabe an das Webseiten-Projekt) und die Laufzeitkopien in Auslieferung\releases\.
# Aufruf: am Ende von bin\paket.ps1 oder von Hand: powershell -File bin\shared.ps1 [-Quelle <Ordner mit projekt.json>]
# Exit 1 bei Fehlern (Geheimnis-/Pfadfund, Hash-Abweichung). Warnungen brechen nicht ab.
[CmdletBinding()]
param([string]$Projekt = (Split-Path -Parent $PSScriptRoot), [string]$Quelle = '')

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2

if (-not $Quelle) {
    # Datenquelle (projekt.json) suchen: zuerst feste Stelle, sonst irgendwo unter src\ (ohne bin/obj)
    $Quelle = Join-Path $Projekt 'src/Multinado.App/Resources'
    if (-not (Test-Path (Join-Path $Quelle 'projekt.json'))) {
        $f = Get-ChildItem -Path (Join-Path $Projekt 'src') -Filter projekt.json -Recurse -File -ErrorAction SilentlyContinue |
             Where-Object { $_.FullName -notmatch '[\\/](bin|obj)[\\/]' } | Select-Object -First 1
        if ($f) { $Quelle = $f.DirectoryName }
    }
}
$Shared      = Join-Path $Projekt 'shared'
$Auslief     = Join-Path $Projekt 'Auslieferung'
$Releases    = Join-Path $Auslief 'releases'
$Utf8        = New-Object System.Text.UTF8Encoding($false)
$Warnungen   = New-Object System.Collections.Generic.List[string]
$Fehler      = New-Object System.Collections.Generic.List[string]
$Geaendert   = New-Object System.Collections.Generic.List[string]
$Jetzt       = (Get-Date).ToString('yyyy-MM-ddTHH:mm:sszzz')

function P([string]$rel) { Join-Path $Projekt $rel }
function Lies-Json([string]$pfad) { Get-Content -LiteralPath $pfad -Raw -Encoding UTF8 | ConvertFrom-Json }
function Rel([string]$basisPfad, [string]$pfad) { ($pfad.Substring($basisPfad.Length) -replace '\\', '/').TrimStart('/') }
function Sha256([string]$pfad) { (Get-FileHash -LiteralPath $pfad -Algorithm SHA256).Hash.ToLowerInvariant() }

# Schreibt nur bei Inhaltsaenderung und merkt sich geaenderte Dateien fuer die README.
function Schreibe([string]$pfad, [string]$text) {
    $text = $text -replace "`r`n", "`n"
    $dir = Split-Path -Parent $pfad
    if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir | Out-Null }
    $alt = $null
    if (Test-Path -LiteralPath $pfad) { $alt = [IO.File]::ReadAllText($pfad, $Utf8) }
    if ($alt -ne $text) {
        [IO.File]::WriteAllText($pfad, $text, $Utf8)
        $ohneZeit = '(?m)"erzeugt":\s*"[^"]*"|^Stand: .*$'
        if ($alt -and (($alt -replace $ohneZeit, '') -eq ($text -replace $ohneZeit, ''))) { return }
        if ($pfad.StartsWith($Shared)) { $Geaendert.Add((Rel $Shared $pfad)) }
    }
}
function Schreibe-Json([string]$pfad, $obj) { Schreibe $pfad (($obj | ConvertTo-Json -Depth 20) + "`n") }
function Kopiere([string]$von, [string]$nach) {
    $dir = Split-Path -Parent $nach
    if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir | Out-Null }
    if ((Test-Path -LiteralPath $nach) -and ((Sha256 $von) -eq (Sha256 $nach))) { return }
    Copy-Item -LiteralPath $von -Destination $nach -Force
    if ($nach.StartsWith($Shared)) { $Geaendert.Add((Rel $Shared $nach)) }
}

# ---------- Quelle lesen ----------
$cfg  = Lies-Json (Join-Path $Quelle 'projekt.json')
$hist = Lies-Json (Join-Path $Quelle 'versionsverlauf.json')
$a    = $cfg.adressen
$basis = $a.basisUrl.TrimEnd('/')
function Url([string]$name) { $basis + $a.pfade.$name }
foreach ($o in $cfg.offen) { $Warnungen.Add("Offen: $o") }

# ---------- Versionen ----------
$srcVersion = $cfg.version
$props = Join-Path $Projekt 'src/Directory.Build.props'
$csproj = $null
if ((Test-Path $props) -and ((Get-Content -LiteralPath $props -Raw) -match '<Version>([^<]+)</Version>')) { $srcVersion = $Matches[1].Trim() }
else { $csproj = Get-ChildItem -Path (Join-Path $Projekt 'src') -Filter *.csproj -Recurse -ErrorAction SilentlyContinue |
          Where-Object { (Get-Content -LiteralPath $_.FullName -Raw) -match '<Version>([^<]+)</Version>' } | Select-Object -First 1
if ($csproj) { $null = (Get-Content -LiteralPath $csproj.FullName -Raw) -match '<Version>([^<]+)</Version>'; $srcVersion = $Matches[1].Trim() } }

function Version-Aus([string]$name) { if ($name -match '(\d+\.\d+\.\d+(\.\d+)?)') { [version]$Matches[1] } else { [version]'0.0.0' } }

if (-not (Test-Path $Releases)) { New-Item -ItemType Directory -Path $Releases -Force | Out-Null }
# Velopack: Setup mit festem Namen, Version aus dem Full-Paket (<Name>-<Version>-full.nupkg).
# Alte Pakete entfernt bin\paket.ps1 vor jedem Paket; hier wird nichts geloescht.
$setups  = @(Get-ChildItem -LiteralPath $Releases -File -Filter $cfg.setup.name)
$updates = @(Get-ChildItem -LiteralPath $Releases -File -Filter $cfg.setup.paketMuster | Sort-Object { Version-Aus $_.Name } -Descending)
if ($updates.Count -gt 1) { $Warnungen.Add("Mehrere Full-Pakete in releases\ ($($updates.Count)); nur das neueste wird gemeldet.") }

$release = [ordered]@{
    produkt             = $cfg.produkt.name
    version             = $null
    quelltextVersion    = $srcVersion
    versionHinweis      = $null
    setup               = $null
    update              = $null
    updateUrl           = Url 'update'
    downloadSeite       = Url 'download'
    erzeugt             = $Jetzt
}
if ($setups.Count -eq 0) {
    $release.versionHinweis = 'Noch kein Release veroeffentlicht. Download-Bereich ausblenden oder "Demnaechst" anzeigen.'
    $Warnungen.Add('Kein Setup in Auslieferung\releases\ gefunden (release.json ohne Download).')
} else {
    $s = $setups[0]
    $relVersion = $null
    if ($updates.Count -gt 0) { $relVersion = (Version-Aus $updates[0].Name).ToString() }
    if (-not $relVersion -or $relVersion -eq '0.0.0') {
        try { $pv = $s.VersionInfo.ProductVersion; if ($pv -match '^(\d+\.\d+\.\d+)') { $relVersion = $Matches[1] } } catch {}
    }
    if (-not $relVersion) { $relVersion = '0.0.0'; $Fehler.Add('Version des Setups nicht ermittelbar.') }
    $release.version = $relVersion
    $release.setup = [ordered]@{
        name        = $s.Name
        bytes       = $s.Length
        mb          = [math]::Round($s.Length / 1MB, 1)
        sha256      = Sha256 $s.FullName
        zeitstempel = $s.LastWriteTime.ToString('yyyy-MM-ddTHH:mm:sszzz')
        downloadUrl = (Url 'releases') + $s.Name
    }
    if ($updates.Count -gt 0) {
        $u = $updates[0]
        $release.update = [ordered]@{ name = $u.Name; bytes = $u.Length; mb = [math]::Round($u.Length / 1MB, 1); sha256 = Sha256 $u.FullName; url = (Url 'releases') + $u.Name }
    } else { $Warnungen.Add('Kein Update-Paket in Auslieferung\releases\ gefunden.') }
    if ([version]$relVersion -ne [version]$srcVersion) {
        $release.versionHinweis = "Quelltextstand ($srcVersion) weicht von veroeffentlichter Version ($relVersion) ab. Nur Version $relVersion bewerben, die neuere Version nicht nennen."
        $Warnungen.Add($release.versionHinweis)
    }
}
Schreibe-Json (Join-Path $Shared 'release.json') $release

# ---------- Versionsverlauf ----------
$verlauf = [ordered]@{ produkt = $cfg.produkt.name; versionen = @($hist.versionen); erzeugt = $Jetzt }
Schreibe-Json (Join-Path $Shared 'versionsverlauf.json') $verlauf

# ---------- Bilder ----------
$Img = Join-Path $Shared 'images'
$bilderListe = New-Object System.Collections.Generic.List[object]
foreach ($b in $cfg.bilder) {
    $von = P $b.quelle
    if (-not (Test-Path -LiteralPath $von)) { $Warnungen.Add("Bildquelle fehlt: $($b.ziel)"); continue }
    $nach = Join-Path $Img $b.ziel
    if (($b.PSObject.Properties.Name -contains 'svgReparieren') -and $b.svgReparieren) {
        $svg = [IO.File]::ReadAllText($von, $Utf8) -replace 'xmlns="http://w3\.org"', 'xmlns="http://www.w3.org/2000/svg"'
        Schreibe $nach $svg
    } else { Kopiere $von $nach }
    $bilderListe.Add([ordered]@{ datei = "images/$($b.ziel)"; zweck = $b.zweck })
}

$Groessen = 16, 32, 48, 64, 128, 180, 192, 256, 512, 1024
$markeVon = P $cfg.markeQuelle
$zeichnenOk = $false
try { Add-Type -AssemblyName System.Drawing -ErrorAction Stop; $tb = New-Object System.Drawing.Bitmap(1, 1); $tb.Dispose(); $zeichnenOk = $true } catch {}
if (-not $zeichnenOk -or -not (Test-Path -LiteralPath $markeVon)) {
    $Warnungen.Add('Marke/Favicons nicht erzeugt (System.Drawing oder Markenquelle fehlt).')
} else {
    function Skaliere([string]$von, [int]$px) {
        $src = [System.Drawing.Image]::FromFile($von)
        try {
            $bmp = New-Object System.Drawing.Bitmap($px, $px, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
            $g = [System.Drawing.Graphics]::FromImage($bmp)
            $g.InterpolationMode = 'HighQualityBicubic'; $g.SmoothingMode = 'HighQuality'; $g.PixelOffsetMode = 'HighQuality'; $g.CompositingQuality = 'HighQuality'
            $g.DrawImage($src, 0, 0, $px, $px); $g.Dispose()
            $ms = New-Object IO.MemoryStream; $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
            return ,$ms.ToArray()
        } finally { $src.Dispose() }
    }
    function Schreibe-Bytes([string]$pfad, [byte[]]$bytes) {
        $dir = Split-Path -Parent $pfad; if (-not (Test-Path $dir)) { New-Item -ItemType Directory -Path $dir | Out-Null }
        if ((Test-Path -LiteralPath $pfad) -and ([Convert]::ToBase64String([IO.File]::ReadAllBytes($pfad)) -eq [Convert]::ToBase64String($bytes))) { return }
        [IO.File]::WriteAllBytes($pfad, $bytes); $Geaendert.Add((Rel $Shared $pfad))
    }
    $png = @{}
    foreach ($px in $Groessen) {
        $png[$px] = Skaliere $markeVon $px
        Schreibe-Bytes (Join-Path $Img "marke-$px.png") $png[$px]
    }
    $bilderListe.Add([ordered]@{ datei = 'images/marke-{16..1024}.png'; groessen = $Groessen; zweck = 'App-Icon als PNG in festen Groessen (16-1024 px)' })
    Schreibe-Bytes (Join-Path $Img 'apple-touch-icon.png') $png[180]
    Schreibe-Bytes (Join-Path $Img 'favicon-32.png') $png[32]
    Schreibe-Bytes (Join-Path $Img 'favicon-192.png') $png[192]
    Schreibe-Bytes (Join-Path $Img 'favicon-512.png') $png[512]
    # favicon.ico mit 16/32/48 (PNG-codiert)
    $ico = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter($ico)
    $ico_sizes = 16, 32, 48
    $w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$ico_sizes.Count)
    $off = 6 + 16 * $ico_sizes.Count
    foreach ($px in $ico_sizes) { $w.Write([byte]$px); $w.Write([byte]$px); $w.Write([byte]0); $w.Write([byte]0); $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([uint32]$png[$px].Length); $w.Write([uint32]$off); $off += $png[$px].Length }
    foreach ($px in $ico_sizes) { $w.Write($png[$px]) }
    $w.Flush(); Schreibe-Bytes (Join-Path $Img 'favicon.ico') $ico.ToArray()
    $bilderListe.Add([ordered]@{ datei = 'images/favicon.ico'; zweck = 'Favicon (16/32/48 px)' })
    $bilderListe.Add([ordered]@{ datei = 'images/favicon-32.png'; zweck = 'Favicon PNG 32 px' })
    $bilderListe.Add([ordered]@{ datei = 'images/favicon-192.png'; zweck = 'Web-App-Icon 192 px (manifest)' })
    $bilderListe.Add([ordered]@{ datei = 'images/favicon-512.png'; zweck = 'Web-App-Icon 512 px (manifest)' })
    $bilderListe.Add([ordered]@{ datei = 'images/apple-touch-icon.png'; zweck = 'apple-touch-icon 180 px' })
}
# Screenshots: images\screenshots\_texte.json ergaenzen (vorhandene Texte bleiben, neue Dateien bekommen leeren Text).
$ShotDir = Join-Path $Img 'screenshots'
if (-not (Test-Path $ShotDir)) { New-Item -ItemType Directory -Path $ShotDir -Force | Out-Null }
$texteDatei = Join-Path $ShotDir '_texte.json'
$texte = [ordered]@{}
if (Test-Path -LiteralPath $texteDatei) {
    $alt = Lies-Json $texteDatei
    if ($alt -and ($alt.PSObject.Properties.Name -contains 'screenshots')) { foreach ($e in $alt.screenshots) { $texte[$e.datei] = $e } }
}
$shots = @(Get-ChildItem -LiteralPath $ShotDir -File | Where-Object { '.png', '.jpg', '.jpeg', '.webp' -contains $_.Extension.ToLowerInvariant() } | Sort-Object Name)
$shotListe = @(foreach ($f in $shots) {
    if ($texte.Contains($f.Name)) { $texte[$f.Name] } else { $Warnungen.Add("Screenshot ohne Text: $($f.Name)"); [ordered]@{ datei = $f.Name; titel = ''; text = '' } }
})
Schreibe-Json $texteDatei ([ordered]@{ hinweis = 'Titel und Text je Screenshot. Eintraege bleiben beim Neuerzeugen erhalten.'; screenshots = $shotListe })
foreach ($e in $shotListe) { $bilderListe.Add([ordered]@{ datei = "images/screenshots/$($e.datei)"; zweck = 'Screenshot des Programms'; titel = $e.titel; text = $e.text }) }

# Sonstige von Hand abgelegte Bilder aufnehmen, nie loeschen.
$bekannt = @{}; foreach ($e in $bilderListe) { $bekannt[$e.datei] = 1 }
if (Test-Path $Img) {
    Get-ChildItem -LiteralPath $Img -Recurse -File | ForEach-Object {
        $rel = 'images/' + (Rel $Img $_.FullName)
        if ($bekannt.ContainsKey($rel) -or $rel -match '^images/(marke-\d+|favicon-\d+)\.png$' -or $rel -like 'images/screenshots/*') { return }
        $zweck = 'Von Hand abgelegt, Zweck noch offen'
        $bilderListe.Add([ordered]@{ datei = $rel; zweck = $zweck })
    }
}

# ---------- produkt.json ----------
$p = $cfg.produkt
$produkt = [ordered]@{
    name = $p.name; status = $p.status; kurzbeschreibung = $p.kurzbeschreibung
    zielgruppe = @($p.zielgruppe); funktionen = @($p.funktionen)
    systemvoraussetzungen = $p.systemvoraussetzungen; lizenzmodell = $p.lizenzmodell
    datenschutzKurz = @($p.datenschutzKurz); hersteller = $p.hersteller
    bilder = $bilderListe; erzeugt = $Jetzt
}
Schreibe-Json (Join-Path $Shared 'produkt.json') $produkt

# ---------- webseite.json ----------
$adr = [ordered]@{
    basisUrl = $basis; download = Url 'download'; kontakt = Url 'kontakt'; kontaktEmail = $a.kontaktEmail
    impressum = Url 'impressum'; datenschutz = Url 'datenschutz'; herstellerWebseite = $a.herstellerWebseite
    laufzeitRelease = (Url 'releases') + 'release.json'; laufzeitVersionsverlauf = (Url 'releases') + 'versionsverlauf.json'
}
function Nav($liste) { @($liste | ForEach-Object { $e = [ordered]@{ titel = $_.titel }; if ($_.PSObject.Properties.Name -contains 'pfad') { $e.url = Url $_.pfad } else { $e.anker = $_.anker }; $e }) }
$webseite = [ordered]@{
    adressen = $adr; navigation = Nav $cfg.webseite.navigation; fussleiste = Nav $cfg.webseite.fussleiste
    seitenwuensche = @($cfg.webseite.seitenwuensche)
    farben = $cfg.design.farben; schriften = $cfg.design.schriften; stil = $cfg.design.stil
    css = 'css/multinado.css'; erzeugt = $Jetzt
}
Schreibe-Json (Join-Path $Shared 'webseite.json') $webseite

# ---------- css ----------
function KebabCase([string]$s) { ($s -creplace '([a-z0-9])([A-Z])', '$1-$2').ToLowerInvariant() }
$kommentar = @{ farben = 'Farben (aus dem Programm-Icon: Nachtblau, Himmelblau, Limettengruen)'; radius = 'Eckenradien (abgerundete Elemente wie im Programm)'; abstand = 'Abstaende'; leuchten = 'Neon-Leuchtschatten fuer Hervorhebungen' }
$css = New-Object Text.StringBuilder
[void]$css.AppendLine('/* Multinado Design-Tokens und Komponenten, identisch zum Programm. Automatisch erzeugt, nicht von Hand aendern. */')
[void]$css.AppendLine('')
[void]$css.AppendLine(':root {')
foreach ($grp in 'farben', 'radius', 'abstand', 'leuchten') {
    $prefix = @{ farben = 'farbe'; radius = 'radius'; abstand = 'abstand'; leuchten = 'leuchten' }[$grp]
    [void]$css.AppendLine("  /* $($kommentar[$grp]) */")
    foreach ($pr in $cfg.design.$grp.PSObject.Properties) { [void]$css.AppendLine("  --mn-$prefix-$(KebabCase $pr.Name): $($pr.Value);") }
}
[void]$css.AppendLine('  /* Schriften (Systemschrift wie im Programm) */')
foreach ($pr in $cfg.design.schriften.PSObject.Properties) { [void]$css.AppendLine("  --mn-schrift-$(KebabCase $pr.Name): $($pr.Value.familie);") }
[void]$css.AppendLine('}')
[void]$css.Append(@'

/* Grundflaeche: dunkler Hintergrund, heller Text */
.mn-body { background: var(--mn-farbe-hintergrund); color: var(--mn-farbe-text); font-family: var(--mn-schrift-text); }

/* Seitenleiste wie im Programm */
.mn-seitenleiste { background: var(--mn-farbe-hintergrund-flaeche); border-right: 1px solid var(--mn-farbe-rand); padding: var(--mn-abstand-m); }
.mn-seitenleiste a { display: block; padding: var(--mn-abstand-s) var(--mn-abstand-m); border-radius: var(--mn-radius-mittel); color: var(--mn-farbe-text); text-decoration: none; }
.mn-seitenleiste a.aktiv, .mn-seitenleiste a:hover { background: var(--mn-farbe-hintergrund-erhoeht); color: var(--mn-farbe-primaer); }

/* Karte / Kachel */
.mn-karte { background: var(--mn-farbe-hintergrund-flaeche); border: 1px solid var(--mn-farbe-rand); border-radius: var(--mn-radius-gross); padding: var(--mn-abstand-l); }

/* Buttons: primaer (Himmelblau), Akzent (Limette), sekundaer (Rahmen) */
.mn-button { display: inline-flex; align-items: center; gap: var(--mn-abstand-s); padding: var(--mn-abstand-s) var(--mn-abstand-l); border-radius: var(--mn-radius-mittel); border: 1px solid transparent; font-weight: 600; cursor: pointer; text-decoration: none; }
.mn-button-primaer { background: var(--mn-farbe-primaer); color: var(--mn-farbe-hintergrund); }
.mn-button-primaer:hover { box-shadow: var(--mn-leuchten-primaer); }
.mn-button-akzent { background: var(--mn-farbe-akzent); color: var(--mn-farbe-hintergrund); }
.mn-button-akzent:hover { box-shadow: var(--mn-leuchten-akzent); }
.mn-button-sekundaer { background: transparent; color: var(--mn-farbe-text); border-color: var(--mn-farbe-rand); }

/* Hinweisbox (z. B. Beta, Version) */
.mn-hinweis { border-left: 4px solid var(--mn-farbe-akzent); background: var(--mn-farbe-hintergrund-erhoeht); padding: var(--mn-abstand-m); border-radius: var(--mn-radius-klein); }
'@)
Schreibe (Join-Path $Shared 'css/multinado.css') $css.ToString()

# ---------- Rechtstexte (identisch zum Programm) ----------
Kopiere (Join-Path $Quelle 'Rechtliches/impressum.md')   (Join-Path $Shared 'impressum.md')
Kopiere (Join-Path $Quelle 'Rechtliches/datenschutz.md') (Join-Path $Shared 'datenschutz.md')

# ---------- Laufzeitkopien in den Upload-Ordner ----------
Copy-Item -LiteralPath (Join-Path $Shared 'release.json')         -Destination (Join-Path $Releases 'release.json') -Force
Copy-Item -LiteralPath (Join-Path $Shared 'versionsverlauf.json') -Destination (Join-Path $Releases 'versionsverlauf.json') -Force
foreach ($d in 'api') { $x = Join-Path $Auslief $d; if (-not (Test-Path $x)) { New-Item -ItemType Directory -Path $x | Out-Null } }

# ---------- server-dateien.json ----------
function Passt([string]$rel, [string]$muster) {
    if ($muster.EndsWith('/')) { return $rel.StartsWith($muster) -or ($rel + '/') -eq $muster }
    return ($rel -like $muster) -or ((Split-Path -Leaf $rel) -like $muster)
}
$struktur = New-Object System.Collections.Generic.List[object]
Get-ChildItem -LiteralPath $Auslief -Recurse -Force | Sort-Object FullName | ForEach-Object {
    $rel = Rel $Auslief $_.FullName
    if ($_.PSIsContainer) { $rel += '/' }
    $besitzer = 'webseite'
    foreach ($g in $cfg.server.geschuetzt) { if (Passt $rel $g.pfad) { $besitzer = 'programm' } }
    if ($rel -like '*/.htaccess') { $besitzer = 'programm' }
    $e = [ordered]@{ pfad = $rel; typ = $(if ($_.PSIsContainer) { 'ordner' } else { 'datei' }); besitzer = $besitzer }
    $struktur.Add($e)
}
$server = [ordered]@{
    hinweis = 'Upload-Ordner = Hauptverzeichnis der Webseite. Eintraege mit besitzer "programm" niemals aendern, ueberschreiben oder loeschen.'
    nichtAnfassen = @($cfg.server.geschuetzt) + @([ordered]@{ pfad = '*/.htaccess'; grund = '.htaccess in Unterordnern gehoert dem Programmprojekt' })
    gehoertWebseite = @($cfg.server.gehoertWebseite)
    nurAufDemServer = @($cfg.server.nurAufDemServer)
    uploadStruktur = $struktur
    erzeugt = $Jetzt
}
Schreibe-Json (Join-Path $Shared 'server-dateien.json') $server

# ---------- README ----------
$aend = if ($Geaendert.Count) { ($Geaendert | Sort-Object -Unique | ForEach-Object { "- $_" }) -join "`n" } else { '- keine inhaltlichen Aenderungen' }
$offen = if ($cfg.offen.Count) { ($cfg.offen | ForEach-Object { "- $_" }) -join "`n" } else { '- nichts' }
$readme = @"
# Multinado – Übergabe an die Webseite

Stand: $Jetzt · Veröffentlichte Version: $(if ($release.version) { $release.version } else { 'noch keine' })

Dieser Ordner wird automatisch erzeugt. Die Webseite liest nur von hier und ändert hier nichts.

## Änderungen in diesem Stand
$aend

## Noch offen (Platzhalter, noch nicht verwenden)
$offen

## Dateien
| Datei | Inhalt |
|---|---|
| release.json | Version, Setup (Name, Größe, SHA-256, Datum, Download-URL), Update-Paket, Update-URL. Bei versionHinweis: nur die veröffentlichte Version bewerben. |
| versionsverlauf.json | Änderungen je Version in Nutzersprache. |
| produkt.json | Name, Texte, Zielgruppe, Funktionen, Systemvoraussetzungen, Lizenzmodell, Datenschutz-Kurzfassung, Hersteller, Bilder mit Zweck. |
| webseite.json | Alle Adressen, Navigation, Seitenwünsche, Farben, Schriften. Adressen nur von hier übernehmen. |
| server-dateien.json | Struktur des Upload-Ordners und was die Webseite nicht anfassen darf. |
| impressum.md, datenschutz.md | Rechtstexte, wortgleich zum Programm. |
| css/multinado.css | Design-Variablen des Programms (--mn-*). |
| images/ | Logo, Bildmarke (SVG, 16–1024 px), Favicons, apple-touch-icon, Motive. Zweck je Bild in produkt.json. |
| images/screenshots/ | Screenshots des Programms; Titel und Text je Bild in _texte.json. |

## Laufzeitdaten
Version, Größe, Hash und Änderungsliste nie fest einbauen. Zur Laufzeit per fetch() laden:
- $($adr.laufzeitRelease)
- $($adr.laufzeitVersionsverlauf)

Diese beiden Dateien liegen im Upload-Ordner unter releases/ und werden bei jedem Paket aktualisiert.

## Upload-Ablauf
Der Upload-Ordner ist 1:1 das Hauptverzeichnis der Webseite und wird per FTP hochgeladen, ohne „Fehlendes löschen“.
1. Webseiten-Dateien (Seiten, CSS, Bilder) – die Webseite darf ohne neue Version erscheinen, weil sie Versionsdaten zur Laufzeit lädt.
2. Programmdateien in api/.
3. releases/: zuerst Setup und Full-Paket (.nupkg) samt Update-Index.
4. Zuletzt releases/release.json und releases/versionsverlauf.json – erst dann zeigt die Webseite die neue Version an, und der Download existiert bereits.

## Niemals anfassen
- releases/ und api/ samt Inhalt sowie jede .htaccess in Unterordnern.
- Konfigurationsdateien (*config.php) im Upload-Ordner.
- Alles mit besitzer "programm" in server-dateien.json.
- Die .htaccess im Hauptverzeichnis schreibt allein die Webseite.
- In den Upload-Ordner keine README- oder Hilfsdateien legen.
"@
# README nur neu schreiben, wenn sich etwas geaendert hat (sonst bleibt die letzte Aenderungsliste stehen).
if ($Geaendert.Count -or -not (Test-Path (Join-Path $Shared 'README.md'))) { Schreibe (Join-Path $Shared 'README.md') ($readme + "`n") }

# ---------- Pruefung ----------
$verboten = @(
    @{ m = '(?i)[a-z]:\\'; t = 'lokaler Pfad' }, @{ m = '\\\\[A-Za-z]'; t = 'Netzwerkpfad' },
    @{ m = '(?i)\.ps1\b'; t = 'Skriptname' }, @{ m = '(?i)\bhandbuch\b'; t = 'Handbuch' },
    @{ m = '(?i)passw(or)?t|password'; t = 'Passwort' }, @{ m = '(?i)\btoken\b|api[_-]?key|secret|bearer '; t = 'Zugangsdaten' },
    @{ m = '(?i)\bsk-[a-z0-9]{10,}|AIza[0-9A-Za-z_-]{20,}'; t = 'API-Schluessel' },
    @{ m = '(?i)auslieferung[\\/]|\bbin[\\/]'; t = 'interner Ordnername' }
)
foreach ($d in $a.alteDomains) { if ($d) { $verboten += @{ m = [regex]::Escape($d); t = "alte Domain $d" } } }
$textDateien = @(Get-ChildItem -LiteralPath $Shared -Recurse -File | Where-Object { '.json', '.md', '.css', '.svg', '.txt', '.html' -contains $_.Extension.ToLowerInvariant() }) +
               @(Get-ChildItem -LiteralPath $Releases -File -Filter *.json)
$erlaubteHosts = @(([uri]$basis).Host, ([uri]$a.herstellerWebseite).Host, 'www.w3.org')
foreach ($f in $textDateien) {
    $t = [IO.File]::ReadAllText($f.FullName, $Utf8)
    foreach ($v in $verboten) { if ($t -match $v.m) { $Fehler.Add("$($v.t) in $($f.Name): '$($Matches[0])'") } }
    foreach ($m in [regex]::Matches($t, 'https?://([^/\s"''<>)]+)')) {
        if ($erlaubteHosts -notcontains $m.Groups[1].Value) { $Warnungen.Add("Fremde Adresse in $($f.Name): $($m.Value)") }
    }
    if ($t -match 'OFFEN') { $Warnungen.Add("Platzhalter OFFEN in $($f.Name)") }
}
foreach ($teil in 'setup', 'update') {
    $e = $release[$teil]
    if ($e) {
        $datei = Join-Path $Releases $e.name
        if ((Sha256 $datei) -ne $e.sha256) { $Fehler.Add("Hash stimmt nicht: $($e.name)") }
        if ((Get-Item -LiteralPath $datei).Length -ne $e.bytes) { $Fehler.Add("Groesse stimmt nicht: $($e.name)") }
    }
}
$rootHt = Join-Path $Auslief '.htaccess'
foreach ($x in 'README.md', 'README.txt', 'readme.md') { if (Test-Path (Join-Path $Auslief $x)) { $Fehler.Add("Hilfsdatei im Upload-Ordner: $x") } }

Write-Host "shared\ erzeugt ($($Geaendert.Count) Dateien geaendert)."
$Warnungen | Sort-Object -Unique | ForEach-Object { Write-Host "WARNUNG: $_" -ForegroundColor Yellow }
$Fehler    | Sort-Object -Unique | ForEach-Object { Write-Host "FEHLER:  $_" -ForegroundColor Red }
if ($Fehler.Count) { exit 1 }
exit 0

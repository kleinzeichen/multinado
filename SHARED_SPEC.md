# SHARED_SPEC – Übergabeordner shared\ für die Webseite (Stand 16.12.2026)

Die Webseite ("Multinado Webseite") ist ein eigenes Projekt. Dieses Projekt liefert ihr alles in `shared\` im Projektordner. Die Webseite liest nur aus `shared\` und fasst nichts anderes an.
Umgesetzt 17.12.2026: `bin\shared.ps1`, einzige Datenquelle `src\Multinado.App\Resources\projekt.json` (+ `versionsverlauf.json`, `Rechtliches\*.md`), Aufruf am Ende von `bin\paket.ps1`; Velopack-Setup `Multinado-win-Setup.exe`, Version aus `src\Directory.Build.props`. Ohne Setup schreibt release.json „noch kein Release“.

## Regeln für shared\
- Erzeugt von `bin\shared.ps1`, am Ende jedes Pakets/Builds automatisch aufgerufen. Nie von Hand pflegen.
- Wird nie hochgeladen und nie gelöscht (von Hand abgelegte Dateien/Screenshots bleiben).
- Enthält nichts zu Skripten, Handbuch, Zugängen, Tokens, Passwörtern, internen Pfaden.
- Alle Adressen aus einer einzigen Quelle im Code (nicht mehrfach hartcodieren).

## Inhalt (maschinenlesbar: JSON/Markdown)
1. `release.json`: aktuelle Version; Version des Quelltextstands (weichen beide ab: Hinweis, die neuere nicht bewerben); Setup-Datei (Name, Bytes, MB, SHA-256, Zeitstempel, Download-URL); Update-Paket (Name, Größe, SHA-256); Update-URL; Erzeugungszeitpunkt.
2. `versionsverlauf.json`: Änderungsliste je Version, in Nutzersprache, ohne interne Details.
3. `produkt.json`: Name, Kurzbeschreibung, Zielgruppe, Funktionen, Systemvoraussetzungen, Lizenz-/Testzeit-Modell, Datenschutz-Kurzfassung, Hersteller, Bilderliste mit Zweck.
4. `webseite.json`: Adressen (Basis-URL, Download, Kontakt, Impressum, Datenschutz), Navigation/Seitenwünsche, Farben, Schriften.
5. `server-dateien.json`: alle Dateien/Ordner im Upload-Ordner, die die Webseite NICHT anfassen darf (Programm-PHPs, Konfigdateien, `releases\`, `api\`); Feld `uploadStruktur` (komplette Verzeichnisstruktur inkl. Unterordner); welche Dateien nur auf dem Server liegen.
6. `impressum.md` und Datenschutztext: identisch zum Programm.
7. `css\` (Farben/Design-Variablen des Programms), `images\` (Logo hell/dunkel, SVG, Marke 16–1024 px, Favicons, apple-touch-icon, Screenshots); Zweck je Bild in `produkt.json`.
8. `README.md`: erklärt der Webseite jede Datei, den Upload-Ablauf (Reihenfolge, was zuletzt hochgeladen wird) und was sie nie anfassen darf.

## Laufzeitdaten
Version, Größe, Hash, Änderungsliste nie fest in die Webseite einbauen. Bei jedem Paket legt dieses Projekt aktuelle Kopien von `release.json` und `versionsverlauf.json` in den Upload-Ordner (`releases\`); die Webseite lädt sie per `fetch()`.

## Upload-Ordner (Auslieferung\)
- 1:1 Hauptverzeichnis der Webseite, Olli lädt per FTP hoch (nie "Fehlendes löschen").
- Im Hauptverzeichnis nie eine `.htaccess` schreiben (nur das Webseiten-Projekt). Unterordner dürfen eine eigene haben.
- Keine README/Hilfsdateien hineinlegen.
- In `releases\` nur das aktuelle Full-Paket (alte Versionen vor jedem Paket löschen, außer `.htaccess`), solange kein Kunde alte Versionen braucht.
- Konfigdateien mit Token/Zugang liegen im Upload-Ordner, werden mitgeladen, kommen nie in Git.

## Ablauf nach Änderungen
1. `shared.ps1` ausführen; prüfen: keine alte Domain, keine Geheimnisse, Hashes stimmen mit den Dateien überein.
2. Der Webseite per `shared\README.md` mitteilen, was sich geändert hat.
3. Erst nach Ollis Meldung "hochgeladen": Live-URLs prüfen, dann Git-Tag "live".

## Stand (17.12.2026)
| Punkt | Stand |
|---|---|
| bin\shared.ps1, shared\, Auslieferung\releases\ + api\ | umgesetzt |
| Adressen/Produkt/Design/Server-Regeln | eine Quelle: src\Multinado\Resources\projekt.json |
| Impressum, Datenschutz (Entwurf) | src\Multinado\Resources\Rechtliches\ |
| Logo/Marke 16–1024, Favicons, apple-touch-icon, CSS | erzeugt aus Medien\ |
| Domain, Lizenz-/Testzeit-Modell | offen (Platzhalter OFFEN, Skript warnt) |
| Programm/Setup/Update-Paket, Screenshots | fehlt |

# Multinado – Übergabe an die Webseite

Stand: 2026-12-17T14:06:26+01:00 · Veröffentlichte Version: noch keine

Dieser Ordner wird automatisch erzeugt. Die Webseite liest nur von hier und ändert hier nichts.

## Änderungen in diesem Stand
- css/multinado.css
- datenschutz.md
- images/screenshots/_texte.json
- produkt.json
- server-dateien.json
- webseite.json

## Noch offen (Platzhalter, noch nicht verwenden)
- adressen.basisUrl: Domain noch nicht festgelegt (Hosting netcup)
- produkt.lizenzmodell.preis: Preismodell offen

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
- https://OFFEN-domain.invalid/releases/release.json
- https://OFFEN-domain.invalid/releases/versionsverlauf.json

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

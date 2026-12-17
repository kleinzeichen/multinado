# Paket-Ablauf (bei „Build“)

1. Umsetzen inkl. Tests, Hilfe (HilfeTexte.cs), Doku.
2. Gezielte Tests: `D:\Dev\dotnet\dotnet.exe test src\Multinado.Tests` und `Multinado.exe --selbsttest`.
3. QS: Prüfroutine, bei Löschlogik, Zugangsdaten oder KI-Datenübertragung Opus-Review.
4. Version in `src\Directory.Build.props` erhöhen (dritte Stelle +1), Abschnitt `## x.y.z` in `src\Multinado.App\Versionsverlauf.md`, Build-Bericht in `Handbuch\INDEX.md`, `uebergabe\START_NEUER_CHAT.md` „Aktueller Stand“ ersetzen.
5. `powershell -File bin\paket.ps1`
6. `powershell -File bin\git-push.ps1 -Nachricht "Build <Version>: <kurz>"`, Hash nennen.
7. Antwort in höchstens 5 Zeilen.

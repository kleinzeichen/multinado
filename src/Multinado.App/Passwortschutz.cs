using System.Security.Cryptography;
using System.Text;

namespace Multinado.App;

/// <summary>
/// Verschlüsselt Passwörter mit Windows-DPAPI für den angemeldeten Windows-Benutzer.
/// Nur dieser Benutzer auf diesem PC kann sie wieder entschlüsseln; eine kopierte Datenbank nützt Dritten nichts.
/// </summary>
public static class Passwortschutz
{
    static readonly byte[] Zusatz = Encoding.UTF8.GetBytes("Multinado.Postfach.v1");

    public static byte[] Schuetzen(string passwort) =>
        ProtectedData.Protect(Encoding.UTF8.GetBytes(passwort), Zusatz, DataProtectionScope.CurrentUser);

    public static string? Lesen(byte[]? geschuetzt)
    {
        if (geschuetzt is null || geschuetzt.Length == 0) return null;
        try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(geschuetzt, Zusatz, DataProtectionScope.CurrentUser)); }
        catch (CryptographicException) { return null; }
    }
}

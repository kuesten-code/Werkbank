using System.Globalization;
using System.Security.Claims;
using Kuestencode.Werkbank.Host.Models;

namespace Kuestencode.Werkbank.Host.Services.Localization;

public interface IUiLanguageService
{
    /// <summary>Persönliche Sprache des Benutzers, sonst die der Installation; null vor dem Setup.</summary>
    Task<CultureInfo?> ResolveAsync(ClaimsPrincipal user);

    /// <summary>Wie <see cref="ResolveAsync(ClaimsPrincipal)"/> für ein gerade angemeldetes Teammitglied.</summary>
    Task<CultureInfo?> ResolveAsync(TeamMember member);

    /// <summary>Speichert die Wahl am Benutzer bzw. – ohne Anmeldung – als Sprache der Installation.</summary>
    Task RememberAsync(ClaimsPrincipal user, CultureInfo culture);
}

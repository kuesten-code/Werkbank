using System.Globalization;
using System.Security.Claims;
using Kuestencode.Shared.UI.Localization;
using Kuestencode.Werkbank.Host.Data;
using Kuestencode.Werkbank.Host.Middleware;
using Kuestencode.Werkbank.Host.Models;
using Microsoft.EntityFrameworkCore;

namespace Kuestencode.Werkbank.Host.Services.Localization;

/// <summary>
/// Gespeicherte Oberflächensprache: persönlich am Teammitglied, sonst die der Installation. Das Culture-Cookie
/// ist nur der Zwischenspeicher dafür und wird bei Bedarf daraus wiederhergestellt.
/// </summary>
public class UiLanguageService : IUiLanguageService
{
    private readonly HostDbContext _context;

    public UiLanguageService(HostDbContext context)
    {
        _context = context;
    }

    public async Task<CultureInfo?> ResolveAsync(ClaimsPrincipal user)
    {
        if (MemberId(user) is { } memberId)
        {
            var personal = await _context.TeamMembers.AsNoTracking()
                .Where(m => m.Id == memberId)
                .Select(m => m.UiLanguage)
                .FirstOrDefaultAsync();
            if (WerkbankCultures.Find(personal) is { } culture)
                return culture;
        }

        return await InstallationLanguageAsync();
    }

    public async Task<CultureInfo?> ResolveAsync(TeamMember member) =>
        WerkbankCultures.Find(member.UiLanguage) ?? await InstallationLanguageAsync();

    private async Task<CultureInfo?> InstallationLanguageAsync() =>
        WerkbankCultures.Find(await _context.WerkbankSettings.AsNoTracking().Select(s => s.UiLanguage).FirstOrDefaultAsync());

    public async Task RememberAsync(ClaimsPrincipal user, CultureInfo culture)
    {
        if (MemberId(user) is { } memberId)
        {
            var member = await _context.TeamMembers.FindAsync(memberId);
            if (member != null)
            {
                member.UiLanguage = culture.Name;
                await _context.SaveChangesAsync();
            }
            return;
        }

        // Ohne Anmeldung gibt es nur den einen impliziten Admin – seine Wahl ist die der Installation
        if (user.Identity?.AuthenticationType == AuthMiddleware.AuthDisabledType)
        {
            var settings = await _context.WerkbankSettings.FirstOrDefaultAsync();
            if (settings != null)
            {
                settings.UiLanguage = culture.Name;
                await _context.SaveChangesAsync();
            }
        }
    }

    private static Guid? MemberId(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true
        && user.Identity.AuthenticationType != AuthMiddleware.AuthDisabledType
        && Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id
            : null;
}

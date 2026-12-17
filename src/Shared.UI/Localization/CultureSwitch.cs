using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;

namespace Kuestencode.Shared.UI.Localization;

/// <summary>
/// Speichert die gewählte Sprache im Culture-Cookie. Host und Module liegen hinter demselben Proxy,
/// daher gilt das Cookie für alle Module.
/// </summary>
public static class CultureSwitch
{
    public const string Path = "/culture/set";

    public static string BuildUrl(string culture, string redirectUri) =>
        $"{Path}?culture={Uri.EscapeDataString(culture)}&redirectUri={Uri.EscapeDataString(redirectUri)}";

    public static IResult Set(HttpContext context, string? culture, string? redirectUri)
    {
        var selected = WerkbankCultures.Find(culture);
        if (selected != null)
        {
            AppendCookie(context, selected);
        }

        return Results.LocalRedirect(IsLocalUrl(redirectUri) ? redirectUri! : "/");
    }

    /// <summary>Setzt das Culture-Cookie für ein Jahr; jedes erneute Setzen verlängert es.</summary>
    public static void AppendCookie(HttpContext context, CultureInfo culture) =>
        context.Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieValue(culture),
            new CookieOptions
            {
                Path = "/",
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                IsEssential = true,
                HttpOnly = true,
                SameSite = SameSiteMode.Lax
            });

    public static string CookieValue(CultureInfo culture) =>
        CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture));

    /// <summary>
    /// Nur Pfade dieser Anwendung, damit der Umschalter nicht als offene Weiterleitung missbraucht werden kann.
    /// </summary>
    public static bool IsLocalUrl(string? url) =>
        !string.IsNullOrEmpty(url)
        && url[0] == '/'
        && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'));
}

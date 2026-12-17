using System.Globalization;
using Kuestencode.Shared.UI.Localization;
using Kuestencode.Werkbank.Host.Services.Localization;
using Microsoft.AspNetCore.Localization;

namespace Kuestencode.Werkbank.Host.Middleware;

/// <summary>
/// Stellt das Culture-Cookie aus der gespeicherten Sprache wieder her, wenn es fehlt (abgelaufen, gelöscht,
/// anderes Gerät). Läuft nach der <see cref="AuthMiddleware"/>, weil die persönliche Sprache am Benutzer hängt.
/// </summary>
public class UiLanguageMiddleware
{
    private readonly RequestDelegate _next;

    public UiLanguageMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IUiLanguageService languages)
    {
        if (IsPageRequest(context)
            && !context.Request.Cookies.ContainsKey(CookieRequestCultureProvider.DefaultCookieName)
            && await languages.ResolveAsync(context.User) is { } culture)
        {
            CultureSwitch.AppendCookie(context, culture);

            // Diese Anfrage wurde schon ohne Cookie lokalisiert: Host-Seite und an ein Modul weitergeleitete Seite
            // sollen trotzdem gleich in der gespeicherten Sprache erscheinen, nicht erst ab der nächsten
            var restored = $"{CookieRequestCultureProvider.DefaultCookieName}={Uri.EscapeDataString(CultureSwitch.CookieValue(culture))}";
            var existing = context.Request.Headers.Cookie.ToString();
            context.Request.Headers.Cookie = string.IsNullOrEmpty(existing) ? restored : $"{existing}; {restored}";
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
        }

        await _next(context);
    }

    private static bool IsPageRequest(HttpContext context)
    {
        var path = context.Request.Path.Value ?? string.Empty;
        return HttpMethods.IsGet(context.Request.Method) && !AuthMiddleware.IsApiPath(path) && !Path.HasExtension(path);
    }
}

public static class UiLanguageExtensions
{
    public static IApplicationBuilder UseUiLanguageRestore(this IApplicationBuilder app) =>
        app.UseMiddleware<UiLanguageMiddleware>();

    /// <summary>Sprachumschalter: setzt das Cookie und merkt sich die Wahl dauerhaft.</summary>
    public static IEndpointConventionBuilder MapUiLanguageSwitch(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet(CultureSwitch.Path, async (HttpContext context, string? culture, string? redirectUri, IUiLanguageService languages) =>
        {
            if (WerkbankCultures.Find(culture) is { } selected)
            {
                await languages.RememberAsync(context.User, selected);
            }

            return CultureSwitch.Set(context, culture, redirectUri);
        });
}

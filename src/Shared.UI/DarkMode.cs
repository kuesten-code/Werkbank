using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;

namespace Kuestencode.Shared.UI;

/// <summary>
/// Die Wahl liegt in einem Cookie statt im localStorage, weil der Server sie schon für das erste HTML braucht:
/// Sonst erscheint jede neu geladene Seite (z. B. beim Modulwechsel) kurz hell.
/// </summary>
public static class DarkMode
{
    /// <summary>Wird von wwwroot/js/darkMode.js geschrieben.</summary>
    public const string CookieName = "darkMode";

    public static bool IsEnabled(HttpRequest request) => request.Cookies[CookieName] == "true";

    /// <summary>
    /// Überbrückt die Zeit, bis der MudThemeProvider gerendert ist. Dieselben CSS-Variablen, damit er sie
    /// danach überschreibt und Umschalten ohne Neuladen funktioniert.
    /// </summary>
    public static IHtmlContent InitialStyle(bool isDarkMode)
    {
        if (!isDarkMode)
        {
            return HtmlString.Empty;
        }

        var palette = KuestenCodeTheme.Theme.PaletteDark;
        return new HtmlString(
            $"<style>:root{{--mud-palette-background:{palette.Background};--mud-palette-text-primary:{palette.TextPrimary};}}</style>");
    }
}

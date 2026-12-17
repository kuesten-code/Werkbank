using System.Globalization;
using Kuestencode.Shared.UI.Localization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;

namespace Kuestencode.Shared.UI.Extensions;

public static class LocalizationExtensions
{
    /// <summary>
    /// UI-Sprache Deutsch oder Englisch per Culture-Cookie. Hintergrunddienste ohne Request bleiben deutsch,
    /// ebenso alle Belege, E-Mails und Exporte.
    /// </summary>
    public static IServiceCollection AddWerkbankLocalization(this IServiceCollection services)
    {
        CultureInfo.DefaultThreadCurrentCulture = WerkbankCultures.German;
        CultureInfo.DefaultThreadCurrentUICulture = WerkbankCultures.German;

        services.AddLocalization();
        services.AddSingleton<MudLocalizer, GermanMudLocalizer>();
        services.Configure<RequestLocalizationOptions>(options =>
        {
            options.DefaultRequestCulture = new RequestCulture(WerkbankCultures.German);
            options.SupportedCultures = [.. WerkbankCultures.Supported];
            options.SupportedUICultures = [.. WerkbankCultures.Supported];
            options.RequestCultureProviders = [new CookieRequestCultureProvider()];
        });
        return services;
    }

    public static IApplicationBuilder UseWerkbankLocalization(this IApplicationBuilder app) =>
        app.UseRequestLocalization();
}

using FluentAssertions;
using Kuestencode.Shared.UI;
using Kuestencode.Shared.UI.Extensions;
using Kuestencode.Shared.UI.Localization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MudBlazor;
using Xunit;

namespace Kuestencode.Host.Tests.Shared.Localization;

public class LocalizationSetupTests
{
    private static ServiceProvider BuildServices()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
        services.AddWerkbankLocalization();
        return services.BuildServiceProvider();
    }

    [Fact]
    public void AddWerkbankLocalization_KonfiguriertCookieMitDeutschAlsStandard()
    {
        using var provider = BuildServices();

        var options = provider.GetRequiredService<IOptions<RequestLocalizationOptions>>().Value;

        options.DefaultRequestCulture.Culture.Should().Be(WerkbankCultures.German);
        options.SupportedCultures.Should().Equal(WerkbankCultures.Supported);
        options.SupportedUICultures.Should().Equal(WerkbankCultures.Supported);
        options.RequestCultureProviders.Should().ContainSingle().Which.Should().BeOfType<CookieRequestCultureProvider>();
    }

    [Fact]
    public void AddWerkbankLocalization_RegistriertLocalizerUndMudLocalizer()
    {
        using var provider = BuildServices();

        provider.GetRequiredService<IStringLocalizer<Strings>>().Should().NotBeNull();
        provider.GetRequiredService<MudLocalizer>().Should().BeOfType<GermanMudLocalizer>();
    }

    [Fact]
    public void Localizer_EnglischeOberflaeche_UebersetztText()
    {
        using var provider = BuildServices();
        var localizer = provider.GetRequiredService<IStringLocalizer<Strings>>();

        using (new CultureScope(WerkbankCultures.English))
        {
            localizer["Speichern"].Value.Should().Be("Save");
            localizer["Rechnung {0} wurde erfolgreich erstellt.", "RE-1"].Value.Should().Be("Invoice RE-1 was created successfully.");
        }
    }

    [Fact]
    public void Localizer_DeutscheOberflaeche_LiefertSchluessel()
    {
        using var provider = BuildServices();
        var localizer = provider.GetRequiredService<IStringLocalizer<Strings>>();

        using (new CultureScope(WerkbankCultures.German))
        {
            localizer["Speichern"].Value.Should().Be("Speichern");
            localizer["Rechnung {0} wurde erfolgreich erstellt.", "RE-1"].Value.Should().Be("Rechnung RE-1 wurde erfolgreich erstellt.");
        }
    }

    [Fact]
    public void Localizer_FehlendeUebersetzung_FaelltAufDeutschZurueck()
    {
        using var provider = BuildServices();
        var localizer = provider.GetRequiredService<IStringLocalizer<Strings>>();

        using (new CultureScope(WerkbankCultures.English))
        {
            var text = localizer["Dieser Text ist absichtlich nicht übersetzt"];

            text.ResourceNotFound.Should().BeTrue();
            text.Value.Should().Be("Dieser Text ist absichtlich nicht übersetzt");
        }
    }

    [Fact]
    public void GermanMudLocalizer_DeutscheOberflaeche_Uebersetzt()
    {
        using (new CultureScope(WerkbankCultures.German))
        {
            var text = new GermanMudLocalizer()["MudDataGrid.Apply"];

            text.ResourceNotFound.Should().BeFalse();
            text.Value.Should().Be("Anwenden");
        }
    }

    [Fact]
    public void GermanMudLocalizer_EnglischeOberflaeche_UeberlaesstMudBlazorDasEnglische()
    {
        using (new CultureScope(WerkbankCultures.English))
        {
            var text = new GermanMudLocalizer()["MudDataGrid.Apply"];

            text.ResourceNotFound.Should().BeTrue();
        }
    }
}

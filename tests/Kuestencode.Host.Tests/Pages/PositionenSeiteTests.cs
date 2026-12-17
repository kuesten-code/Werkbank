using FluentAssertions;
using Kuestencode.Host.Tests.Shared.Localization;
using Kuestencode.Shared.UI.Localization;
using Kuestencode.Werkbank.Host.Pages.Settings;
using Kuestencode.Werkbank.Host.Services.Positionskatalog;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Kuestencode.Host.Tests.Pages;

public class PositionenSeiteTests
{
    private static readonly IStringLocalizer Localizer =
        new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()), NullLoggerFactory.Instance)
            .Create(typeof(Strings));

    [Theory]
    [InlineData(PositionsvorlageSpeichern.Stundeneinheit, "Stundenpositionen")]
    [InlineData(PositionsvorlageSpeichern.Dublette, "gibt es bereits")]
    [InlineData(PositionsvorlageSpeichern.NichtGefunden, "gelöscht")]
    [InlineData(PositionsvorlageSpeichern.Ungueltig, "Pflicht")]
    public void Meldung_ErklaertJedesErgebnis(PositionsvorlageSpeichern ergebnis, string enthaelt)
    {
        using var _ = new CultureScope(WerkbankCultures.German);

        Positionen.Meldung(Localizer, ergebnis).Should().Contain(enthaelt);
    }

    [Theory]
    [InlineData(PositionsvorlageSpeichern.Stundeneinheit, "Hourly line items")]
    [InlineData(PositionsvorlageSpeichern.Dublette, "already exists")]
    [InlineData(PositionsvorlageSpeichern.NichtGefunden, "deleted")]
    [InlineData(PositionsvorlageSpeichern.Ungueltig, "required")]
    public void Meldung_EnglischeOberflaeche_IstUebersetzt(PositionsvorlageSpeichern ergebnis, string enthaelt)
    {
        using var _ = new CultureScope(WerkbankCultures.English);

        Positionen.Meldung(Localizer, ergebnis).Should().Contain(enthaelt);
    }
}

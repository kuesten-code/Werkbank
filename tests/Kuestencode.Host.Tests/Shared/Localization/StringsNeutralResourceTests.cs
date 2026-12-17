using FluentAssertions;
using Kuestencode.Shared.UI.Localization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Kuestencode.Host.Tests.Shared.Localization;

/// <summary>
/// Wo zwei Bedeutungen im Deutschen gleich lauten (Einzahl/Mehrzahl, Groß-/Kleinschreibung), bekommt die eine einen
/// eigenen Schlüssel; die neutrale Ressource liefert den deutschen Text – sonst stünde der Schlüssel in der Oberfläche.
/// </summary>
public class StringsNeutralResourceTests
{
    private static readonly IStringLocalizer L = new ResourceManagerStringLocalizerFactory(
        Options.Create(new LocalizationOptions()), NullLoggerFactory.Instance).Create(typeof(Strings));

    [Theory]
    [InlineData("de-DE", "Mitarbeiter", "Mitarbeiter")]
    [InlineData("en-DE", "Mitarbeiter", "Employee")]
    [InlineData("de-DE", "Mitarbeiter (Mehrzahl)", "Mitarbeiter")]
    [InlineData("en-DE", "Mitarbeiter (Mehrzahl)", "Employees")]
    [InlineData("de-DE", "Bestätigungswort Löschen", "LÖSCHEN")]
    [InlineData("en-DE", "Bestätigungswort Löschen", "DELETE")]
    public void SchluesselMitDeutschemWertInNeutralerRessource(string culture, string key, string expected)
    {
        using var scope = new CultureScope(WerkbankCultures.Find(culture)!);

        L[key].Value.Should().Be(expected);
    }
}

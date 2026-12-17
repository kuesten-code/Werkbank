using FluentAssertions;
using Kuestencode.Shared.UI.Localization;
using Xunit;

namespace Kuestencode.Host.Tests.Shared.Localization;

public class WerkbankCulturesTests
{
    [Fact]
    public void Supported_EnthaeltDeutschUndEnglisch()
    {
        WerkbankCultures.Supported.Select(c => c.Name).Should().Equal("de-DE", "en-DE");
    }

    [Fact]
    public void English_FormatiertBetraegeWieInDeutschland()
    {
        1234.56m.ToString("C2", WerkbankCultures.English).Should().Be("1.234,56 €");
        1234.56m.ToString("N2", WerkbankCultures.English).Should().Be("1.234,56");
    }

    [Fact]
    public void English_NutztDeutschesKurzdatumAberEnglischeMonatsnamen()
    {
        var datum = new DateTime(2026, 12, 3);

        datum.ToString("d", WerkbankCultures.English).Should().Be("03.12.2026");
        datum.ToString("MMMM yyyy", WerkbankCultures.English).Should().Be("December 2026");
    }

    [Fact]
    public void Kulturen_SindSchreibgeschuetzt()
    {
        WerkbankCultures.German.IsReadOnly.Should().BeTrue();
        WerkbankCultures.English.IsReadOnly.Should().BeTrue();
    }

    [Theory]
    [InlineData("en-DE", "en-DE")]
    [InlineData("EN-de", "en-DE")]
    [InlineData("de-DE", "de-DE")]
    public void Find_LiefertUnterstuetzteKultur(string name, string erwartet)
    {
        WerkbankCultures.Find(name)!.Name.Should().Be(erwartet);
    }

    [Theory]
    [InlineData("fr-FR")]
    [InlineData("en-US")]
    [InlineData("")]
    [InlineData(null)]
    public void Find_UnbekannteKultur_LiefertNull(string? name)
    {
        WerkbankCultures.Find(name).Should().BeNull();
    }
}

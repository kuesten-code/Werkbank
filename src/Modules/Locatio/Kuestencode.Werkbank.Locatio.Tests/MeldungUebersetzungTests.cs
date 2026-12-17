using FluentAssertions;
using Kuestencode.Werkbank.Locatio.Domain;
using Kuestencode.Werkbank.Locatio.Shared;
using Microsoft.Extensions.Localization;
using Moq;
using Xunit;

namespace Kuestencode.Werkbank.Locatio.Tests;

public class MeldungUebersetzungTests
{
    private readonly IStringLocalizer _l = EnglischerLocalizer();

    [Fact]
    public void Uebersetze_Meldung_SchlaegtTextNachUndSetztArgumenteEin()
    {
        _l.Uebersetze(new Meldung("Einheit {0} ist bereits veräußert.", "Whg 1"))
            .Should().Be("Unit Whg 1 has already been sold.");
    }

    [Fact]
    public void Uebersetze_Validierungsfehler_NutztSeineMeldung()
    {
        _l.Uebersetze(new Validierungsfehler("Einheit {0} ist bereits veräußert.", "Whg 1"))
            .Should().Be("Unit Whg 1 has already been sold.");
    }

    [Fact]
    public void Uebersetze_FremdeException_LiefertDieMessage()
    {
        _l.Uebersetze(new InvalidOperationException("Sequence contains no elements"))
            .Should().Be("Sequence contains no elements");
    }

    private static IStringLocalizer EnglischerLocalizer()
    {
        var localizer = new Mock<IStringLocalizer>();
        localizer.Setup(l => l["Einheit {0} ist bereits veräußert.", It.IsAny<object[]>()])
            .Returns((string name, object[] args) => new LocalizedString(name, string.Format("Unit {0} has already been sold.", args)));
        return localizer.Object;
    }
}

using FluentAssertions;
using Kuestencode.Werkbank.Locatio.Domain;
using Xunit;

namespace Kuestencode.Werkbank.Locatio.Tests.Domain;

public class MeldungTests
{
    [Fact]
    public void ToString_SetztArgumenteDeutschFormatiertEin()
    {
        var meldung = new Meldung("Es gibt bereits {0} Buchungen ab dem {1:dd.MM.yyyy}. Sie bleiben erhalten und gehen weiter an Saldo – bitte prüfen.", 1234, new DateOnly(2026, 7, 1));

        meldung.ToString().Should().StartWith("Es gibt bereits 1234 Buchungen ab dem 01.07.2026.");
    }

    [Fact]
    public void Validierungsfehler_BehaeltSchluesselUndArgumente_MessageBleibtDeutsch()
    {
        var fehler = new Validierungsfehler("Gebäude {0} ist bereits veräußert.", "Hafenstraße 1");

        fehler.Message.Should().Be("Gebäude Hafenstraße 1 ist bereits veräußert.");
        fehler.Meldung.Text.Should().Be("Gebäude {0} ist bereits veräußert.");
        fehler.Meldung.Argumente.Should().Equal("Hafenstraße 1");
        fehler.Should().BeAssignableTo<InvalidOperationException>();
    }
}

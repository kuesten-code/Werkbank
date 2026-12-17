using FluentAssertions;
using Kuestencode.Core.Models;
using Kuestencode.Werkbank.Offerte.Domain.Entities;
using Kuestencode.Werkbank.Offerte.Services.Email;
using Xunit;
using Kuestencode.Core.Enums;

namespace Kuestencode.Werkbank.Offerte.Tests.Services;

public class OfferteEmailTemplateRendererTests
{
    private readonly OfferteEmailTemplateRenderer _renderer = new();

    private static Angebot MakeAngebot() => new()
    {
        Angebotsnummer = "AN-2026-001",
        Erstelldatum = new DateTime(2026, 1, 15),
        GueltigBis = new DateTime(2026, 2, 15),
        Positionen = new List<Angebotsposition>
        {
            new() { Menge = 2, Einzelpreis = 100m, Steuersatz = 19m }
        }
    };

    // ─── RenderContentHtml ──────────────────────────────────────────────────

    [Fact]
    public void RenderContentHtml_EnthaeltAngebotsnummerUndBetrag()
    {
        var html = _renderer.RenderContentHtml(MakeAngebot(), DocumentLanguage.German);

        html.Should().Contain("AN-2026-001");
        html.Should().Contain("15.01.2026");
        html.Should().Contain("15.02.2026");
    }

    // ─── RenderContentText ──────────────────────────────────────────────────

    [Fact]
    public void RenderContentText_EnthaeltAngebotsnummerUndDaten()
    {
        var text = _renderer.RenderContentText(MakeAngebot(), DocumentLanguage.German);

        text.Should().Contain("AN-2026-001");
        text.Should().Contain("ANGEBOTSDETAILS");
        text.Should().Contain("15.01.2026");
    }

    // ─── ResolveGreeting ────────────────────────────────────────────────────

    [Fact]
    public void ResolveGreeting_CustomMessageGesetzt_GibtCustomMessageZurueck()
    {
        var kunde = new Customer { Salutation = "Sehr geehrte Frau Muster," };

        var result = _renderer.ResolveGreeting(kunde, "Individuelle Nachricht");

        result.Should().Be("Individuelle Nachricht");
    }

    [Fact]
    public void ResolveGreeting_KeineCustomMessage_VerwendetKundenSalutation()
    {
        var kunde = new Customer { Salutation = "Sehr geehrte Frau Muster," };

        var result = _renderer.ResolveGreeting(kunde, null);

        result.Should().Be("Sehr geehrte Frau Muster,");
    }

    [Fact]
    public void ResolveGreeting_WederCustomMessageNochSalutation_GibtNullZurueck()
    {
        var kunde = new Customer { Salutation = null };

        var result = _renderer.ResolveGreeting(kunde, "  ");

        result.Should().BeNull();
    }

    // ─── Belegsprache Englisch ──────────────────────────────────────────────

    [Fact]
    public void RenderContentHtml_Englisch_UebersetztUndFormatiertEnglisch()
    {
        var html = _renderer.RenderContentHtml(MakeAngebot(), DocumentLanguage.English);

        html.Should().ContainAll(
            "Please find attached our quote <strong>AN-2026-001</strong>.",
            "<strong>Quote amount:</strong>", "€238.00",
            "<strong>Quote number:</strong>", "<strong>Quote date:</strong>", "15/01/2026",
            "<strong>Valid until:</strong>", "15/02/2026",
            "You will find the quote attached to this email as a PDF file.",
            "If you have any questions, please do not hesitate to contact us.");
        html.Should().NotContainAny("Angebotsbetrag", "anbei");
    }

    [Fact]
    public void RenderContentText_Englisch_BuendigeWertespalte()
    {
        var text = _renderer.RenderContentText(MakeAngebot(), DocumentLanguage.English);

        text.Should().StartWith("Please find attached our quote AN-2026-001.\n\nQUOTE DETAILS:\n--------------\n");
        text.Should().Contain("Quote amount:     €238.00\nQuote number:     AN-2026-001\nQuote date:       15/01/2026\nValid until:      15/02/2026\n");
        text.Should().EndWith("If you have any questions, please do not hesitate to contact us.");
    }

    [Fact]
    public void RenderContentText_Deutsch_BehaeltBisherigeSpaltenbreite()
    {
        var text = _renderer.RenderContentText(MakeAngebot(), DocumentLanguage.German);

        text.Should().Contain("Angebotsbetrag:   238,00 €\nAngebotsnummer:   AN-2026-001\nAngebotsdatum:    15.01.2026\nGültig bis:       15.02.2026\n");
    }
}

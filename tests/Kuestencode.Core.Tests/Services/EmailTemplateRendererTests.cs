using FluentAssertions;
using Kuestencode.Core.Enums;
using Kuestencode.Core.Models;
using Kuestencode.Core.Services;
using Xunit;

namespace Kuestencode.Core.Tests.Services;

/// <summary>
/// Security-Audit N2: Firmen- und Anredetexte landen kodiert im HTML-Mailbody.
/// </summary>
public class EmailTemplateRendererTests
{
    private static Company Company(string name = "Nordlicht GmbH") => new()
    {
        OwnerFullName = "Max Mustermann",
        BusinessName = name,
        EmailSignature = "Max <b>Mustermann</b>\nGeschäftsführer",
        EmailPrimaryColor = "#123456\" onload=\"alert(1)"
    };

    [Fact]
    public void WrapHtml_MarkupInFirmenUndAnredetexten_WirdKodiert()
    {
        var html = EmailTemplateRenderer.WrapHtml(Company("<script>alert(1)</script>"), "<p>Inhalt</p>",
            greeting: "Hallo <img src=x onerror=alert(1)>,", includeClosing: true, DocumentLanguage.German);

        html.Should().NotContain("<script>").And.NotContain("<img").And.NotContain("<b>");
        html.Should().Contain("&lt;script&gt;alert(1)&lt;/script&gt;");
        html.Should().Contain("Hallo &lt;img src=x onerror=alert(1)&gt;,");
        html.Should().NotContain("\" onload=\"");
    }

    [Fact]
    public void WrapHtml_InhaltDesModulsBleibtHtml()
    {
        var html = EmailTemplateRenderer.WrapHtml(Company(), "<p>Inhalt</p>", greeting: null, includeClosing: false, DocumentLanguage.German);

        html.Should().Contain("<p>Inhalt</p>");
    }

    [Fact]
    public void WrapHtml_ZeilenumbruecheUndUmlauteBleibenLesbar()
    {
        var html = EmailTemplateRenderer.WrapHtml(Company(), "", greeting: null, includeClosing: false, DocumentLanguage.German);

        html.Should().Contain("Max &lt;b&gt;Mustermann&lt;/b&gt;<br>Geschäftsführer");
    }

    [Theory]
    [InlineData("a & b", "a &amp; b")]
    [InlineData("\"'", "&quot;&#39;")]
    [InlineData(null, "")]
    public void Html_KodiertNurHtmlRelevanteZeichen(string? input, string expected)
    {
        EmailTemplateRenderer.Html(input).Should().Be(expected);
    }

    private static Company ContactCompany() => new()
    {
        OwnerFullName = "Max Mustermann",
        BusinessName = "Nordlicht GmbH",
        Phone = "040 123",
        Email = "info@nordlicht.de",
        Website = "nordlicht.de",
        TaxNumber = "12/345/67890",
        VatId = "DE123456789",
        EmailGreeting = "Moin,",
        EmailClosing = "Beste Grüße",
        EmailGreetingEn = "Hello,",
        EmailClosingEn = "Best regards"
    };

    [Fact]
    public void WrapHtml_Deutsch_NutztDeutscheTexteUndBeschriftungen()
    {
        var html = EmailTemplateRenderer.WrapHtml(ContactCompany(), "<p/>", greeting: null, includeClosing: true, DocumentLanguage.German);

        html.Should().Contain("<html lang=\"de\">");
        html.Should().Contain("Moin,").And.Contain("Beste Grüße");
        html.Should().Contain("Tel: 040 123 · E-Mail: info@nordlicht.de · Web: nordlicht.de");
        html.Should().Contain("Steuernummer: 12/345/67890 · USt-IdNr: DE123456789");
    }

    [Fact]
    public void WrapHtml_Englisch_NutztEnglischeFirmentexteUndBeschriftungen()
    {
        var html = EmailTemplateRenderer.WrapHtml(ContactCompany(), "<p/>", greeting: null, includeClosing: true, DocumentLanguage.English);

        html.Should().Contain("<html lang=\"en\">");
        html.Should().Contain("Hello,").And.Contain("Best regards");
        html.Should().NotContain("Moin,").And.NotContain("Beste Grüße");
        html.Should().Contain("Phone: 040 123 · Email: info@nordlicht.de · Web: nordlicht.de");
        html.Should().Contain("Tax number: 12/345/67890 · VAT ID: DE123456789");
    }

    [Fact]
    public void WrapHtml_EnglischOhneEigeneTexte_NutztEnglischeStandardtexte()
    {
        var html = EmailTemplateRenderer.WrapHtml(new Company { OwnerFullName = "Max Mustermann" }, "<p/>",
            greeting: null, includeClosing: true, DocumentLanguage.English);

        html.Should().Contain("Dear Sir or Madam,").And.Contain("Kind regards");
    }

    [Fact]
    public void WrapHtml_KundenanredeHatVorrangVorFirmentext()
    {
        var html = EmailTemplateRenderer.WrapHtml(ContactCompany(), "<p/>", greeting: "Dear Ms Smith,", includeClosing: false, DocumentLanguage.English);

        html.Should().Contain("Dear Ms Smith,").And.NotContain("Hello,");
        html.Should().NotContain("Best regards");
    }

    [Fact]
    public void WrapText_Englisch_UebersetztAnredeGrussformelUndFussbereich()
    {
        var text = EmailTemplateRenderer.WrapText(ContactCompany(), "Content", greeting: null, includeClosing: true, DocumentLanguage.English)
            .ReplaceLineEndings("\n");

        text.Should().StartWith("Hello,");
        text.Should().Contain("Content").And.Contain("Best regards");
        text.Should().Contain("Phone: 040 123\n").And.Contain("Email: info@nordlicht.de\n").And.Contain("Web: nordlicht.de\n");
        text.Should().Contain("Tax number: 12/345/67890\n").And.EndWith("VAT ID: DE123456789");
    }

    [Fact]
    public void WrapText_Deutsch_OhneGrussformel_LaesstSieWeg()
    {
        var text = EmailTemplateRenderer.WrapText(ContactCompany(), "Inhalt", greeting: null, includeClosing: false, DocumentLanguage.German);

        text.Should().StartWith("Moin,").And.NotContain("Beste Grüße");
        text.Should().Contain("Steuernummer: 12/345/67890");
    }
}

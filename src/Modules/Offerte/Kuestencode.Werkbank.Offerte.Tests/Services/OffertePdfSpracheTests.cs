using FluentAssertions;
using Kuestencode.Core.Enums;
using Kuestencode.Core.Interfaces;
using Kuestencode.Core.Models;
using Kuestencode.Werkbank.Offerte.Data.Repositories;
using Kuestencode.Werkbank.Offerte.Domain.Entities;
using Kuestencode.Werkbank.Offerte.Services;
using Kuestencode.Werkbank.Offerte.Services.Pdf;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;
using Xunit;

namespace Kuestencode.Werkbank.Offerte.Tests.Services;

/// <summary>
/// Angebote an Kunden mit Belegsprache Englisch – über alle Layouts der gemeinsamen PDF-Bibliothek.
/// </summary>
public class OffertePdfSpracheTests
{
    private readonly OffertePdfService _service = new(
        Mock.Of<IAngebotRepository>(), Mock.Of<ICustomerService>(), Mock.Of<ICompanyService>(),
        Mock.Of<IOfferteSettingsService>(), NullLogger<OffertePdfService>.Instance);

    public static TheoryData<PdfLayout> Layouts => new() { PdfLayout.Klar, PdfLayout.Strukturiert, PdfLayout.Betont };

    private static readonly Company Firma = new()
    {
        OwnerFullName = "Erika Musterfrau",
        Address = "Hafenstraße 1",
        PostalCode = "20457",
        City = "Hamburg",
        Phone = "040 123",
        BankName = "VR Bank Nord eG",
        BankAccount = "DE23217635420032798824",
        TaxNumber = "12/345/67890",
        IsKleinunternehmer = false
    };

    private static Customer Kunde(DocumentLanguage language) => new()
    {
        Name = "Acme Ltd",
        CustomerNumber = "K-0042",
        Address = "1 King Street",
        PostalCode = "EC2V 8AU",
        City = "London",
        DocumentLanguage = language
    };

    private static Angebot Angebot()
    {
        var angebot = new OffertePreviewService().GenerateSampleAngebot(Firma);
        angebot.Erstelldatum = new DateTime(2026, 3, 15);
        angebot.GueltigBis = new DateTime(2026, 4, 14);
        return angebot;
    }

    private string Render(OfferteSettings settings, DocumentLanguage language)
    {
        using var pdf = PdfDocument.Open(_service.Erstelle(Angebot(), Kunde(language), Firma, settings));
        return string.Join("\n", pdf.GetPages().Select(page => ContentOrderTextExtractor.GetText(page)));
    }

    [Theory]
    [MemberData(nameof(Layouts))]
    public void EnglischerKunde_AngebotIstEnglisch(PdfLayout layout)
    {
        var text = Render(new OfferteSettings { PdfLayout = layout }, DocumentLanguage.English);

        text.Should().ContainAll(
            "Date: 15/03/2026", "Customer no.: K-0042", "Valid until: 14/04/2026",
            "Dear Sir or Madam,", "We are pleased to submit the following quote:",
            "Item", "Description", "Quantity", "Unit price", "VAT", "Total",
            "Net total:", "VAT (19%):", "Gross total:", "€",
            "We look forward to hearing from you and will be happy to answer any questions.",
            "Tax no.: 12/345/67890", "IBAN: DE23217635420032798824");
        text.Should().NotContainAny("Gültig bis", "Nettosumme", "Sehr geehrte", "Angebot");
    }

    [Fact]
    public void EnglischerKunde_KlarZeigtDokumenttypMitNummer()
    {
        Render(new OfferteSettings { PdfLayout = PdfLayout.Klar }, DocumentLanguage.English)
            .Should().Contain("Quote AN-2025-001");
    }

    [Theory]
    [MemberData(nameof(Layouts))]
    public void DeutscherKunde_BleibtDeutsch(PdfLayout layout)
    {
        var text = Render(new OfferteSettings { PdfLayout = layout }, DocumentLanguage.German);

        text.Should().ContainAll("Datum: 15.03.2026", "Gültig bis: 14.04.2026", "Sehr geehrte Damen und Herren,", "Nettosumme:");
        text.Should().NotContainAny("Quote", "Net total:");
    }

    [Theory]
    [MemberData(nameof(Layouts))]
    public void EnglischeEinstellungstexte_ErsetzenDieDeutschen(PdfLayout layout)
    {
        var settings = new OfferteSettings
        {
            PdfLayout = layout,
            PdfHeaderText = "Offerte",
            PdfFooterText = "Deutscher Schlusstext",
            PdfValidityNotice = "Gültig bis {{Gueltigkeitsdatum}}.",
            PdfHeaderTextEn = "Estimate",
            PdfFooterTextEn = "English closing text",
            PdfValidityNoticeEn = "Valid until {{Gueltigkeitsdatum}}."
        };

        var english = Render(settings, DocumentLanguage.English);
        var german = Render(settings, DocumentLanguage.German);

        // Klar setzt den Dokumenttyp vor die Nummer, Strukturiert und Betont schreiben ihn in Großbuchstaben
        english.ToUpperInvariant().Should().Contain("ESTIMATE");
        english.Should().ContainAll("English closing text", "Valid until 14/04/2026.");
        english.Should().NotContainAny("Offerte", "OFFERTE", "Deutscher Schlusstext");
        german.ToUpperInvariant().Should().Contain("OFFERTE");
        german.Should().ContainAll("Deutscher Schlusstext", "Gültig bis 14.04.2026.");
    }

    [Fact]
    public void Kleinunternehmer_EnglischerHinweis()
    {
        var firma = new Company { OwnerFullName = "Erika Musterfrau", IsKleinunternehmer = true };
        using var pdf = PdfDocument.Open(_service.Erstelle(Angebot(), Kunde(DocumentLanguage.English), firma, new OfferteSettings()));
        var text = string.Join("\n", pdf.GetPages().Select(page => ContentOrderTextExtractor.GetText(page)));

        text.Should().Contain("VAT (0%, Section 19 UStG):");
        text.Should().Contain("No VAT is charged pursuant to Section 19 UStG (small business regulation).");
    }

    [Fact]
    public void RabattUndAbschnitt_Englisch()
    {
        var angebot = Angebot();
        angebot.RabattTyp = Kuestencode.Werkbank.Offerte.Domain.Enums.AngebotRabattTyp.Prozentual;
        angebot.RabattWert = 10m;
        angebot.Positionen.Add(new Angebotsposition { Position = 0, Text = "Phase 1", IsHeader = true });

        using var pdf = PdfDocument.Open(_service.Erstelle(angebot, Kunde(DocumentLanguage.English), Firma, new OfferteSettings()));
        var text = string.Join("\n", pdf.GetPages().Select(page => ContentOrderTextExtractor.GetText(page)));

        text.Should().ContainAll("Phase 1", "Subtotal:", "Discount (10%):", "-€");
    }
}

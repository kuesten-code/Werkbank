using Kuestencode.Core.Models;
using Kuestencode.Shared.Pdf.Core;
using Kuestencode.Shared.Pdf.Layouts;
using Kuestencode.Shared.Pdf.Styling;
using Kuestencode.Werkbank.Offerte.Domain.Entities;
using Kuestencode.Werkbank.Offerte.Domain.Enums;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace Kuestencode.Werkbank.Offerte.Services.Pdf.Layouts;

/// <summary>
/// "Strukturiert" Layout-Implementierung für Angebots-PDFs.
/// Mit Boxen und Trennlinien für klare visuelle Struktur.
/// </summary>
public class OfferteStrukturiertLayout : StrukturiertDocumentLayout, IDocument
{
    private readonly Angebot _angebot;
    private readonly Customer _kunde;
    private readonly Company _firma;
    private readonly OfferteSettings _settings;

    public OfferteStrukturiertLayout(Angebot angebot, Customer kunde, Company firma, OfferteSettings settings)
    {
        _angebot = angebot;
        _kunde = kunde;
        _firma = firma;
        _settings = settings;
    }

    protected override PdfDocumentContext Context => new()
    {
        Company = _firma,
        Customer = _kunde,
        PrimaryColor = _settings.PdfPrimaryColor ?? PdfColors.DefaultPrimary,
        AccentColor = _settings.PdfAccentColor ?? PdfColors.DefaultAccent
    };

    protected override PdfDocumentInfo Metadata => new()
    {
        DocumentType = DocumentText.Choose(_settings.PdfHeaderText, _settings.PdfHeaderTextEn) ?? DocumentText["Angebot"],
        DocumentNumber = _angebot.Angebotsnummer,
        DocumentDate = _angebot.Erstelldatum,
        CustomerNumber = _kunde.CustomerNumber,
        DueDate = _angebot.GueltigBis,
        DueDateLabel = DocumentText["Gültig bis:"],
        Reference = _angebot.Referenz
    };

    protected override DocumentTexts Texts => new()
    {
        Greeting = !string.IsNullOrWhiteSpace(_kunde.Salutation)
            ? _kunde.Salutation
            : DocumentText["Sehr geehrte Damen und Herren,"],
        Introduction = !string.IsNullOrWhiteSpace(_angebot.Einleitung)
            ? _angebot.Einleitung
            : DocumentText["gerne unterbreiten wir Ihnen folgendes Angebot:"],
        ClosingText = GetClosingText()
    };

    protected override IEnumerable<DocumentLineItem> LineItems =>
        _angebot.Positionen.OrderBy(p => p.Position).Select(p => new DocumentLineItem
        {
            Position = p.Position,
            Description = p.Text,
            Quantity = p.Menge,
            Unit = p.Einheit,
            UnitPrice = p.Einzelpreis,
            VatRate = p.Steuersatz,
            IsHeader = p.IsHeader
        });

    protected override DocumentSummary Summary
    {
        get
        {
            var netto = _angebot.Nettosumme;
            var rabattBetrag = _angebot.RabattBetrag;
            var discountFactor = netto > 0 && rabattBetrag > 0 ? 1 - rabattBetrag / netto : 1m;
            return new()
            {
                TotalNet = netto,
                DiscountAmount = rabattBetrag > 0 ? rabattBetrag : null,
                DiscountPercent = _angebot.RabattTyp == AngebotRabattTyp.Prozentual ? _angebot.RabattWert : null,
                VatGroups = _angebot.Positionen
                    .Where(p => !p.IsHeader)
                    .GroupBy(p => p.Steuersatz)
                    .Select(g => new VatGroup { Rate = g.Key, Amount = Math.Round(g.Sum(p => p.Nettosumme) * discountFactor * g.Key / 100, 2) })
                    .Where(v => v.Amount > 0)
                    .OrderBy(v => v.Rate)
                    .ToList()
            };
        }
    }

    protected override bool ShowVatColumn => !_firma.IsKleinunternehmer;
    protected override bool IsKleinunternehmer => _firma.IsKleinunternehmer;

    /// <summary>
    /// Rendert zusätzliche Inhalte nach der Zusammenfassung (z.B. Gültigkeitshinweis).
    /// </summary>
    protected override void RenderAdditionalContent(ColumnDescriptor column)
    {
        // Gültigkeitshinweis
        var validityNotice = DocumentText.Choose(_settings.PdfValidityNotice, _settings.PdfValidityNoticeEn);
        if (!string.IsNullOrWhiteSpace(validityNotice))
        {
            var validityText = validityNotice
                .Replace("{{Gueltigkeitsdatum}}", DocumentText.Date(_angebot.GueltigBis));
            column.Item().PaddingTop(20).Text(validityText)
                .FontSize(PdfFonts.Small)
                .FontColor(PdfColors.TextSecondary);
        }
    }

    private string GetClosingText()
    {
        if (!string.IsNullOrWhiteSpace(_angebot.Schlusstext))
            return _angebot.Schlusstext;

        var footerText = DocumentText.Choose(_settings.PdfFooterText, _settings.PdfFooterTextEn);
        if (!string.IsNullOrWhiteSpace(footerText))
            return footerText;

        return DocumentText["Wir freuen uns auf Ihre Rückmeldung und stehen für Rückfragen gerne zur Verfügung."];
    }

    // IDocument implementation
    public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(QuestPDF.Helpers.PageSizes.A4);
            page.Margin(2, QuestPDF.Infrastructure.Unit.Centimetre);
            page.DefaultTextStyle(x => x.FontSize(10).FontColor(PdfColors.TextPrimary));

            page.Header().Element(RenderHeader);
            page.Content().Element(RenderContent);
            page.Footer().Element(RenderFooter);
        });
    }
}

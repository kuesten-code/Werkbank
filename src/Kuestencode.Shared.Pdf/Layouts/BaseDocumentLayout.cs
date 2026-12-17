using Kuestencode.Core.Localization;
using Kuestencode.Core.Models;
using Kuestencode.Shared.Pdf.Core;
using Kuestencode.Shared.Pdf.Styling;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace Kuestencode.Shared.Pdf.Layouts;

/// <summary>
/// Basis-Klasse für alle PDF-Layout-Renderer mit gemeinsamer Funktionalität.
/// </summary>
public abstract class BaseDocumentLayout
{
    /// <summary>Belegtexte und Zahlenformate in der Sprache des Empfängers.</summary>
    protected abstract DocumentLocalizer DocumentText { get; }

    /// <summary>
    /// Rendert die Empfängeradresse.
    /// </summary>
    protected void RenderRecipientAddress(ColumnDescriptor column, Customer customer)
    {
        column.Item().Text(customer.Name)
            .FontSize(PdfFonts.SectionHeader)
            .Bold();
        column.Item().Text(customer.Address)
            .FontSize(PdfFonts.Body);
        column.Item().Text($"{customer.PostalCode} {customer.City}")
            .FontSize(PdfFonts.Body);
    }

    /// <summary>
    /// Rendert die Anrede/Begrüßung.
    /// </summary>
    protected void RenderGreeting(ColumnDescriptor column, DocumentTexts texts, Customer customer)
    {
        // Kundenspezifische Anrede oder Standard
        var salutation = !string.IsNullOrWhiteSpace(customer.Salutation)
            ? customer.Salutation
            : DocumentText["Sehr geehrte Damen und Herren,"];

        column.Item().Text(salutation)
            .FontSize(PdfFonts.Body);

        // Einleitungstext
        if (!string.IsNullOrWhiteSpace(texts.Introduction))
        {
            column.Item().PaddingTop(10).Text(texts.Introduction)
                .FontSize(PdfFonts.Body);
        }
    }

    /// <summary>
    /// Rendert die Positionstabelle.
    /// </summary>
    protected void RenderItemsTable(
        ColumnDescriptor column,
        IEnumerable<DocumentLineItem> items,
        string primaryColor,
        bool showVatColumn,
        bool withBorder = false)
    {
        var tableContainer = column.Item().PaddingTop(20);

        if (withBorder)
        {
            tableContainer = tableContainer.Border(1).BorderColor(primaryColor);
        }

        tableContainer.Table(table =>
        {
            // Spaltendefinition
            if (showVatColumn)
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(40);  // Pos.
                    columns.RelativeColumn(4);   // Beschreibung
                    columns.ConstantColumn(60);  // Menge
                    columns.ConstantColumn(80);  // Einzelpreis
                    columns.ConstantColumn(50);  // MwSt
                    columns.ConstantColumn(80);  // Gesamtpreis
                });
            }
            else
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(40);  // Pos.
                    columns.RelativeColumn(4);   // Beschreibung
                    columns.ConstantColumn(60);  // Menge
                    columns.ConstantColumn(80);  // Einzelpreis
                    columns.ConstantColumn(80);  // Gesamtpreis
                });
            }

            // Header
            table.Header(header =>
            {
                header.Cell().Background(primaryColor)
                    .Padding(5).Text(DocumentText["Pos."]).FontColor(PdfColors.White).FontSize(PdfFonts.Small).Bold();
                header.Cell().Background(primaryColor)
                    .Padding(5).Text(DocumentText["Beschreibung"]).FontColor(PdfColors.White).FontSize(PdfFonts.Small).Bold();
                header.Cell().Background(primaryColor)
                    .Padding(5).AlignRight().Text(DocumentText["Menge"]).FontColor(PdfColors.White).FontSize(PdfFonts.Small).Bold();
                header.Cell().Background(primaryColor)
                    .Padding(5).AlignRight().Text(DocumentText["Einzelpreis"]).FontColor(PdfColors.White).FontSize(PdfFonts.Small).Bold();

                if (showVatColumn)
                {
                    header.Cell().Background(primaryColor)
                        .Padding(5).AlignRight().Text(DocumentText["MwSt"]).FontColor(PdfColors.White).FontSize(PdfFonts.Small).Bold();
                }

                header.Cell().Background(primaryColor)
                    .Padding(5).AlignRight().Text(DocumentText["Gesamt"]).FontColor(PdfColors.White).FontSize(PdfFonts.Small).Bold();
            });

            // Positionen
            var orderedItems = items.OrderBy(i => i.Position).ToList();
            var sections = BuildSections(orderedItems);
            var hasHeaders = sections.Any(s => s.Header != null);
            int columnCount = showVatColumn ? 6 : 5;
            int positionCounter = 0;

            foreach (var section in sections)
            {
                if (section.Header != null)
                {
                    // Section header row spanning all columns
                    table.Cell().ColumnSpan((uint)columnCount)
                        .BorderTop(1).BorderColor(PdfColors.Divider)
                        .Background(PdfColors.BackgroundAlternate).Padding(5)
                        .Text(section.Header.Description).Bold().FontSize(PdfFonts.Small);
                }

                for (int i = 0; i < section.Items.Count; i++)
                {
                    var item = section.Items[i];
                    positionCounter++;
                    var bgColor = positionCounter % 2 == 0 ? PdfColors.BackgroundAlternate : PdfColors.White;

                    if (withBorder)
                        RenderItemRowWithBorder(table, item, bgColor, showVatColumn, positionCounter);
                    else
                        RenderItemRow(table, item, bgColor, showVatColumn, positionCounter);
                }

                // Section subtotal after each titled section
                if (hasHeaders && section.Header != null && section.Items.Count > 0)
                {
                    var subtotal = section.Items.Sum(i => i.TotalNet);
                    int subtotalLabelSpan = columnCount - 1;
                    table.Cell().ColumnSpan((uint)subtotalLabelSpan).AlignRight().PaddingRight(5).PaddingTop(3).PaddingBottom(3)
                        .Text(DocumentText["Zwischensumme:"]).FontSize(PdfFonts.Small).Italic().FontColor(PdfColors.TextSecondary);
                    table.Cell().AlignRight().BorderTop(1).BorderColor(PdfColors.Divider).Padding(3)
                        .Text(DocumentText.Money(subtotal)).FontSize(PdfFonts.Small).Bold();
                }
            }
        });
    }

    private static List<(DocumentLineItem? Header, List<DocumentLineItem> Items)> BuildSections(List<DocumentLineItem> orderedItems)
    {
        var sections = new List<(DocumentLineItem? Header, List<DocumentLineItem> Items)>();
        DocumentLineItem? currentHeader = null;
        var currentItems = new List<DocumentLineItem>();

        foreach (var item in orderedItems)
        {
            if (item.IsHeader)
            {
                sections.Add((currentHeader, currentItems));
                currentHeader = item;
                currentItems = new List<DocumentLineItem>();
            }
            else
            {
                currentItems.Add(item);
            }
        }
        sections.Add((currentHeader, currentItems));
        return sections.Where(s => s.Header != null || s.Items.Count > 0).ToList();
    }

    private void RenderItemRow(TableDescriptor table, DocumentLineItem item, string bgColor, bool showVatColumn, int displayPosition)
    {
        var mengeText = string.IsNullOrWhiteSpace(item.Unit)
            ? item.Quantity.ToString("N3", DocumentText.Culture)
            : $"{item.Quantity.ToString("N3", DocumentText.Culture)} {item.Unit}";

        table.Cell().Background(bgColor).Padding(5)
            .Text(displayPosition.ToString()).FontSize(PdfFonts.Small);
        table.Cell().Background(bgColor).Padding(5)
            .Text(text => AppendMultilineText(text, item.Description, PdfFonts.Small));
        table.Cell().Background(bgColor).Padding(5).AlignRight()
            .Text(mengeText).FontSize(PdfFonts.Small);
        table.Cell().Background(bgColor).Padding(5).AlignRight()
            .Text(DocumentText.Money(item.UnitPrice)).FontSize(PdfFonts.Small);

        if (showVatColumn)
        {
            table.Cell().Background(bgColor).Padding(5).AlignRight()
                .Text($"{item.VatRate.ToString("N0", DocumentText.Culture)}%").FontSize(PdfFonts.Small);
        }

        table.Cell().Background(bgColor).Padding(5).AlignRight()
            .Text(DocumentText.Money(item.TotalNet)).FontSize(PdfFonts.Small);
    }

    private void RenderItemRowWithBorder(TableDescriptor table, DocumentLineItem item, string bgColor, bool showVatColumn, int displayPosition)
    {
        var mengeText = string.IsNullOrWhiteSpace(item.Unit)
            ? item.Quantity.ToString("N3", DocumentText.Culture)
            : $"{item.Quantity.ToString("N3", DocumentText.Culture)} {item.Unit}";

        table.Cell().Background(bgColor).BorderBottom(1).BorderColor(PdfColors.Divider).Padding(5)
            .Text(displayPosition.ToString()).FontSize(PdfFonts.Small);
        table.Cell().Background(bgColor).BorderBottom(1).BorderColor(PdfColors.Divider).Padding(5)
            .Text(text => AppendMultilineText(text, item.Description, PdfFonts.Small));
        table.Cell().Background(bgColor).BorderBottom(1).BorderColor(PdfColors.Divider).Padding(5).AlignRight()
            .Text(mengeText).FontSize(PdfFonts.Small);
        table.Cell().Background(bgColor).BorderBottom(1).BorderColor(PdfColors.Divider).Padding(5).AlignRight()
            .Text(DocumentText.Money(item.UnitPrice)).FontSize(PdfFonts.Small);

        if (showVatColumn)
        {
            table.Cell().Background(bgColor).BorderBottom(1).BorderColor(PdfColors.Divider).Padding(5).AlignRight()
                .Text($"{item.VatRate.ToString("N0", DocumentText.Culture)}%").FontSize(PdfFonts.Small);
        }

        table.Cell().Background(bgColor).BorderBottom(1).BorderColor(PdfColors.Divider).Padding(5).AlignRight()
            .Text(DocumentText.Money(item.TotalNet)).FontSize(PdfFonts.Small);
    }

    /// <summary>
    /// Rendert den Summenblock (Standard-Stil ohne Hintergrund).
    /// </summary>
    protected void RenderSummaryStandard(IContainer container, DocumentSummary summary, bool isKleinunternehmer)
    {
        container.AlignRight().Width(250).Column(sumColumn =>
        {
            RenderSummaryContent(sumColumn, summary, isKleinunternehmer, null);
        });
    }

    /// <summary>
    /// Rendert den Summenblock mit Rahmen.
    /// </summary>
    protected void RenderSummaryWithBorder(IContainer container, DocumentSummary summary, bool isKleinunternehmer, string accentColor)
    {
        container.AlignRight().Width(250).Border(1).BorderColor(accentColor).Padding(10).Column(sumColumn =>
        {
            RenderSummaryContent(sumColumn, summary, isKleinunternehmer, null);
        });
    }

    /// <summary>
    /// Rendert den Summenblock mit farbigem Hintergrund.
    /// </summary>
    protected void RenderSummaryWithBackground(IContainer container, DocumentSummary summary, bool isKleinunternehmer, string accentColor)
    {
        container.AlignRight().Width(250).Background(accentColor).Padding(10).Column(sumColumn =>
        {
            RenderSummaryContent(sumColumn, summary, isKleinunternehmer, PdfColors.White);
        });
    }

    private void RenderSummaryContent(ColumnDescriptor sumColumn, DocumentSummary summary, bool isKleinunternehmer, string? textColor)
    {
        // Nettosumme
        sumColumn.Item().Row(row =>
        {
            var text = row.RelativeItem().Text(DocumentText["Nettosumme:"]).FontSize(PdfFonts.Body);
            if (textColor != null) text.FontColor(textColor);

            var amountText = row.ConstantItem(100).AlignRight().Text(DocumentText.Money(summary.TotalNet)).FontSize(PdfFonts.Body);
            if (textColor != null) amountText.FontColor(textColor);
        });

        // Rabatt (falls vorhanden)
        if (summary.DiscountAmount > 0)
        {
            sumColumn.Item().PaddingTop(3).Row(row =>
            {
                var discountText = summary.DiscountPercent.HasValue
                    ? DocumentText["Rabatt ({0}%):", summary.DiscountPercent.Value]
                    : DocumentText["Rabatt:"];

                var labelText = row.RelativeItem().Text(discountText).FontSize(PdfFonts.Body);
                if (textColor != null)
                    labelText.FontColor(textColor);
                else
                    labelText.FontColor(PdfColors.TextSecondary);

                var amountText = row.ConstantItem(100).AlignRight().Text($"-{DocumentText.Money(summary.DiscountAmount.Value)}").FontSize(PdfFonts.Body);
                if (textColor != null)
                    amountText.FontColor(textColor);
                else
                    amountText.FontColor(PdfColors.TextSecondary);
            });

            // Zwischensumme
            sumColumn.Item().PaddingTop(3).Row(row =>
            {
                var text = row.RelativeItem().Text(DocumentText["Zwischensumme:"]).FontSize(PdfFonts.Body);
                if (textColor != null) text.FontColor(textColor);

                var amountText = row.ConstantItem(100).AlignRight().Text(DocumentText.Money(summary.TotalNetAfterDiscount)).FontSize(PdfFonts.Body);
                if (textColor != null) amountText.FontColor(textColor);
            });
        }

        // MwSt
        if (isKleinunternehmer)
        {
            sumColumn.Item().PaddingTop(3).Row(row =>
            {
                var labelText = row.RelativeItem().Text(DocumentText["MwSt (0% §19 UStG):"]).FontSize(PdfFonts.Body);
                if (textColor != null)
                    labelText.FontColor(textColor);
                else
                    labelText.FontColor(PdfColors.TextSecondary);

                var amountText = row.ConstantItem(100).AlignRight().Text(DocumentText.Money(0m)).FontSize(PdfFonts.Body);
                if (textColor != null) amountText.FontColor(textColor);
            });
        }
        else
        {
            foreach (var vat in summary.VatGroups.OrderBy(v => v.Rate))
            {
                sumColumn.Item().PaddingTop(3).Row(row =>
                {
                    var labelText = row.RelativeItem().Text(DocumentText["MwSt ({0}%):", vat.Rate.ToString("N0", DocumentText.Culture)]).FontSize(PdfFonts.Body);
                    if (textColor != null)
                        labelText.FontColor(textColor);
                    else
                        labelText.FontColor(PdfColors.TextSecondary);

                    var amountText = row.ConstantItem(100).AlignRight().Text(DocumentText.Money(vat.Amount)).FontSize(PdfFonts.Body);
                    if (textColor != null) amountText.FontColor(textColor);
                });
            }
        }

        // Bruttosumme
        var borderColor = textColor == PdfColors.White ? PdfColors.White : PdfColors.Divider;
        sumColumn.Item().PaddingTop(textColor == PdfColors.White ? 5 : 8)
            .BorderTop(textColor == PdfColors.White ? 2 : 1)
            .BorderColor(borderColor)
            .PaddingTop(5);

        sumColumn.Item().Row(row =>
        {
            var fontSize = textColor == PdfColors.White ? PdfFonts.Subtitle : PdfFonts.SectionHeader;
            row.RelativeItem().Text(DocumentText["Bruttosumme:"]).FontSize(fontSize).FontColor(textColor ?? PdfColors.TextPrimary);
            row.ConstantItem(100).AlignRight().Text(DocumentText.Money(summary.TotalGross)).FontSize(fontSize).FontColor(textColor ?? PdfColors.TextPrimary);
        });

        // Anzahlungen (falls vorhanden)
        if (summary.DownPayments?.Any() == true)
        {
            var labelText = sumColumn.Item().PaddingTop(8).Text(DocumentText["Abgezogen:"]).FontSize(PdfFonts.Small);
            if (textColor != null)
                labelText.FontColor(textColor);
            else
                labelText.FontColor(PdfColors.TextSecondary);

            foreach (var downPayment in summary.DownPayments)
            {
                sumColumn.Item().PaddingTop(2).Row(row =>
                {
                    var dateText = downPayment.PaymentDate.HasValue
                        ? $"{downPayment.Description} ({DocumentText.Date(downPayment.PaymentDate.Value)})"
                        : downPayment.Description;

                    var descText = row.RelativeItem().Text(dateText).FontSize(PdfFonts.Small);
                    if (textColor != null)
                        descText.FontColor(textColor);
                    else
                        descText.FontColor(PdfColors.TextSecondary);

                    var amountText = row.ConstantItem(100).AlignRight().Text($"-{DocumentText.Money(downPayment.Amount)}").FontSize(PdfFonts.Small);
                    if (textColor != null)
                        amountText.FontColor(textColor);
                    else
                        amountText.FontColor(PdfColors.TextSecondary);
                });
            }

            // Zu zahlen
            sumColumn.Item().PaddingTop(8).BorderTop(2).BorderColor(borderColor).PaddingTop(5);

            sumColumn.Item().Row(row =>
            {
                var fontSize = textColor == PdfColors.White ? 13f : 12f;
                var labelStyle = row.RelativeItem().Text(DocumentText["Zu zahlen:"]).FontSize(fontSize).Bold();
                if (textColor != null) labelStyle.FontColor(textColor);

                var amountStyle = row.ConstantItem(100).AlignRight().Text(DocumentText.Money(summary.AmountDue)).FontSize(fontSize).Bold();
                if (textColor != null) amountStyle.FontColor(textColor);
            });
        }
    }

    /// <summary>
    /// Rendert den Kleinunternehmer-Hinweis.
    /// </summary>
    protected void RenderKleinunternehmerNotice(ColumnDescriptor column, bool isKleinunternehmer)
    {
        if (isKleinunternehmer)
        {
            column.Item().PaddingTop(15).Text(DocumentText["Gemäß § 19 UStG wird keine Umsatzsteuer berechnet."])
                .FontSize(PdfFonts.Small)
                .Italic()
                .FontColor(PdfColors.TextSecondary);
        }
    }

    /// <summary>
    /// Rendert den Schlusstext.
    /// </summary>
    protected void RenderClosingText(ColumnDescriptor column, string? text, bool bold = false)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            text = DocumentText["Vielen Dank für Ihr Vertrauen!"];
        }

        var textStyle = column.Item().PaddingTop(20).Text(text).FontSize(PdfFonts.Body);
        if (bold) textStyle.Bold();
    }

    /// <summary>
    /// Rendert den Standard-Footer.
    /// </summary>
    protected void RenderStandardFooter(IContainer container, Company company)
    {
        container.AlignCenter().Column(column =>
        {
            column.Item().BorderTop(1).BorderColor(PdfColors.Divider).PaddingTop(10);

            column.Item().Row(row =>
            {
                row.RelativeItem().Column(leftColumn =>
                {
                    leftColumn.Item().Text(company.OwnerFullName).FontSize(PdfFonts.Footer).FontColor(PdfColors.TextSecondary);
                    var taxLine = GetTaxIdentifierLine(company);
                    if (!string.IsNullOrWhiteSpace(taxLine))
                    {
                        leftColumn.Item().Text(taxLine).FontSize(PdfFonts.Footer).FontColor(PdfColors.TextSecondary);
                    }
                    if (!string.IsNullOrWhiteSpace(company.FooterText))
                    {
                        leftColumn.Item().Text(company.FooterText).FontSize(PdfFonts.Footer).FontColor(PdfColors.TextSecondary);
                    }
                });

                row.RelativeItem().AlignCenter().Column(centerColumn =>
                {
                    centerColumn.Item().Text(text =>
                    {
                        text.CurrentPageNumber().FontSize(PdfFonts.Footer).FontColor(PdfColors.TextSecondary);
                        text.Span(" / ").FontSize(PdfFonts.Footer).FontColor(PdfColors.TextSecondary);
                        text.TotalPages().FontSize(PdfFonts.Footer).FontColor(PdfColors.TextSecondary);
                    });
                });

                row.RelativeItem().AlignRight().Column(rightColumn =>
                {
                    if (!string.IsNullOrEmpty(company.BankName))
                    {
                        rightColumn.Item().Text(company.BankName).FontSize(PdfFonts.Footer).FontColor(PdfColors.TextSecondary);
                    }
                    if (!string.IsNullOrEmpty(company.BankAccount))
                    {
                        rightColumn.Item().Text(DocumentText["IBAN: {0}", company.BankAccount]).FontSize(PdfFonts.Footer).FontColor(PdfColors.TextSecondary);
                    }

                    foreach (var additional in company.AdditionalBankAccounts.OrderBy(a => a.SortOrder))
                    {
                        rightColumn.Item().PaddingTop(4).Text(additional.BankName).FontSize(PdfFonts.Footer).FontColor(PdfColors.TextSecondary);
                        rightColumn.Item().Text(DocumentText["IBAN: {0}", additional.Iban]).FontSize(PdfFonts.Footer).FontColor(PdfColors.TextSecondary);
                    }
                });
            });
        });
    }

    /// <summary>
    /// Rendert einen Footer ohne Bankdaten (für Angebote).
    /// </summary>
    protected void RenderFooterWithoutBank(IContainer container, Company company)
    {
        container.AlignCenter().Column(column =>
        {
            column.Item().BorderTop(1).BorderColor(PdfColors.Divider).PaddingTop(10);

            column.Item().Row(row =>
            {
                row.RelativeItem().Column(leftColumn =>
                {
                    leftColumn.Item().Text(company.OwnerFullName).FontSize(PdfFonts.Footer).FontColor(PdfColors.TextSecondary);
                    var taxLine = GetTaxIdentifierLine(company);
                    if (!string.IsNullOrWhiteSpace(taxLine))
                    {
                        leftColumn.Item().Text(taxLine).FontSize(PdfFonts.Footer).FontColor(PdfColors.TextSecondary);
                    }
                });

                row.RelativeItem().AlignCenter().Column(centerColumn =>
                {
                    centerColumn.Item().Text(text =>
                    {
                        text.CurrentPageNumber().FontSize(PdfFonts.Footer).FontColor(PdfColors.TextSecondary);
                        text.Span(" / ").FontSize(PdfFonts.Footer).FontColor(PdfColors.TextSecondary);
                        text.TotalPages().FontSize(PdfFonts.Footer).FontColor(PdfColors.TextSecondary);
                    });
                });

                row.RelativeItem().AlignRight().Column(rightColumn =>
                {
                    if (!string.IsNullOrEmpty(company.Email))
                    {
                        rightColumn.Item().Text(company.Email).FontSize(PdfFonts.Footer).FontColor(PdfColors.TextSecondary);
                    }
                    if (!string.IsNullOrEmpty(company.Phone))
                    {
                        rightColumn.Item().Text(company.Phone).FontSize(PdfFonts.Footer).FontColor(PdfColors.TextSecondary);
                    }
                    if (!string.IsNullOrEmpty(company.Website))
                    {
                        rightColumn.Item().Text(company.Website).FontSize(PdfFonts.Footer).FontColor(PdfColors.TextSecondary);
                    }
                });
            });
        });
    }

    /// <summary>
    /// Holt die Steuer-Identifikationszeile (USt-IdNr oder Steuernr).
    /// </summary>
    protected string? GetTaxIdentifierLine(Company company)
    {
        if (!string.IsNullOrWhiteSpace(company.VatId))
        {
            return DocumentText["USt-IdNr.: {0}", company.VatId];
        }

        if (!string.IsNullOrWhiteSpace(company.TaxNumber))
        {
            return DocumentText["Steuernr.: {0}", company.TaxNumber];
        }

        return null;
    }

    /// <summary>
    /// Hilfsmethode für mehrzeilige Texte.
    /// </summary>
    protected static void AppendMultilineText(TextDescriptor text, string value, float fontSize)
    {
        if (string.IsNullOrEmpty(value))
        {
            return;
        }

        var lines = value.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Length == 0 ? " " : lines[i];
            text.Line(line).FontSize(fontSize);
        }
    }
}

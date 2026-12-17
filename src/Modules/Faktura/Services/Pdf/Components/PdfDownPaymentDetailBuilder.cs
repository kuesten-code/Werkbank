using Kuestencode.Core.Localization;
using Kuestencode.Core.Models;
using Kuestencode.Faktura.Models;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace Kuestencode.Faktura.Services.Pdf.Components;

/// <summary>
/// Rendert die detaillierte Abschlags-Aufstellung (Abschlagsrechnungstabelle + Zahlungsübersicht)
/// für Rechnungen mit Abschlägen.
/// </summary>
public class PdfDownPaymentDetailBuilder
{
    private const string TextSecondaryColor = "#6B7280";
    private const string DividerColor = "#E5E7EB";

    public void Render(IContainer container, Invoice invoice, Company company)
    {
        if (!invoice.DownPayments.Any())
            return;

        var t = DocumentLocalizer.For(invoice.DocumentLanguage);
        container.Column(column =>
        {
            column.Item().Element(c => RenderAbschlagsrechnungstabelle(c, invoice, company, t));

            // Zahlungen auf Abschlagsrechnungen betreffen nur die Forderung, nicht deren Gutschrift
            if (invoice.Type == InvoiceType.Invoice && invoice.DownPayments.Any(d => d.SourceInvoice != null))
            {
                column.Item().PaddingTop(15).Element(c => RenderZahlungsuebersicht(c, invoice, company, t));
            }
        });
    }

    private static void RenderAbschlagsrechnungstabelle(IContainer container, Invoice invoice, Company company, DocumentLocalizer t)
    {
        container.Column(column =>
        {
            column.Item().Text(t["Abschlagsrechnungstabelle"]).FontSize(11).Bold();

            column.Item().PaddingTop(5).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(2);
                    columns.ConstantColumn(80);
                    columns.ConstantColumn(80);
                    columns.ConstantColumn(80);
                });

                table.Header(header =>
                {
                    header.Cell().Background(company.PdfPrimaryColor).Padding(5).Text("").FontColor("#FFFFFF").FontSize(9).Bold();
                    header.Cell().Background(company.PdfPrimaryColor).Padding(5).Text(t["Rechnungsnummer"]).FontColor("#FFFFFF").FontSize(9).Bold();
                    header.Cell().Background(company.PdfPrimaryColor).Padding(5).AlignRight().Text(t["Entgelt"]).FontColor("#FFFFFF").FontSize(9).Bold();
                    header.Cell().Background(company.PdfPrimaryColor).Padding(5).AlignRight().Text(t["MwSt."]).FontColor("#FFFFFF").FontSize(9).Bold();
                    header.Cell().Background(company.PdfPrimaryColor).Padding(5).AlignRight().Text(t["Summe"]).FontColor("#FFFFFF").FontSize(9).Bold();
                });

                var sign = invoice.DocumentSign;
                var totalNet = sign * invoice.TotalNetAfterDiscount;
                var totalVat = sign * invoice.TotalVat;
                var totalGross = sign * invoice.TotalGross;

                AddDetailRow(table, t, t["Gesamtrechnungsbetrag"], string.Empty, totalNet, totalVat, totalGross);

                var netSum = 0m;
                var vatSum = 0m;
                var grossSum = 0m;
                var index = 0;

                foreach (var downPayment in invoice.DownPayments)
                {
                    index++;
                    netSum += downPayment.NetAmount;
                    vatSum += downPayment.VatAmount;
                    grossSum += downPayment.Amount;

                    var invoiceNumber = downPayment.SourceInvoice?.InvoiceNumber ?? downPayment.Description;
                    var label = t["{0}. Abschlagsrechnung ({1} % MwSt.)", index, downPayment.VatRate.ToString("0.##", t.Culture)];
                    AddDetailRow(table, t, label, invoiceNumber, -downPayment.NetAmount, -downPayment.VatAmount, -downPayment.Amount);
                }

                table.Cell().ColumnSpan(5).PaddingTop(5).BorderTop(1).BorderColor(DividerColor);

                AddDetailRow(table, t, invoice.Type == InvoiceType.CreditNote ? t["Gutschriftbetrag"] : t["Rechnungsbetrag"], string.Empty,
                    totalNet - netSum, totalVat - vatSum, totalGross - grossSum,
                    bold: true);
            });
        });
    }

    private static void RenderZahlungsuebersicht(IContainer container, Invoice invoice, Company company, DocumentLocalizer t)
    {
        container.Column(column =>
        {
            column.Item().Text(t["Zahlungsübersicht"]).FontSize(11).Bold();

            column.Item().PaddingTop(5).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(4);
                    columns.ConstantColumn(80);
                    columns.ConstantColumn(80);
                    columns.ConstantColumn(80);
                });

                table.Header(header =>
                {
                    header.Cell().Background(company.PdfPrimaryColor).Padding(5).Text("").FontColor("#FFFFFF").FontSize(9).Bold();
                    header.Cell().Background(company.PdfPrimaryColor).Padding(5).AlignRight().Text(t["Entgelt"]).FontColor("#FFFFFF").FontSize(9).Bold();
                    header.Cell().Background(company.PdfPrimaryColor).Padding(5).AlignRight().Text(t["MwSt."]).FontColor("#FFFFFF").FontSize(9).Bold();
                    header.Cell().Background(company.PdfPrimaryColor).Padding(5).AlignRight().Text(t["Summe"]).FontColor("#FFFFFF").FontSize(9).Bold();
                });

                AddSummaryRow(table, t, t["Gesamtrechnungsbetrag"], invoice.TotalNetAfterDiscount, invoice.TotalVat, invoice.TotalGross);

                var netSum = 0m;
                var vatSum = 0m;
                var grossSum = 0m;

                foreach (var downPayment in invoice.DownPayments.Where(d => d.SourceInvoice != null))
                {
                    var sourceInvoice = downPayment.SourceInvoice!;
                    var (referenceNet, referenceGross) = (sourceInvoice.TotalNetAfterDiscount, sourceInvoice.TotalGross);

                    var paymentIndex = 0;
                    foreach (var payment in sourceInvoice.Payments.OrderBy(p => p.PaymentDate))
                    {
                        paymentIndex++;
                        var (net, vat) = DownPaymentAllocationCalculator.Split(payment.Amount, referenceNet, referenceGross);
                        netSum += net;
                        vatSum += vat;
                        grossSum += payment.Amount;

                        AddSummaryRow(table, t, t["{0}. Zahlung zu {1}", paymentIndex, sourceInvoice.InvoiceNumber], -net, -vat, -payment.Amount);
                    }
                }

                table.Cell().ColumnSpan(4).PaddingTop(5).BorderTop(1).BorderColor(DividerColor);

                AddSummaryRow(table, t, t["Verbleibender Betrag"],
                    invoice.TotalNetAfterDiscount - netSum, invoice.TotalVat - vatSum, invoice.TotalGross - grossSum,
                    bold: true);
            });
        });
    }

    private static void AddDetailRow(TableDescriptor table, DocumentLocalizer t, string label, string invoiceNumber, decimal net, decimal vat, decimal gross, bool bold = false)
    {
        var textColor = bold ? "#1A1A1A" : TextSecondaryColor;

        AddCell(table.Cell().Padding(5), label, textColor, bold);
        AddCell(table.Cell().Padding(5), invoiceNumber, textColor, bold);
        AddCell(table.Cell().Padding(5).AlignRight(), t.Money(net), textColor, bold);
        AddCell(table.Cell().Padding(5).AlignRight(), t.Money(vat), textColor, bold);
        AddCell(table.Cell().Padding(5).AlignRight(), t.Money(gross), textColor, bold);
    }

    private static void AddSummaryRow(TableDescriptor table, DocumentLocalizer t, string label, decimal net, decimal vat, decimal gross, bool bold = false)
    {
        var textColor = bold ? "#1A1A1A" : TextSecondaryColor;

        AddCell(table.Cell().Padding(5), label, textColor, bold);
        AddCell(table.Cell().Padding(5).AlignRight(), t.Money(net), textColor, bold);
        AddCell(table.Cell().Padding(5).AlignRight(), t.Money(vat), textColor, bold);
        AddCell(table.Cell().Padding(5).AlignRight(), t.Money(gross), textColor, bold);
    }

    private static void AddCell(IContainer cell, string text, string textColor, bool bold)
    {
        var span = cell.Text(text).FontSize(9).FontColor(textColor);
        if (bold) span.Bold();
    }
}

using Kuestencode.Core.Localization;
using Kuestencode.Core.Models;
using Kuestencode.Faktura.Models;
using Kuestencode.Faktura.Services.Pdf.Components;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace Kuestencode.Faktura.Services.Pdf.Components;

/// <summary>
/// Builds the payment information section with bank details and QR code.
/// </summary>
public class PdfPaymentInfoBuilder
{
    private readonly PdfQRCodeGenerator _qrCodeGenerator;
    private readonly PdfTemplateEngine _templateEngine;
    private const string TextSecondaryColor = "#6B7280";

    public PdfPaymentInfoBuilder(PdfQRCodeGenerator qrCodeGenerator, PdfTemplateEngine templateEngine)
    {
        _qrCodeGenerator = qrCodeGenerator;
        _templateEngine = templateEngine;
    }

    /// <summary>
    /// Renders the payment information section including bank details and QR code.
    /// </summary>
    public void Render(IContainer container, Invoice invoice, Company company, bool bold = false)
    {
        var t = DocumentLocalizer.For(invoice.DocumentLanguage);
        container.PaddingTop(20).Row(paymentRow =>
        {
            // Left side: Payment information
            paymentRow.RelativeItem().Column(paymentColumn =>
            {
                RenderPaymentNotice(paymentColumn, invoice, company, t, bold);
                RenderBankDetails(paymentColumn, invoice, company, t);
            });

            // Right side: QR Code
            RenderQRCode(paymentRow, invoice, company, t);
        });
    }

    private void RenderPaymentNotice(ColumnDescriptor paymentColumn, Invoice invoice, Company company, DocumentLocalizer t, bool bold)
    {
        string noticeText;

        var paymentNotice = invoice.Type == InvoiceType.CreditNote
            ? t.Choose(company.PdfCreditNotePaymentNotice, company.PdfCreditNotePaymentNoticeEn)
            : t.Choose(company.PdfPaymentNotice, company.PdfPaymentNoticeEn);

        if (!string.IsNullOrWhiteSpace(paymentNotice))
        {
            noticeText = _templateEngine.ReplacePlaceholders(paymentNotice, invoice, company);
        }
        else
        {
            noticeText = invoice.DueDate.HasValue
                ? t["Bitte überweisen Sie den Betrag bis zum {0} auf folgendes Konto:", t.Date(invoice.DueDate.Value)]
                : t["Bitte überweisen Sie den Betrag auf folgendes Konto:"];
        }

        var textStyle = paymentColumn.Item().Text(noticeText).FontSize(10);
        if (bold) textStyle.Bold();

        if (SkontoTerms.Describe(invoice) is { } skontoTerms)
        {
            var skontoStyle = paymentColumn.Item().PaddingTop(4).Text(skontoTerms).FontSize(10);
            if (bold) skontoStyle.Bold();
        }
    }

    private static void RenderBankDetails(ColumnDescriptor paymentColumn, Invoice invoice, Company company, DocumentLocalizer t)
    {
        paymentColumn.Item().PaddingTop(8).Column(bankColumn =>
        {
            bankColumn.Item().Text(t["Bankname: {0}", company.BankName]).FontSize(9);
            bankColumn.Item().Text($"IBAN: {company.BankAccount}").FontSize(9);

            if (!string.IsNullOrEmpty(company.Bic))
            {
                bankColumn.Item().Text($"BIC: {company.Bic}").FontSize(9);
            }

            var accountHolder = !string.IsNullOrWhiteSpace(company.AccountHolder)
                ? company.AccountHolder
                : company.OwnerFullName;

            bankColumn.Item().Text(t["Kontoinhaber: {0}", accountHolder]).FontSize(9);
            bankColumn.Item().PaddingTop(3).Text(t["Verwendungszweck: {0}", invoice.InvoiceNumber])
                .FontSize(9).Bold();
        });
    }

    private void RenderQRCode(RowDescriptor paymentRow, Invoice invoice, Company company, DocumentLocalizer t)
    {
        paymentRow.ConstantItem(100).AlignRight().Column(qrColumn =>
        {
            var qrCodeBytes = _qrCodeGenerator.GenerateGiroCodeQR(invoice, company);
            qrColumn.Item().Width(80).Height(80).Image(qrCodeBytes);
            qrColumn.Item().PaddingTop(3).Text(t["QR-Code für Überweisung"])
                .FontSize(7)
                .FontColor(TextSecondaryColor)
                .AlignCenter();
        });
    }
}

using Kuestencode.Core.Localization;
using Kuestencode.Core.Models;
using Kuestencode.Faktura.Models;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace Kuestencode.Faktura.Services.Pdf.Components;

/// <summary>
/// Builds the summary block (totals, VAT, discounts, down payments) for PDF invoices.
/// </summary>
public class PdfSummaryBlockBuilder
{
    private const string TextSecondaryColor = "#6B7280";
    private const string DividerColor = "#E5E7EB";

    /// <summary>
    /// Renders the summary block with standard styling (no background color).
    /// </summary>
    public void RenderStandard(IContainer container, Invoice invoice, Company company)
    {
        var t = DocumentLocalizer.For(invoice.DocumentLanguage);
        container.AlignRight().Width(250).Column(sumColumn =>
        {
            RenderNetTotal(sumColumn, t, invoice);
            RenderDiscount(sumColumn, t, invoice);
            RenderVat(sumColumn, t, invoice, company);
            RenderGrossTotal(sumColumn, t, invoice, "#1A1A1A");
            RenderAmountDue(sumColumn, t, invoice);
        });
    }

    /// <summary>
    /// Renders the summary block with border (for Strukturiert layout).
    /// </summary>
    public void RenderWithBorder(IContainer container, Invoice invoice, Company company)
    {
        var t = DocumentLocalizer.For(invoice.DocumentLanguage);
        container.AlignRight().Width(250).Border(1).BorderColor(company.PdfAccentColor).Padding(10).Column(sumColumn =>
        {
            RenderNetTotal(sumColumn, t, invoice);
            RenderDiscount(sumColumn, t, invoice);
            RenderVat(sumColumn, t, invoice, company);
            RenderGrossTotal(sumColumn, t, invoice, "#1A1A1A");
            RenderAmountDue(sumColumn, t, invoice);
        });
    }

    /// <summary>
    /// Renders the summary block with colored background (for Betont layout).
    /// </summary>
    public void RenderWithBackground(IContainer container, Invoice invoice, Company company)
    {
        var t = DocumentLocalizer.For(invoice.DocumentLanguage);
        container.AlignRight().Width(250).Background(company.PdfAccentColor).Padding(10).Column(sumColumn =>
        {
            RenderNetTotal(sumColumn, t, invoice, "#FFFFFF");
            RenderDiscount(sumColumn, t, invoice, "#FFFFFF");
            RenderVat(sumColumn, t, invoice, company, "#FFFFFF");
            RenderGrossTotal(sumColumn, t, invoice, "#FFFFFF");
            RenderAmountDue(sumColumn, t, invoice, "#FFFFFF");
        });
    }

    private static void RenderNetTotal(ColumnDescriptor sumColumn, DocumentLocalizer t, Invoice invoice, string? textColor = null)
    {
        sumColumn.Item().Row(row =>
        {
            var text = row.RelativeItem().Text(t["Nettosumme:"]).FontSize(10);
            if (textColor != null) text.FontColor(textColor);

            var amountText = row.ConstantItem(100).AlignRight().Text(t.Money(DisplayAmount(invoice, invoice.TotalNet))).FontSize(10);
            if (textColor != null) amountText.FontColor(textColor);
        });
    }

    private static decimal DisplayAmount(Invoice invoice, decimal amount) =>
        invoice.Type == InvoiceType.CreditNote ? Math.Abs(amount) : amount;

    private static void RenderDiscount(ColumnDescriptor sumColumn, DocumentLocalizer t, Invoice invoice, string? textColor = null)
    {
        if (invoice.DiscountAmount != 0)
        {
            sumColumn.Item().PaddingTop(3).Row(row =>
            {
                var discountText = invoice.DiscountType == DiscountType.Percentage
                    ? t["Rabatt ({0}%):", invoice.DiscountValue!.Value]
                    : t["Rabatt:"];

                var labelText = row.RelativeItem().Text(discountText).FontSize(10);
                if (textColor != null)
                    labelText.FontColor(textColor);
                else
                    labelText.FontColor(TextSecondaryColor);

                var amountText = row.ConstantItem(100).AlignRight().Text($"-{t.Money(DisplayAmount(invoice, invoice.DiscountAmount))}").FontSize(10);
                if (textColor != null)
                    amountText.FontColor(textColor);
                else
                    amountText.FontColor(TextSecondaryColor);
            });

            sumColumn.Item().PaddingTop(3).Row(row =>
            {
                var text = row.RelativeItem().Text(t["Zwischensumme:"]).FontSize(10);
                if (textColor != null) text.FontColor(textColor);

                var amountText = row.ConstantItem(100).AlignRight().Text(t.Money(DisplayAmount(invoice, invoice.TotalNetAfterDiscount))).FontSize(10);
                if (textColor != null) amountText.FontColor(textColor);
            });
        }
    }

    private static void RenderVat(ColumnDescriptor sumColumn, DocumentLocalizer t, Invoice invoice, Company company, string? textColor = null)
    {
        if (company.IsKleinunternehmer)
        {
            RenderVatRow(sumColumn, t, t["MwSt (0% §19 UStG):"], DisplayAmount(invoice, invoice.TotalVat), textColor);
            return;
        }

        if (invoice.IsReverseCharge)
        {
            RenderVatRow(sumColumn, t, t["MwSt (0%, §13b UStG):"], DisplayAmount(invoice, invoice.TotalVat), textColor);
            return;
        }

        var groups = invoice.VatBreakdown;
        if (groups.Count == 0)
        {
            RenderVatRow(sumColumn, t, t["MwSt (0%):"], 0, textColor);
            return;
        }

        foreach (var group in groups)
        {
            RenderVatRow(sumColumn, t, t["MwSt ({0}%):", group.Rate.ToString("0.##", t.Culture)], DisplayAmount(invoice, group.Vat), textColor);
        }
    }

    private static void RenderVatRow(ColumnDescriptor sumColumn, DocumentLocalizer t, string label, decimal amount, string? textColor)
    {
        sumColumn.Item().PaddingTop(3).Row(row =>
        {
            var labelText = row.RelativeItem().Text(label).FontSize(10);
            if (textColor != null)
                labelText.FontColor(textColor);
            else
                labelText.FontColor(TextSecondaryColor);

            var amountText = row.ConstantItem(100).AlignRight().Text(t.Money(amount)).FontSize(10);
            if (textColor != null) amountText.FontColor(textColor);
        });
    }

    private static void RenderGrossTotal(ColumnDescriptor sumColumn, DocumentLocalizer t, Invoice invoice, string textColor)
    {
        var borderColor = textColor == "#FFFFFF" ? "#FFFFFF" : DividerColor;
        sumColumn.Item().PaddingTop(textColor == "#FFFFFF" ? 5 : 8)
            .BorderTop(textColor == "#FFFFFF" ? 2 : 1)
            .BorderColor(borderColor)
            .PaddingTop(5);

        var label = invoice.Type == InvoiceType.CreditNote ? t["Gutschriftbetrag:"] : t["Bruttosumme:"];

        sumColumn.Item().Row(row =>
        {
            row.RelativeItem().Text(label).FontSize(textColor == "#FFFFFF" ? 12 : 11).FontColor(textColor);
            row.ConstantItem(100).AlignRight().Text(t.Money(DisplayAmount(invoice, invoice.TotalGross))).FontSize(textColor == "#FFFFFF" ? 12 : 11).FontColor(textColor);
        });
    }

    // Aufschlüsselung je Abschlag siehe Abschlagsrechnungstabelle/Zahlungsübersicht (PdfDownPaymentDetailBuilder).
    // Skonto erscheint hier nur bei Gutschriften — bei Rechnungen ist es ein Angebot im Zahlungshinweis.
    private static void RenderAmountDue(ColumnDescriptor sumColumn, DocumentLocalizer t, Invoice invoice, string? textColor = null)
    {
        var deductsSkonto = invoice.DocumentAmount != invoice.AmountDue;
        if (invoice.TotalDownPayments == 0 && !deductsSkonto)
            return;

        if (deductsSkonto)
        {
            sumColumn.Item().PaddingTop(8).Row(row =>
            {
                var labelText = row.RelativeItem().Text(t["Bereits gewährtes Skonto:"]).FontSize(10).FontColor(textColor ?? TextSecondaryColor);
                var amountText = row.ConstantItem(100).AlignRight().Text($"-{t.Money(DisplayAmount(invoice, invoice.GrantedSkonto))}").FontSize(10);
                if (textColor != null) amountText.FontColor(textColor);
            });
        }

        var borderColor = textColor == "#FFFFFF" ? "#FFFFFF" : DividerColor;
        sumColumn.Item().PaddingTop(8).BorderTop(2).BorderColor(borderColor).PaddingTop(5);

        sumColumn.Item().Row(row =>
        {
            var label = invoice.Type == InvoiceType.CreditNote ? t["Zu erstatten:"] : t["Zu zahlen:"];
            var labelStyle = row.RelativeItem().Text(label).FontSize(textColor == "#FFFFFF" ? 13 : 12).Bold();
            if (textColor != null) labelStyle.FontColor(textColor);

            var amountStyle = row.ConstantItem(100).AlignRight().Text(t.Money(DisplayAmount(invoice, invoice.DocumentAmount))).FontSize(textColor == "#FFFFFF" ? 13 : 12).Bold();
            if (textColor != null) amountStyle.FontColor(textColor);
        });
    }
}

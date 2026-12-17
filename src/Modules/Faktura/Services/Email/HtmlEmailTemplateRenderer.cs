using Kuestencode.Core.Services;
using Kuestencode.Core.Localization;
using Kuestencode.Core.Models;
using Kuestencode.Faktura.Models;

namespace Kuestencode.Faktura.Services.Email;

/// <summary>
/// Rendert den Rechnungs-Inhalt für Emails (Details-Tabelle, Bankverbindung).
/// Layout/Farben/Anrede/Grußformel kommen zentral vom Host-EmailEngine.
/// </summary>
public class HtmlEmailTemplateRenderer : IEmailTemplateRenderer
{
    public string RenderContentHtml(Invoice invoice, Company company)
    {
        static string E(string? value) => EmailTemplateRenderer.Html(value);
        var t = DocumentLocalizer.For(invoice.DocumentLanguage);
        var number = E(invoice.InvoiceNumber);
        var (formattedTotal, formattedDate, formattedDueDate) = FormatKeyFigures(invoice, t);

        return $"""
            <p>{t["anbei erhalten Sie die Rechnung {0}.", $"<strong>{number}</strong>"]}</p>
            <table style="width:100%; border-collapse:collapse; background-color:white; padding:15px; margin:15px 0;">
                <tr><td><strong>{t["Rechnungsbetrag:"]}</strong></td><td><strong>{formattedTotal}</strong></td></tr>
                {(invoice.DiscountAmount != 0 ? $"""<tr><td colspan="2" style="font-size:12px; color:#666;"><em>{t["inkl. Rabatt: {0}", DiscountText(invoice, t)]}</em></td></tr>""" : "")}
                <tr><td><strong>{t["Rechnungsnummer:"]}</strong></td><td>{number}</td></tr>
                <tr><td><strong>{t["Rechnungsdatum:"]}</strong></td><td>{formattedDate}</td></tr>
                <tr><td><strong>{t["Fällig am:"]}</strong></td><td>{formattedDueDate}</td></tr>
                {(SkontoTerms.Describe(invoice) is { } skontoTerms ? $"""<tr><td><strong>{t["Skonto:"]}</strong></td><td>{E(skontoTerms)}</td></tr>""" : "")}
            </table>
            <table style="width:100%; border-collapse:collapse; background-color:white; border:1px solid #ddd; padding:15px; margin:15px 0;">
                <tr><td colspan="2"><strong>{t["Bankverbindung"]}</strong></td></tr>
                <tr><td><strong>{t["Kontoinhaber:"]}</strong></td><td>{E(company.AccountHolder ?? company.OwnerFullName)}</td></tr>
                <tr><td><strong>{t["Bank:"]}</strong></td><td>{E(company.BankName)}</td></tr>
                <tr><td><strong>IBAN:</strong></td><td>{E(company.BankAccount)}</td></tr>
                {(!string.IsNullOrWhiteSpace(company.Bic) ? $"""<tr><td><strong>BIC:</strong></td><td>{E(company.Bic)}</td></tr>""" : "")}
                <tr><td><strong>{t["Verwendungszweck:"]}</strong></td><td>{number}</td></tr>
            </table>
            <p>{t["Die Rechnung finden Sie im Anhang dieser E-Mail als PDF-Datei."]}</p>
            """;
    }

    public string RenderContentText(Invoice invoice, Company company)
    {
        var t = DocumentLocalizer.For(invoice.DocumentLanguage);
        var (formattedTotal, formattedDate, formattedDueDate) = FormatKeyFigures(invoice, t);
        var detailsHeader = t["RECHNUNGSDETAILS:"];
        var bankHeader = t["BANKVERBINDUNG:"];

        var lines = new List<string>
        {
            t["anbei erhalten Sie die Rechnung {0}.", invoice.InvoiceNumber],
            string.Empty,
            detailsHeader,
            new string('-', detailsHeader.Length),
            Row(t["Rechnungsbetrag:"], formattedTotal)
        };
        if (invoice.DiscountAmount != 0)
        {
            lines.Add($"  ({t["inkl. Rabatt: {0}", DiscountText(invoice, t)]})");
        }
        lines.Add(Row(t["Rechnungsnummer:"], invoice.InvoiceNumber));
        lines.Add(Row(t["Rechnungsdatum:"], formattedDate));
        lines.Add(Row(t["Fällig am:"], formattedDueDate));
        if (SkontoTerms.Describe(invoice) is { } skontoTerms)
        {
            lines.Add(Row(t["Skonto:"], skontoTerms));
        }
        lines.AddRange([string.Empty, bankHeader, new string('-', bankHeader.Length)]);
        lines.Add(Row(t["Kontoinhaber:"], company.AccountHolder ?? company.OwnerFullName));
        lines.Add(Row(t["Bank:"], company.BankName));
        lines.Add(Row("IBAN:", company.BankAccount));
        if (!string.IsNullOrWhiteSpace(company.Bic))
        {
            lines.Add(Row("BIC:", company.Bic));
        }
        lines.Add(Row(t["Verwendungszweck:"], invoice.InvoiceNumber));
        lines.AddRange([string.Empty, t["Die Rechnung finden Sie im Anhang dieser E-Mail als PDF-Datei."]]);
        return string.Join("\n", lines);
    }

    // Wertespalte im Klartext bündig, auch wenn die englischen Bezeichnungen anders lang sind
    private static string Row(string label, string? value) => $"{label.PadRight(16)} {value}";

    private static (string Total, string Date, string DueDate) FormatKeyFigures(Invoice invoice, DocumentLocalizer t) => (
        t.Money(invoice.DocumentAmount),
        t.Date(invoice.InvoiceDate),
        invoice.DueDate.HasValue ? t.Date(invoice.DueDate.Value) : t["Sofort fällig"]);

    private static string DiscountText(Invoice invoice, DocumentLocalizer t) =>
        invoice.DiscountType == DiscountType.Percentage
            ? $"{invoice.DiscountValue?.ToString(t.Culture)}%"
            : t.Money(Math.Abs(invoice.DiscountAmount));

    public string? ResolveGreeting(Invoice invoice, string? customMessage)
    {
        if (!string.IsNullOrWhiteSpace(customMessage))
        {
            return customMessage;
        }

        if (!string.IsNullOrWhiteSpace(invoice.Customer?.Salutation))
        {
            return invoice.Customer.Salutation;
        }

        return null;
    }
}

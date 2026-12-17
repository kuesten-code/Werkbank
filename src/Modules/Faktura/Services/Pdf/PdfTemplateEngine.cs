using Kuestencode.Core.Localization;
using Kuestencode.Core.Models;
using Kuestencode.Faktura.Models;

namespace Kuestencode.Faktura.Services.Pdf;

/// <summary>
/// Handles replacement of placeholders in PDF template texts.
/// </summary>
public class PdfTemplateEngine
{
    /// <summary>
    /// Replaces placeholders in template text with actual invoice and company data.
    /// </summary>
    /// <param name="text">Template text containing placeholders</param>
    /// <param name="invoice">Invoice data</param>
    /// <param name="company">Company data</param>
    /// <returns>Text with replaced placeholders</returns>
    public string ReplacePlaceholders(string text, Invoice invoice, Company company)
    {
        if (string.IsNullOrWhiteSpace(text))
            return text;

        var firmenname = !string.IsNullOrEmpty(company.BusinessName)
            ? company.BusinessName
            : company.OwnerFullName;
        var t = DocumentLocalizer.For(invoice.DocumentLanguage);

        return text
            .Replace("{{Firmenname}}", firmenname)
            .Replace("{{Rechnungsnummer}}", invoice.InvoiceNumber)
            .Replace("{{Rechnungsdatum}}", t.Date(invoice.InvoiceDate))
            .Replace("{{Faelligkeitsdatum}}", invoice.DueDate.HasValue ? t.Date(invoice.DueDate.Value) : "")
            .Replace("{{Rechnungsbetrag}}", t.Money(invoice.TotalGross))
            .Replace("{{Kundenname}}", invoice.Customer?.Name ?? "");
    }
}

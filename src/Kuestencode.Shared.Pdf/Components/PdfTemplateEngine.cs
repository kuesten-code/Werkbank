using Kuestencode.Core.Localization;
using Kuestencode.Core.Models;
using Kuestencode.Shared.Pdf.Core;

// Note: PdfDocumentInfo is used instead of DocumentMetadata to avoid conflict with QuestPDF.Infrastructure.DocumentMetadata

namespace Kuestencode.Shared.Pdf.Components;

/// <summary>
/// Ersetzt Platzhalter in Template-Texten mit tatsächlichen Daten.
/// </summary>
public class PdfTemplateEngine
{
    /// <summary>
    /// Ersetzt Platzhalter für Rechnungen.
    /// </summary>
    /// <param name="text">Template-Text mit Platzhaltern</param>
    /// <param name="metadata">Dokumentmetadaten</param>
    /// <param name="summary">Zusammenfassung der Beträge</param>
    /// <param name="company">Firmenstammdaten</param>
    /// <param name="customer">Kundendaten</param>
    /// <returns>Text mit ersetzten Platzhaltern</returns>
    public string ReplacePlaceholders(
        string text,
        PdfDocumentInfo metadata,
        DocumentSummary summary,
        Company company,
        Customer customer)
    {
        if (string.IsNullOrWhiteSpace(text))
            return text;

        var firmenname = !string.IsNullOrEmpty(company.BusinessName)
            ? company.BusinessName
            : company.OwnerFullName;
        var t = DocumentLocalizer.For(customer.DocumentLanguage);
        var documentDate = t.Date(metadata.DocumentDate);
        var dueDate = metadata.DueDate.HasValue ? t.Date(metadata.DueDate.Value) : "";

        return text
            // Firmendaten
            .Replace("{{Firmenname}}", firmenname)

            // Kundendaten
            .Replace("{{Kundenname}}", customer.Name)

            // Dokumentdaten
            .Replace("{{Dokumentnummer}}", metadata.DocumentNumber)
            .Replace("{{Dokumentdatum}}", documentDate)
            .Replace("{{Gueltigkeitsdatum}}", dueDate)
            .Replace("{{Faelligkeitsdatum}}", dueDate)

            // Rechnungsspezifisch (für Abwärtskompatibilität)
            .Replace("{{Rechnungsnummer}}", metadata.DocumentNumber)
            .Replace("{{Rechnungsdatum}}", documentDate)
            .Replace("{{Rechnungsbetrag}}", t.Money(summary.TotalGross))

            // Angebotsspezifisch
            .Replace("{{Angebotsnummer}}", metadata.DocumentNumber)
            .Replace("{{Angebotsdatum}}", documentDate)
            .Replace("{{Angebotsbetrag}}", t.Money(summary.TotalGross))

            // Beträge
            .Replace("{{Bruttosumme}}", t.Money(summary.TotalGross))
            .Replace("{{Nettosumme}}", t.Money(summary.TotalNet))
            .Replace("{{ZuZahlen}}", t.Money(summary.AmountDue));
    }

    /// <summary>
    /// Ersetzt einfache Platzhalter nur mit Firmendaten.
    /// </summary>
    public string ReplaceCompanyPlaceholders(string text, Company company)
    {
        if (string.IsNullOrWhiteSpace(text))
            return text;

        var firmenname = !string.IsNullOrEmpty(company.BusinessName)
            ? company.BusinessName
            : company.OwnerFullName;

        return text.Replace("{{Firmenname}}", firmenname);
    }
}

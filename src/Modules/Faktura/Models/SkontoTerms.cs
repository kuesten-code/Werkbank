using Kuestencode.Core.Localization;

namespace Kuestencode.Faktura.Models;

/// <summary>
/// Formuliert das Skonto-Angebot einer Rechnung einheitlich für PDF, E-Mail und Oberfläche – in der Belegsprache des Kunden.
/// </summary>
public static class SkontoTerms
{
    public static string? Describe(Invoice invoice)
    {
        if (invoice.Type == InvoiceType.CreditNote || invoice.SkontoAmount == 0 || !invoice.SkontoDeadline.HasValue)
            return null;

        var t = DocumentLocalizer.For(invoice.DocumentLanguage);
        var deadline = t.Date(invoice.SkontoDeadline.Value);
        var skontoAmount = t.Money(invoice.SkontoAmount);
        var amountDue = t.Money(invoice.AmountDueWithSkonto);

        return invoice.SkontoType == DiscountType.Percentage
            ? t["Bei Zahlung bis zum {0} gewähren wir {1} % Skonto ({2}). Zahlbetrag dann: {3}",
                deadline, invoice.SkontoValue!.Value.ToString("0.##", t.Culture), skontoAmount, amountDue]
            : t["Bei Zahlung bis zum {0} gewähren wir {1} Skonto. Zahlbetrag dann: {2}", deadline, skontoAmount, amountDue];
    }
}

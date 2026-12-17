using Kuestencode.Core.Enums;
using Kuestencode.Core.Localization;
using Kuestencode.Core.Models;
using Kuestencode.Core.Services;
using Kuestencode.Werkbank.Offerte.Domain.Entities;

namespace Kuestencode.Werkbank.Offerte.Services.Email;

/// <summary>
/// Rendert den Angebots-Inhalt für Emails (Details-Tabelle).
/// Layout/Farben/Anrede/Grußformel kommen zentral vom Host-EmailEngine.
/// </summary>
public class OfferteEmailTemplateRenderer : IOfferteEmailTemplateRenderer
{
    public string RenderContentHtml(Angebot angebot, DocumentLanguage language)
    {
        var t = DocumentLocalizer.For(language);
        var number = EmailTemplateRenderer.Html(angebot.Angebotsnummer);

        return $"""
            <p>{t["anbei erhalten Sie unser Angebot {0}.", $"<strong>{number}</strong>"]}</p>
            <table style="width:100%; border-collapse:collapse; background-color:white; padding:15px; margin:15px 0;">
                <tr><td><strong>{t["Angebotsbetrag:"]}</strong></td><td><strong>{t.Money(angebot.Bruttosumme)}</strong></td></tr>
                <tr><td><strong>{t["Angebotsnummer:"]}</strong></td><td>{number}</td></tr>
                <tr><td><strong>{t["Angebotsdatum:"]}</strong></td><td>{t.Date(angebot.Erstelldatum)}</td></tr>
                <tr><td><strong>{t["Gültig bis:"]}</strong></td><td>{t.Date(angebot.GueltigBis)}</td></tr>
            </table>
            <p>{t["Das Angebot finden Sie im Anhang dieser E-Mail als PDF-Datei."]}</p>
            <p>{t["Bei Fragen stehen wir Ihnen gerne zur Verfügung."]}</p>
            """;
    }

    public string RenderContentText(Angebot angebot, DocumentLanguage language)
    {
        var t = DocumentLocalizer.For(language);
        var header = t["ANGEBOTSDETAILS:"];

        return string.Join("\n",
            t["anbei erhalten Sie unser Angebot {0}.", angebot.Angebotsnummer],
            string.Empty,
            header,
            new string('-', header.Length),
            Row(t["Angebotsbetrag:"], t.Money(angebot.Bruttosumme)),
            Row(t["Angebotsnummer:"], angebot.Angebotsnummer),
            Row(t["Angebotsdatum:"], t.Date(angebot.Erstelldatum)),
            Row(t["Gültig bis:"], t.Date(angebot.GueltigBis)),
            string.Empty,
            t["Das Angebot finden Sie im Anhang dieser E-Mail als PDF-Datei."],
            string.Empty,
            t["Bei Fragen stehen wir Ihnen gerne zur Verfügung."]);
    }

    // Wertespalte im Klartext bündig, auch wenn die englischen Bezeichnungen anders lang sind
    private static string Row(string label, string value) => $"{label.PadRight(17)} {value}";

    public string? ResolveGreeting(Customer kunde, string? customMessage)
    {
        if (!string.IsNullOrWhiteSpace(customMessage))
        {
            return customMessage;
        }

        if (!string.IsNullOrWhiteSpace(kunde.Salutation))
        {
            return kunde.Salutation;
        }

        return null;
    }
}

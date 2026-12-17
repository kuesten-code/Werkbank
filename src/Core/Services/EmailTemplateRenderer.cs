using Kuestencode.Core.Enums;
using Kuestencode.Core.Localization;
using Kuestencode.Core.Models;

namespace Kuestencode.Core.Services;

/// <summary>
/// Wickelt Email-Inhalt in eines von drei firmenweiten Layouts (Farben/Header/Footer/Anrede/
/// Grußformel/Signatur aus <see cref="Company"/>, Auswahl über <see cref="Company.EmailLayout"/>).
/// Einzige Quelle für dieses Layout — wird sowohl vom tatsächlichen Versand (Host-EmailEngine)
/// als auch von den Live-Vorschau-Komponenten genutzt, damit beide garantiert gleich aussehen.
/// </summary>
public static class EmailTemplateRenderer
{
    public static string WrapHtml(Company company, string contentHtml, string? greeting, bool includeClosing, DocumentLanguage language)
    {
        var t = DocumentLocalizer.For(language);
        var greetingText = Html(ReplaceFirmenname(ResolveGreeting(company, greeting, t), company));
        var closingText = includeClosing
            ? Html(ReplaceFirmenname(ResolveClosing(company, t), company))
            : string.Empty;
        var signatureText = Html(ReplaceFirmenname(company.EmailSignature ?? company.DisplayName, company));

        var template = company.EmailLayout switch
        {
            EmailLayout.Strukturiert => StrukturiertTemplate,
            EmailLayout.Betont => BetontTemplate,
            _ => KlarTemplate
        };

        return template
            .Replace("{{LANGUAGE}}", t.HtmlLanguage)
            .Replace("{{PRIMARY_COLOR}}", Html(company.EmailPrimaryColor))
            .Replace("{{ACCENT_COLOR}}", Html(company.EmailAccentColor))
            .Replace("{{COMPANY_NAME}}", Html(company.DisplayName))
            .Replace("{{GREETING}}", greetingText)
            .Replace("{{CONTENT}}", contentHtml)
            .Replace("{{CLOSING}}", closingText)
            .Replace("{{SIGNATURE}}", signatureText)
            .Replace("{{COMPANY_ADDRESS}}", Html(company.GetFormattedAddress()))
            .Replace("{{COMPANY_CONTACT}}", Html(string.Join(" · ", ContactLines(company, t))))
            .Replace("{{COMPANY_TAX_INFO}}", Html(string.Join(" · ", TaxLines(company, t))));
    }

    /// <summary>
    /// Firmen- und Anrede-Texte sind Nutzereingaben: erst kodieren, dann Zeilenumbrüche in &lt;br&gt; wandeln,
    /// damit eingetipptes Markup im Mailclient des Empfängers nicht als HTML ausgeführt wird.
    /// Nur die für HTML relevanten Zeichen werden ersetzt; Umlaute bleiben lesbar statt als &amp;#228; im Mailquelltext.
    /// </summary>
    public static string Html(string? text) => (text ?? string.Empty)
        .Replace("&", "&amp;")
        .Replace("<", "&lt;")
        .Replace(">", "&gt;")
        .Replace("\"", "&quot;")
        .Replace("'", "&#39;")
        .Replace("\n", "<br>");

    public static string WrapText(Company company, string contentText, string? greeting, bool includeClosing, DocumentLanguage language)
    {
        var t = DocumentLocalizer.For(language);

        var sb = new System.Text.StringBuilder();
        sb.AppendLine(ReplaceFirmenname(ResolveGreeting(company, greeting, t), company));
        sb.AppendLine();
        sb.AppendLine(contentText);

        if (includeClosing)
        {
            sb.AppendLine();
            sb.AppendLine(ReplaceFirmenname(ResolveClosing(company, t), company));
        }

        sb.AppendLine();
        sb.AppendLine(ReplaceFirmenname(company.EmailSignature ?? company.DisplayName, company));
        sb.AppendLine();
        sb.AppendLine("--");
        sb.AppendLine(company.DisplayName);
        sb.AppendLine(company.GetFormattedAddress());
        foreach (var line in ContactLines(company, t).Concat(TaxLines(company, t)))
        {
            sb.AppendLine(line);
        }

        return sb.ToString().Trim();
    }

    private static string ResolveGreeting(Company company, string? greeting, DocumentLocalizer t) =>
        greeting ?? t.Choose(company.EmailGreeting, company.EmailGreetingEn) ?? t["Sehr geehrte Damen und Herren,"];

    private static string ResolveClosing(Company company, DocumentLocalizer t) =>
        t.Choose(company.EmailClosing, company.EmailClosingEn) ?? t["Mit freundlichen Grüßen"];

    /// <summary>
    /// Ersetzt den Firmenname-Platzhalter in Anrede/Grußformel/Signatur-Texten — dieser Token
    /// stammt aus der alten, modulspezifischen Template-Syntax und kann noch in bestehenden
    /// Firmeneinstellungen gespeichert sein.
    /// </summary>
    private static string ReplaceFirmenname(string text, Company company) =>
        text.Replace("{{Firmenname}}", company.DisplayName);

    private static IEnumerable<string> ContactLines(Company company, DocumentLocalizer t)
    {
        if (!string.IsNullOrWhiteSpace(company.Phone)) yield return t["Tel: {0}", company.Phone];
        if (!string.IsNullOrWhiteSpace(company.Email)) yield return t["E-Mail: {0}", company.Email];
        if (!string.IsNullOrWhiteSpace(company.Website)) yield return t["Web: {0}", company.Website];
    }

    private static IEnumerable<string> TaxLines(Company company, DocumentLocalizer t)
    {
        if (!string.IsNullOrWhiteSpace(company.TaxNumber)) yield return t["Steuernummer: {0}", company.TaxNumber];
        if (!string.IsNullOrWhiteSpace(company.VatId)) yield return t["USt-IdNr: {0}", company.VatId];
    }

    // Alle drei Templates nutzen inline Styles statt eines <style>-Blocks — viele Email-Clients
    // (v.a. Outlook) entfernen <style>-Blöcke, inline Styles funktionieren überall zuverlässig.

    private const string KlarTemplate = """
        <!DOCTYPE html>
        <html lang="{{LANGUAGE}}">
        <body style="font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Arial, sans-serif; line-height: 1.6; color: #1a1a1a; margin: 0; padding: 0;">
            <div style="max-width: 560px; margin: 0 auto; padding: 20px;">
                <h1 style="color: {{PRIMARY_COLOR}}; font-size: 22px; margin: 0 0 20px 0; font-weight: 600;">{{COMPANY_NAME}}</h1>

                <p style="white-space: pre-line; margin: 0 0 20px 0;">{{GREETING}}</p>

                {{CONTENT}}

                <p style="white-space: pre-line; margin: 20px 0 0 0;">{{CLOSING}}</p>
                <p style="white-space: pre-line; margin: 8px 0 0 0;">{{SIGNATURE}}</p>

                <div style="margin-top: 30px; padding-top: 15px; border-top: 1px solid #e5e7eb; color: #666; font-size: 12px;">
                    <p style="margin: 0 0 4px 0;"><strong>{{COMPANY_NAME}}</strong></p>
                    <p style="margin: 0 0 4px 0;">{{COMPANY_ADDRESS}}</p>
                    <p style="margin: 0 0 4px 0;">{{COMPANY_CONTACT}}</p>
                    <p style="margin: 0;">{{COMPANY_TAX_INFO}}</p>
                </div>
            </div>
        </body>
        </html>
        """;

    private const string StrukturiertTemplate = """
        <!DOCTYPE html>
        <html lang="{{LANGUAGE}}">
        <body style="font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Arial, sans-serif; line-height: 1.6; color: #1a1a1a; margin: 0; padding: 0;">
            <div style="max-width: 560px; margin: 0 auto; padding: 20px;">
                <h1 style="color: {{PRIMARY_COLOR}}; font-size: 22px; margin: 0 0 20px 0; font-weight: 600;">{{COMPANY_NAME}}</h1>

                <p style="white-space: pre-line; margin: 0 0 20px 0;">{{GREETING}}</p>

                <div style="border: 1px solid #e5e7eb; border-radius: 6px; padding: 18px; margin: 20px 0;">
                    {{CONTENT}}
                </div>

                <p style="white-space: pre-line; margin: 20px 0 0 0;">{{CLOSING}}</p>
                <p style="white-space: pre-line; margin: 8px 0 0 0;">{{SIGNATURE}}</p>

                <div style="margin-top: 30px; padding-top: 15px; border-top: 2px solid {{ACCENT_COLOR}}; color: #666; font-size: 12px;">
                    <p style="margin: 0 0 4px 0;"><strong>{{COMPANY_NAME}}</strong></p>
                    <p style="margin: 0 0 4px 0;">{{COMPANY_ADDRESS}}</p>
                    <p style="margin: 0 0 4px 0;">{{COMPANY_CONTACT}}</p>
                    <p style="margin: 0;">{{COMPANY_TAX_INFO}}</p>
                </div>
            </div>
        </body>
        </html>
        """;

    private const string BetontTemplate = """
        <!DOCTYPE html>
        <html lang="{{LANGUAGE}}">
        <body style="font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Arial, sans-serif; line-height: 1.6; color: #1a1a1a; margin: 0; padding: 0;">
            <div style="max-width: 560px; margin: 0 auto;">
                <div style="background-color: {{PRIMARY_COLOR}}; color: #ffffff; padding: 24px 20px;">
                    <h1 style="margin: 0; font-size: 22px; font-weight: 600; color: #ffffff;">{{COMPANY_NAME}}</h1>
                </div>

                <div style="padding: 24px 20px;">
                    <p style="white-space: pre-line; margin: 0 0 20px 0;">{{GREETING}}</p>

                    <div style="background-color: #f9fafb; border-left: 4px solid {{ACCENT_COLOR}}; padding: 16px 18px; margin: 20px 0;">
                        {{CONTENT}}
                    </div>

                    <p style="white-space: pre-line; margin: 20px 0 0 0;">{{CLOSING}}</p>
                    <p style="white-space: pre-line; margin: 8px 0 0 0;">{{SIGNATURE}}</p>

                    <div style="margin-top: 30px; padding-top: 15px; border-top: 1px solid {{ACCENT_COLOR}}; color: #666; font-size: 12px;">
                        <p style="margin: 0 0 4px 0;"><strong>{{COMPANY_NAME}}</strong></p>
                        <p style="margin: 0 0 4px 0;">{{COMPANY_ADDRESS}}</p>
                        <p style="margin: 0 0 4px 0;">{{COMPANY_CONTACT}}</p>
                        <p style="margin: 0;">{{COMPANY_TAX_INFO}}</p>
                    </div>
                </div>
            </div>
        </body>
        </html>
        """;
}

using System.Globalization;
using System.Resources;
using Kuestencode.Core.Enums;

namespace Kuestencode.Core.Localization;

/// <summary>
/// Übersetzt Belegtexte (PDF, E-Mail) in die Sprache des Empfängers. Die Sprache kommt vom Kunden,
/// nicht aus der Oberfläche: Wer auf Englisch arbeitet, schreibt deutschen Kunden trotzdem auf Deutsch.
/// Wie in der Oberfläche ist der deutsche Text der Schlüssel; fehlt eine Übersetzung, bleibt er deutsch.
/// </summary>
public sealed class DocumentLocalizer
{
    private static readonly ResourceManager Resources = new(typeof(DocumentLocalizer));

    public static DocumentLocalizer German { get; } = new(DocumentLanguage.German, "de-DE");

    // en-IE: Englisch mit Euro-Betragsformat und Tag vor Monat ("€1,234.56", "31/12/2026"),
    // weil Belege deutscher Unternehmen immer in Euro ausgestellt werden.
    public static DocumentLocalizer English { get; } = new(DocumentLanguage.English, "en-IE");

    private DocumentLocalizer(DocumentLanguage language, string cultureName)
    {
        Language = language;
        Culture = CultureInfo.ReadOnly(new CultureInfo(cultureName));
    }

    public static DocumentLocalizer For(DocumentLanguage language) =>
        language == DocumentLanguage.English ? English : German;

    public DocumentLanguage Language { get; }

    public CultureInfo Culture { get; }

    /// <summary>Wert für das lang-Attribut von HTML-Dokumenten.</summary>
    public string HtmlLanguage => Culture.TwoLetterISOLanguageName;

    public string this[string german] => Resources.GetString(german, Culture) ?? german;

    public string this[string german, params object[] arguments] => string.Format(Culture, this[german], arguments);

    public string Date(DateTime date) => date.ToString("d", Culture);

    public string Money(decimal amount) => amount.ToString("C2", Culture);

    /// <summary>
    /// Wählt zwischen der deutschen und der englischen Fassung eines frei einstellbaren Textes.
    /// </summary>
    public string? Choose(string? german, string? english) =>
        Language == DocumentLanguage.English ? english : german;
}

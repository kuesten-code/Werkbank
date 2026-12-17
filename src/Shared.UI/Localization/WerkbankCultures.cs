using System.Globalization;

namespace Kuestencode.Shared.UI.Localization;

public static class WerkbankCultures
{
    public static readonly CultureInfo German = CultureInfo.ReadOnly(new CultureInfo("de-DE"));

    /// <summary>
    /// Englische Texte und Monatsnamen, aber Zahlen-, Währungs- und Datumsformat wie in Deutschland:
    /// Beträge sind immer Euro, und viele Seiten formatieren ohnehin explizit mit de-DE.
    /// </summary>
    public static readonly CultureInfo English = CreateEnglish();

    public static readonly IReadOnlyList<CultureInfo> Supported = [German, English];

    public static CultureInfo? Find(string? name) =>
        Supported.FirstOrDefault(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));

    private static CultureInfo CreateEnglish()
    {
        var english = new CultureInfo("en-DE");
        english.NumberFormat = (NumberFormatInfo)German.NumberFormat.Clone();
        english.DateTimeFormat.ShortDatePattern = German.DateTimeFormat.ShortDatePattern;
        english.DateTimeFormat.DateSeparator = German.DateTimeFormat.DateSeparator;
        return CultureInfo.ReadOnly(english);
    }
}

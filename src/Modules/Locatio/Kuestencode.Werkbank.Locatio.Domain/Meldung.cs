using System.Globalization;

namespace Kuestencode.Werkbank.Locatio.Domain;

/// <summary>
/// Text für die Oberfläche: Der deutsche Text ist zugleich Übersetzungsschlüssel (Strings.en.resx);
/// die Argumente setzt erst die Oberfläche in der Sprache des Benutzers ein.
/// </summary>
public sealed record Meldung(string Text, params object[] Argumente)
{
    private static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    public override string ToString() => string.Format(De, Text, Argumente);
}

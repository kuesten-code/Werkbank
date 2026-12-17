using Kuestencode.Werkbank.Locatio.Domain;
using Microsoft.Extensions.Localization;

namespace Kuestencode.Werkbank.Locatio.Shared;

public static class MeldungUebersetzung
{
    public static string Uebersetze(this IStringLocalizer l, Meldung meldung) => l[meldung.Text, meldung.Argumente];

    /// <summary>Fremde InvalidOperationExceptions (z. B. aus EF Core) haben keinen Schlüssel und bleiben, wie sie sind.</summary>
    public static string Uebersetze(this IStringLocalizer l, InvalidOperationException fehler) =>
        fehler is Validierungsfehler validierung ? l.Uebersetze(validierung.Meldung) : fehler.Message;
}

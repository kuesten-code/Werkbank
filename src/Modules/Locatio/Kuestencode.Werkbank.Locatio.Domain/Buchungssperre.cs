using Kuestencode.Werkbank.Locatio.Domain.Entities;

namespace Kuestencode.Werkbank.Locatio.Domain;

/// <summary>
/// Ab dem Verkaufsdatum dürfen keine Buchungen mehr entstehen, für Fremdeigentum keine Kosten oder AfA.
/// </summary>
public static class Buchungssperre
{
    public static void Pruefe(Mieteinheit einheit, DateOnly datum)
    {
        if (einheit.IstFremdeigentum)
            throw new InvalidOperationException(
                $"Einheit {einheit.Bezeichnung} ist Fremdeigentum, Buchungen sind nicht möglich.");

        PruefeEingang(einheit, datum);
    }

    /// <summary>
    /// Mieteingänge und NK-Abrechnungen sind auch bei Fremdeigentum erlaubt: Dort zahlt der Eigentümer
    /// seine Nebenkosten durchlaufend über uns.
    /// </summary>
    public static void PruefeEingang(Mieteinheit einheit, DateOnly datum)
    {
        if (einheit.GesperrtAb is { } gesperrtAb && datum >= gesperrtAb)
            throw new InvalidOperationException(
                $"Einheit {einheit.Bezeichnung} ist seit {gesperrtAb:dd.MM.yyyy} veräußert, Buchungen ab diesem Datum sind gesperrt.");
    }

    public static void Pruefe(Gebaeude gebaeude, DateOnly datum)
    {
        if (gebaeude.VerkaufsDatum is { } verkauf && datum >= verkauf)
            throw new InvalidOperationException(
                $"Gebäude {gebaeude.Name} ist seit {verkauf:dd.MM.yyyy} veräußert, Buchungen ab diesem Datum sind gesperrt.");
    }
}

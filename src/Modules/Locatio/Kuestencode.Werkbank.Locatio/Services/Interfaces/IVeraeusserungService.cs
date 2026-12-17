using Kuestencode.Werkbank.Locatio.Domain;
using Kuestencode.Werkbank.Locatio.Domain.Dtos;

namespace Kuestencode.Werkbank.Locatio.Services;

/// <summary>
/// Veräußerung in zwei Schritten: <c>Pruefe…</c> liefert die Warnungen zur Bestätigung,
/// <c>Veraeussere…</c> führt den Verkauf aus und liefert dieselben Warnungen als Protokoll.
/// </summary>
public interface IVeraeusserungService
{
    Task<List<Meldung>> PruefeEinheitAsync(Guid einheitId, DateOnly datum);
    Task<List<Meldung>> VeraeussereEinheitAsync(Guid einheitId, VeraeusserungDaten daten);

    Task<List<Meldung>> PruefeGebaeudeAsync(Guid gebaeudeId, DateOnly datum);
    Task<List<Meldung>> VeraeussereGebaeudeAsync(Guid gebaeudeId, VeraeusserungDaten daten);
}

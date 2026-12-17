using Kuestencode.Werkbank.Locatio.Data;
using Kuestencode.Werkbank.Locatio.Domain;
using Kuestencode.Werkbank.Locatio.Domain.Dtos;
using Kuestencode.Werkbank.Locatio.Domain.Entities;
using Kuestencode.Werkbank.Locatio.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Kuestencode.Werkbank.Locatio.Services;

public class VeraeusserungService : IVeraeusserungService
{
    private readonly IDbContextFactory<LocatioDbContext> _dbFactory;

    public VeraeusserungService(IDbContextFactory<LocatioDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task<List<Meldung>> PruefeEinheitAsync(Guid einheitId, DateOnly datum)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var einheit = await LadeVerkaufbareEinheitAsync(db, einheitId);
        return await SammleWarnungenAsync(db, [einheit], datum);
    }

    public async Task<List<Meldung>> VeraeussereEinheitAsync(Guid einheitId, VeraeusserungDaten daten)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var einheit = await LadeVerkaufbareEinheitAsync(db, einheitId);
        var warnungen = await SammleWarnungenAsync(db, [einheit], daten.Datum);

        einheit.Veraeusserungspreis = daten.Preis;
        einheit.Veraeusserungskosten = daten.Kosten;
        Veraeussere(einheit, daten.Datum);

        await db.SaveChangesAsync();
        return warnungen;
    }

    public async Task<List<Meldung>> PruefeGebaeudeAsync(Guid gebaeudeId, DateOnly datum)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var gebaeude = await LadeVerkaufbaresGebaeudeAsync(db, gebaeudeId);
        return await SammleWarnungenAsync(db, EigeneEinheiten(gebaeude), datum);
    }

    public async Task<List<Meldung>> VeraeussereGebaeudeAsync(Guid gebaeudeId, VeraeusserungDaten daten)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var gebaeude = await LadeVerkaufbaresGebaeudeAsync(db, gebaeudeId);
        var einheiten = EigeneEinheiten(gebaeude);
        var warnungen = await SammleWarnungenAsync(db, einheiten, daten.Datum);

        gebaeude.VerkaufsDatum = daten.Datum;
        gebaeude.Veraeusserungspreis = daten.Preis;
        gebaeude.Veraeusserungskosten = daten.Kosten;
        foreach (var einheit in einheiten)
            Veraeussere(einheit, daten.Datum);

        await db.SaveChangesAsync();
        return warnungen;
    }

    private static List<Mieteinheit> EigeneEinheiten(Gebaeude gebaeude) =>
        gebaeude.Einheiten.Where(e => e.IstEigentum).ToList();

    /// <summary>
    /// Das Eigentum endet am Tag vor dem Verkauf; ein laufendes Mietverhältnis endet für uns ebenfalls dann.
    /// </summary>
    private static void Veraeussere(Mieteinheit einheit, DateOnly datum)
    {
        if (HatLaufendesMietverhaeltnis(einheit, datum))
            einheit.VertragsEnde = datum.AddDays(-1);

        einheit.VerkaufsDatum = datum;
        einheit.Status = EinheitStatus.Veraeussert;
    }

    private static bool HatLaufendesMietverhaeltnis(Mieteinheit einheit, DateOnly datum) =>
        einheit.IstVermietet && (einheit.VertragsEnde is null || einheit.VertragsEnde >= datum);

    private static async Task<List<Meldung>> SammleWarnungenAsync(LocatioDbContext db, List<Mieteinheit> einheiten, DateOnly datum)
    {
        var warnungen = new List<Meldung>();
        var vertragsEnde = datum.AddDays(-1);

        foreach (var einheit in einheiten.Where(e => HatLaufendesMietverhaeltnis(e, datum)))
            warnungen.Add(MietendeWarnung(einheit, vertragsEnde));

        var ids = einheiten.Select(e => e.Id).ToList();
        var spaetereBuchungen =
            await db.Mieteingaenge.CountAsync(m => ids.Contains(m.MieteinheitId) && m.Zahlungsdatum >= datum)
            + await db.Kostenposten.CountAsync(k => k.MieteinheitId != null && ids.Contains(k.MieteinheitId.Value) && k.Zahlungsdatum >= datum)
            + await db.Nebenkostenabrechnungen.CountAsync(n => ids.Contains(n.MieteinheitId) && n.Zahlungsdatum >= datum);
        if (spaetereBuchungen == 1)
            warnungen.Add(new Meldung("Es gibt bereits eine Buchung ab dem {0:dd.MM.yyyy}. Sie bleibt erhalten und geht weiter an Saldo – bitte prüfen.", datum));
        else if (spaetereBuchungen > 1)
            warnungen.Add(new Meldung("Es gibt bereits {0} Buchungen ab dem {1:dd.MM.yyyy}. Sie bleiben erhalten und gehen weiter an Saldo – bitte prüfen.", spaetereBuchungen, datum));

        return warnungen;
    }

    private static Meldung MietendeWarnung(Mieteinheit einheit, DateOnly vertragsEnde)
    {
        var hatMieter = !string.IsNullOrWhiteSpace(einheit.Mieter);
        return (hatMieter, einheit.VertragsEnde) switch
        {
            (true, { } bisher) => new Meldung("Das Mietverhältnis mit {0} in {1} wird zum {2:dd.MM.yyyy} beendet (bisher bis {3:dd.MM.yyyy}).", einheit.Mieter!, einheit.Bezeichnung, vertragsEnde, bisher),
            (true, null) => new Meldung("Das Mietverhältnis mit {0} in {1} wird zum {2:dd.MM.yyyy} beendet (bisher unbefristet).", einheit.Mieter!, einheit.Bezeichnung, vertragsEnde),
            (false, { } bisher) => new Meldung("Das Mietverhältnis in {0} wird zum {1:dd.MM.yyyy} beendet (bisher bis {2:dd.MM.yyyy}).", einheit.Bezeichnung, vertragsEnde, bisher),
            (false, null) => new Meldung("Das Mietverhältnis in {0} wird zum {1:dd.MM.yyyy} beendet (bisher unbefristet).", einheit.Bezeichnung, vertragsEnde)
        };
    }

    private static async Task<Mieteinheit> LadeVerkaufbareEinheitAsync(LocatioDbContext db, Guid einheitId)
    {
        var einheit = await db.Mieteinheiten.Include(e => e.Gebaeude).FirstOrDefaultAsync(e => e.Id == einheitId)
            ?? throw new Validierungsfehler("Einheit nicht gefunden.");

        if (einheit.Status == EinheitStatus.Fremdeigentum)
            throw new Validierungsfehler("Fremdeigentum kann nicht veräußert werden.");
        if (einheit.Status == EinheitStatus.Veraeussert)
            throw new Validierungsfehler("Einheit {0} ist bereits veräußert.", einheit.Bezeichnung);

        return einheit;
    }

    private static async Task<Gebaeude> LadeVerkaufbaresGebaeudeAsync(LocatioDbContext db, Guid gebaeudeId)
    {
        var gebaeude = await db.Gebaeude.Include(g => g.Einheiten).FirstOrDefaultAsync(g => g.Id == gebaeudeId)
            ?? throw new Validierungsfehler("Gebäude nicht gefunden.");

        if (gebaeude.VerkaufsDatum.HasValue)
            throw new Validierungsfehler("Gebäude {0} ist bereits veräußert.", gebaeude.Name);

        return gebaeude;
    }
}

using Kuestencode.Werkbank.Locatio.Data;
using Kuestencode.Werkbank.Locatio.Domain;
using Kuestencode.Werkbank.Locatio.Domain.Dtos;
using Kuestencode.Werkbank.Locatio.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Kuestencode.Werkbank.Locatio.Services;

public class EinheitsbildService : IEinheitsbildService
{
    private readonly IDbContextFactory<LocatioDbContext> _dbFactory;

    public EinheitsbildService(IDbContextFactory<LocatioDbContext> dbFactory)
    {
        _dbFactory = dbFactory;
    }

    public async Task<List<Einheitsbild>> GetByEinheitAsync(Guid einheitId)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        return await db.Einheitsbilder.AsNoTracking()
            .Where(b => b.MieteinheitId == einheitId)
            .OrderBy(b => b.CreatedAt)
            .ToListAsync();
    }

    public async Task AddAsync(Guid einheitId, DateiUpload datei)
    {
        if (!DateiUpload.IstBildTyp(datei.ContentType))
            throw new Validierungsfehler("Als Bild sind nur JPEG und PNG erlaubt.");

        await using var db = await _dbFactory.CreateDbContextAsync();
        if (!await db.Mieteinheiten.AnyAsync(e => e.Id == einheitId))
            throw new Validierungsfehler("Einheit nicht gefunden.");

        var dokument = datei.ZuDokument();
        db.Dokumente.Add(dokument);
        db.Einheitsbilder.Add(new Einheitsbild { Id = Guid.NewGuid(), MieteinheitId = einheitId, DokumentId = dokument.Id });
        await db.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        await using var db = await _dbFactory.CreateDbContextAsync();
        var bild = await db.Einheitsbilder.FirstOrDefaultAsync(b => b.Id == id);
        if (bild == null)
            return;

        db.Einheitsbilder.Remove(bild);
        db.Dokumente.Remove(new Dokument { Id = bild.DokumentId });
        await db.SaveChangesAsync();
    }
}

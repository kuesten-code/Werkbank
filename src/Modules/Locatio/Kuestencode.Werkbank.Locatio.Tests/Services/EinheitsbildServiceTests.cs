using FluentAssertions;
using Kuestencode.Werkbank.Locatio.Domain.Dtos;
using Kuestencode.Werkbank.Locatio.Domain.Entities;
using Kuestencode.Werkbank.Locatio.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Kuestencode.Werkbank.Locatio.Tests.Services;

public class EinheitsbildServiceTests
{
    private readonly TestDaten _daten = new();
    private readonly EinheitsbildService _service;
    private readonly Mieteinheit _einheit = TestDaten.Einheit("Whg 1");
    private readonly Mieteinheit _andereEinheit = TestDaten.Einheit("Whg 2");

    public EinheitsbildServiceTests()
    {
        _service = new EinheitsbildService(_daten.Factory);
        _daten.Gebaeude(einheiten: [_einheit, _andereEinheit]);
    }

    private static DateiUpload Foto(string name = "kueche.jpg") => new(name, "image/jpeg", [1, 2, 3]);

    [Fact]
    public async Task Add_LegtBildUndDokumentAn()
    {
        await _service.AddAsync(_einheit.Id, Foto());

        await using var db = _daten.Factory.CreateDbContext();
        var bild = await db.Einheitsbilder.SingleAsync();
        var dokument = await db.Dokumente.SingleAsync();
        bild.MieteinheitId.Should().Be(_einheit.Id);
        bild.DokumentId.Should().Be(dokument.Id);
        dokument.Dateiname.Should().Be("kueche.jpg");
        dokument.ContentType.Should().Be("image/jpeg");
    }

    [Fact]
    public async Task Add_Pdf_WirftException()
    {
        var act = () => _service.AddAsync(_einheit.Id, new DateiUpload("grundriss.pdf", "application/pdf", [1]));

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*JPEG und PNG*");
        await using var db = _daten.Factory.CreateDbContext();
        (await db.Dokumente.AnyAsync()).Should().BeFalse();
    }

    [Fact]
    public async Task Add_UnbekannteEinheit_WirftException()
    {
        var act = () => _service.AddAsync(Guid.NewGuid(), Foto());

        await act.Should().ThrowAsync<InvalidOperationException>().WithMessage("*nicht gefunden*");
    }

    [Fact]
    public async Task GetByEinheit_InUploadReihenfolge_NurEigeneBilder()
    {
        await _service.AddAsync(_einheit.Id, Foto("1.jpg"));
        await _service.AddAsync(_andereEinheit.Id, Foto("fremd.jpg"));
        await _service.AddAsync(_einheit.Id, new DateiUpload("2.png", "image/png", [4]));

        var bilder = await _service.GetByEinheitAsync(_einheit.Id);

        await using var db = _daten.Factory.CreateDbContext();
        var dateinamen = bilder.Select(b => db.Dokumente.Single(d => d.Id == b.DokumentId).Dateiname);
        dateinamen.Should().Equal("1.jpg", "2.png");
    }

    [Fact]
    public async Task Delete_EntferntBildUndDokument_UnbekanntIgnoriert()
    {
        await _service.AddAsync(_einheit.Id, Foto());
        var bild = (await _service.GetByEinheitAsync(_einheit.Id)).Single();

        await _service.DeleteAsync(bild.Id);
        await _service.DeleteAsync(Guid.NewGuid());

        await using var db = _daten.Factory.CreateDbContext();
        (await db.Einheitsbilder.AnyAsync()).Should().BeFalse();
        (await db.Dokumente.AnyAsync()).Should().BeFalse();
    }

    [Fact]
    public async Task EinheitLoeschen_EntferntBilderUndGrundrissMit()
    {
        var einheitService = new EinheitService(_daten.Factory);
        await _service.AddAsync(_einheit.Id, Foto());
        await _service.AddAsync(_andereEinheit.Id, Foto("bleibt.jpg"));
        await einheitService.SetGrundrissAsync(_einheit.Id, new DateiUpload("grundriss.pdf", "application/pdf", [9]));

        await einheitService.DeleteAsync(_einheit.Id);

        await using var db = _daten.Factory.CreateDbContext();
        (await db.Einheitsbilder.SingleAsync()).MieteinheitId.Should().Be(_andereEinheit.Id);
        (await db.Dokumente.SingleAsync()).Dateiname.Should().Be("bleibt.jpg");
        (await db.Mieteinheiten.SingleAsync()).Id.Should().Be(_andereEinheit.Id);
    }
}

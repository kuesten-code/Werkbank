using FluentAssertions;
using Kuestencode.Werkbank.Locatio.Domain.Dtos;
using Kuestencode.Werkbank.Locatio.Shared;
using Microsoft.AspNetCore.Components.Forms;
using Moq;
using Xunit;

namespace Kuestencode.Werkbank.Locatio.Tests;

public class BrowserDateiErweiterungenTests
{
    private static IBrowserFile Datei(string name, string contentType, byte[] inhalt)
    {
        var datei = new Mock<IBrowserFile>();
        datei.SetupGet(d => d.Name).Returns(name);
        datei.SetupGet(d => d.ContentType).Returns(contentType);
        datei.Setup(d => d.OpenReadStream(DateiUpload.MaxGroesse, default)).Returns(() => new MemoryStream(inhalt));
        return datei.Object;
    }

    [Fact]
    public async Task ZuUpload_UebernimmtNameTypUndInhalt()
    {
        var upload = await Datei("bad.png", "image/png", [1, 2, 3]).ZuUploadAsync();

        upload.Dateiname.Should().Be("bad.png");
        upload.ContentType.Should().Be("image/png");
        upload.Inhalt.Should().Equal(1, 2, 3);
    }

    [Theory]
    [InlineData("abrechnung.PDF", "", "application/pdf")]
    [InlineData("notiz.txt", "", "")]
    public async Task ZuUpload_OhneContentType_ErgaenztNurPdf(string name, string gemeldet, string erwartet)
    {
        var upload = await Datei(name, gemeldet, [1]).ZuUploadAsync();

        upload.ContentType.Should().Be(erwartet);
    }
}

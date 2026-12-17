using Kuestencode.Werkbank.Locatio.Domain.Dtos;
using Microsoft.AspNetCore.Components.Forms;

namespace Kuestencode.Werkbank.Locatio.Shared;

public static class BrowserDateiErweiterungen
{
    public static async Task<DateiUpload> ZuUploadAsync(this IBrowserFile datei)
    {
        // Browser melden PDFs teils ohne Content-Type.
        var contentType = string.IsNullOrEmpty(datei.ContentType) && datei.Name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)
            ? "application/pdf"
            : datei.ContentType;

        await using var stream = datei.OpenReadStream(DateiUpload.MaxGroesse);
        using var puffer = new MemoryStream();
        await stream.CopyToAsync(puffer);
        return new DateiUpload(datei.Name, contentType, puffer.ToArray());
    }
}

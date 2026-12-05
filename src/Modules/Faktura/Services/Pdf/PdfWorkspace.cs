namespace Kuestencode.Faktura.Services.Pdf;

/// <summary>
/// Temporäres Verzeichnis für QuestPDFs DocumentOperation, die nur mit Dateipfaden arbeitet.
/// </summary>
public sealed class PdfWorkspace : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("faktura-pdf-").FullName;

    public string PathFor(string fileName) => Path.Combine(_directory, fileName);

    public string Write(string fileName, byte[] content)
    {
        var path = PathFor(fileName);
        File.WriteAllBytes(path, content);
        return path;
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);
}

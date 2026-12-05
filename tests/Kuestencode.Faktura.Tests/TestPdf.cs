using System.Text;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;
using UglyToad.PdfPig.Parser.Parts;
using UglyToad.PdfPig.Tokens;

namespace Kuestencode.Faktura.Tests;

/// <summary>
/// Erzeugt Test-PDFs mit QuestPDF und liest PDFs mit PdfPig (Apache-2.0) aus.
/// </summary>
public static class TestPdf
{
    public sealed record AssociatedFile(string Name, string? Relationship, byte[] Content);

    static TestPdf()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public static byte[] Create(int pages, PDFA_Conformance conformance = PDFA_Conformance.None) =>
        Document.Create(container =>
            {
                for (var i = 1; i <= pages; i++)
                {
                    var pageNumber = i;
                    container.Page(page => page.Content().Text($"Seite {pageNumber}"));
                }
            })
            .WithSettings(new DocumentSettings { PDFA_Conformance = conformance })
            .GeneratePdf();

    public static int PageCount(byte[] pdf)
    {
        using var document = PdfDocument.Open(pdf);
        return document.NumberOfPages;
    }

    public static string Text(byte[] pdf)
    {
        using var document = PdfDocument.Open(pdf);
        var text = new StringBuilder();
        foreach (var page in document.GetPages())
        {
            text.AppendLine(ContentOrderTextExtractor.GetText(page));
        }
        return text.ToString();
    }

    public static string Xmp(byte[] pdf)
    {
        using var document = PdfDocument.Open(pdf);
        return document.TryGetXmpMetadata(out var xmp) ? Encoding.UTF8.GetString(xmp.GetXmlBytes().ToArray()) : string.Empty;
    }

    /// <summary>
    /// Die über /AF am Katalog verknüpften Dateien (PDF/A-3 Associated Files).
    /// </summary>
    public static IReadOnlyList<AssociatedFile> AssociatedFiles(byte[] pdf)
    {
        using var document = PdfDocument.Open(pdf);
        var scanner = document.Structure.TokenScanner;
        var catalog = document.Structure.Catalog.CatalogDictionary;
        if (!catalog.TryGet(NameToken.Create("AF"), scanner, out ArrayToken? af))
        {
            return [];
        }

        return af.Data
            .Select(entry => DirectObjectFinder.Get<DictionaryToken>(entry, scanner)!)
            .Select(spec =>
            {
                spec.TryGet(NameToken.Uf, scanner, out StringToken? name);
                spec.TryGet(NameToken.Create("AFRelationship"), scanner, out NameToken? relationship);
                spec.TryGet(NameToken.Ef, scanner, out DictionaryToken? ef);
                ef!.TryGet(NameToken.F, scanner, out StreamToken? stream);
                return new AssociatedFile(name!.Data, relationship?.Data, stream!.Decode(document.Structure.FilterProvider, scanner).ToArray());
            })
            .ToList();
    }
}

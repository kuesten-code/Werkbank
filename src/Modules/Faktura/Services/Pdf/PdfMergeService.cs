using QuestPDF.Fluent;
using Kuestencode.Faktura.Models;

namespace Kuestencode.Faktura.Services.Pdf;

public class PdfMergeService : IPdfMergeService
{
    private readonly ILogger<PdfMergeService> _logger;

    public PdfMergeService(ILogger<PdfMergeService> logger)
    {
        _logger = logger;
    }

    public byte[] MergeForPrint(byte[] invoicePdf, IEnumerable<InvoiceAttachment> attachments)
    {
        var pdfAttachments = attachments
            .Where(a => !a.IsFrozenSnapshot)
            .Where(a =>
                (a.ContentType?.Contains("pdf", StringComparison.OrdinalIgnoreCase) ?? false) ||
                a.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            .Where(a => a.Data != null && a.Data.Length > 0)
            .ToList();

        if (pdfAttachments.Count == 0)
        {
            return invoicePdf;
        }

        try
        {
            using var workspace = new PdfWorkspace();
            var operation = DocumentOperation.LoadFile(workspace.Write("invoice.pdf", invoicePdf));
            for (var i = 0; i < pdfAttachments.Count; i++)
            {
                operation = operation.MergeFile(workspace.Write($"attachment-{i}.pdf", pdfAttachments[i].Data));
            }

            var outputPath = workspace.PathFor("merged.pdf");
            operation.Save(outputPath);
            return File.ReadAllBytes(outputPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "PdfMergeService: merge failed, falling back to invoice only.");
            return invoicePdf;
        }
    }
}

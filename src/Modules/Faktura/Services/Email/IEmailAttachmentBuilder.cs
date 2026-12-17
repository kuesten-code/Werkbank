using Kuestencode.Core.Interfaces;
using Kuestencode.Faktura.Models;

namespace Kuestencode.Faktura.Services.Email;

/// <summary>
/// Interface for building email attachments
/// </summary>
public interface IEmailAttachmentBuilder
{
    /// <summary>
    /// Builds the invoice attachments for the specified format.
    /// <paramref name="fileBaseName"/> is the localized file name without extension, e.g. "Rechnung_R-2026-0001".
    /// </summary>
    Task<List<EmailAttachment>> BuildInvoiceAttachmentsAsync(
        int invoiceId,
        string fileBaseName,
        EmailAttachmentFormat format);
}

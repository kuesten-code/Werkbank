using Kuestencode.Faktura.Models;

namespace Kuestencode.Faktura.Services;

/// <summary>
/// Ab dem Stichtag werden Rechnungen nur noch als E-Rechnung versendet. Unterschieden wird bewusst nicht
/// zwischen Privat- und Geschäftskunden: Privatkunden ist das Format gleich, Geschäftskunden nicht.
/// </summary>
public static class EInvoiceMandate
{
    public static readonly DateOnly PlainPdfSendingEndsOn = new(2027, 1, 1);

    public const string PlainPdfNotAllowedMessage =
        "Seit dem 01.01.2027 können Rechnungen nicht mehr als normales PDF versendet werden. " +
        "Bitte ZUGFeRD oder XRechnung wählen.";

    public static bool AllowsPlainPdf(TimeProvider clock) =>
        DateOnly.FromDateTime(clock.GetLocalNow().DateTime) < PlainPdfSendingEndsOn;

    public static bool IsAllowed(EmailAttachmentFormat format, TimeProvider clock) =>
        format != EmailAttachmentFormat.NormalPdf || AllowsPlainPdf(clock);
}

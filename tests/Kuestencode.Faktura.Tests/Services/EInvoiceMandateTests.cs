using FluentAssertions;
using Kuestencode.Faktura.Models;
using Kuestencode.Faktura.Services;
using Xunit;

namespace Kuestencode.Faktura.Tests.Services;

public class EInvoiceMandateTests
{
    private static FixedTimeProvider At(int year, int month, int day, int hour = 0, int minute = 0) =>
        new(new DateTimeOffset(year, month, day, hour, minute, 0, TimeSpan.Zero));

    [Fact]
    public void AllowsPlainPdf_LetzteMinuteVorStichtag_Erlaubt()
    {
        EInvoiceMandate.AllowsPlainPdf(At(2026, 12, 31, 23, 59)).Should().BeTrue();
    }

    [Fact]
    public void AllowsPlainPdf_AmStichtag_Verboten()
    {
        EInvoiceMandate.AllowsPlainPdf(At(2027, 1, 1)).Should().BeFalse();
    }

    [Fact]
    public void IsAllowed_NormalPdfNachStichtag_Verboten()
    {
        EInvoiceMandate.IsAllowed(EmailAttachmentFormat.NormalPdf, At(2027, 6, 1)).Should().BeFalse();
    }

    [Theory]
    [InlineData(EmailAttachmentFormat.ZugferdPdf)]
    [InlineData(EmailAttachmentFormat.XRechnungXmlOnly)]
    [InlineData(EmailAttachmentFormat.XRechnungXmlAndPdf)]
    public void IsAllowed_ERechnungsformateNachStichtag_Erlaubt(EmailAttachmentFormat format)
    {
        EInvoiceMandate.IsAllowed(format, At(2027, 6, 1)).Should().BeTrue();
    }
}

using FluentAssertions;
using Kuestencode.Core.Enums;
using Kuestencode.Core.Interfaces;
using Kuestencode.Shared.ApiClients;
using Kuestencode.Shared.Contracts.Host;
using Moq;
using Xunit;

namespace Kuestencode.Host.Tests.Shared.ApiClients;

public class RemoteEmailEngineTests
{
    private readonly Mock<IHostApiClient> _hostApiClient = new();

    [Fact]
    public async Task SendEmailAsync_UebertraegtBelegspracheUndAnhaenge()
    {
        SendEmailRequest? sent = null;
        _hostApiClient.Setup(h => h.SendEmailAsync(It.IsAny<SendEmailRequest>()))
            .Callback<SendEmailRequest>(r => sent = r)
            .ReturnsAsync(true);

        var ok = await new RemoteEmailEngine(_hostApiClient.Object).SendEmailAsync(
            "buyer@acme.co.uk", "Your invoice", "<p/>", "text",
            [new EmailAttachment { FileName = "Invoice_R-1.pdf", Content = [1], ContentType = "application/pdf" }],
            greeting: "Dear Ms Smith,", includeClosing: false, language: DocumentLanguage.English);

        ok.Should().BeTrue();
        sent!.DocumentLanguage.Should().Be("English");
        sent.Greeting.Should().Be("Dear Ms Smith,");
        sent.IncludeClosing.Should().BeFalse();
        sent.Attachments.Should().ContainSingle().Which.FileName.Should().Be("Invoice_R-1.pdf");
    }

    [Fact]
    public async Task SendEmailAsync_OhneSprache_IstDeutsch()
    {
        SendEmailRequest? sent = null;
        _hostApiClient.Setup(h => h.SendEmailAsync(It.IsAny<SendEmailRequest>()))
            .Callback<SendEmailRequest>(r => sent = r)
            .ReturnsAsync(true);

        await new RemoteEmailEngine(_hostApiClient.Object).SendEmailAsync("ich@example.com", "Betreff", "<p/>");

        sent!.DocumentLanguage.Should().Be("German");
        sent.Attachments.Should().BeEmpty();
    }
}

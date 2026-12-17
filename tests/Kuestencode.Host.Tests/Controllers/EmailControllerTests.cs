using FluentAssertions;
using Kuestencode.Core.Enums;
using Kuestencode.Core.Interfaces;
using Kuestencode.Shared.Contracts.Host;
using Kuestencode.Werkbank.Host.Controllers;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace Kuestencode.Host.Tests.Controllers;

public class EmailControllerTests
{
    private readonly Mock<IEmailEngine> _engine = new();

    [Theory]
    [InlineData("English", DocumentLanguage.English)]
    [InlineData("German", DocumentLanguage.German)]
    [InlineData("", DocumentLanguage.German)]
    public async Task Send_ReichtDieBelegspracheAnDieEngineWeiter(string language, DocumentLanguage expected)
    {
        _engine.Setup(e => e.SendEmailAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(),
                It.IsAny<IEnumerable<EmailAttachment>?>(), It.IsAny<string?>(), It.IsAny<string?>(),
                It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<DocumentLanguage>()))
            .ReturnsAsync(true);

        var result = await new EmailController(_engine.Object).Send(new SendEmailRequest
        {
            RecipientEmail = "kunde@example.com",
            Subject = "Invoice",
            ContentHtml = "<p/>",
            DocumentLanguage = language
        });

        result.Result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeOfType<SendEmailResultDto>().Which.Success.Should().BeTrue();
        _engine.Verify(e => e.SendEmailAsync(
            "kunde@example.com", "Invoice", "<p/>", null, It.IsAny<IEnumerable<EmailAttachment>?>(),
            null, null, null, true, expected));
    }
}

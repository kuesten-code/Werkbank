using FluentAssertions;
using Kuestencode.Core.Interfaces;
using Kuestencode.Core.Models;
using Kuestencode.Shared.Contracts.Host;
using Kuestencode.Werkbank.Host.Controllers;
using Kuestencode.Werkbank.Host.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Xunit;

namespace Kuestencode.Host.Tests.Controllers;

public class CompanyControllerTests
{
    private readonly Mock<ICompanyService> _companies = new();
    private readonly CompanyController _controller;
    private readonly Company _company = new()
    {
        Id = 1,
        OwnerFullName = "Erika Musterfrau",
        EmailGreetingEn = "Hello,",
        EmailClosingEn = "Best regards",
        PdfHeaderTextEn = "Header",
        PdfFooterTextEn = "Footer",
        PdfPaymentNoticeEn = "Notice",
        PdfCreditNoteHeaderTextEn = "CN header",
        PdfCreditNoteFooterTextEn = "CN footer",
        PdfCreditNotePaymentNoticeEn = "CN notice"
    };

    public CompanyControllerTests()
    {
        _companies.Setup(c => c.GetCompanyAsync()).ReturnsAsync(_company);
        _controller = new CompanyController(_companies.Object, new PasswordEncryptionService(new EphemeralDataProtectionProvider()));
    }

    [Fact]
    public async Task GetCompany_LiefertEnglischeTexte()
    {
        var result = await _controller.GetCompany();

        var dto = result.Result.Should().BeOfType<OkObjectResult>().Which.Value.Should().BeOfType<CompanyDto>().Subject;
        dto.Should().BeEquivalentTo(new
        {
            EmailGreetingEn = "Hello,",
            EmailClosingEn = "Best regards",
            PdfHeaderTextEn = "Header",
            PdfFooterTextEn = "Footer",
            PdfPaymentNoticeEn = "Notice",
            PdfCreditNoteHeaderTextEn = "CN header",
            PdfCreditNoteFooterTextEn = "CN footer",
            PdfCreditNotePaymentNoticeEn = "CN notice"
        });
    }

    [Fact]
    public async Task UpdateCompany_UebernimmtGesetzteEnglischeTexte()
    {
        await _controller.UpdateCompany(new UpdateCompanyRequest
        {
            OwnerFullName = "Erika Musterfrau",
            EmailGreetingEn = "Hi,",
            EmailClosingEn = "Cheers",
            PdfHeaderTextEn = "New header",
            PdfFooterTextEn = "New footer",
            PdfPaymentNoticeEn = "New notice",
            PdfCreditNoteHeaderTextEn = "New CN header",
            PdfCreditNoteFooterTextEn = "New CN footer",
            PdfCreditNotePaymentNoticeEn = "New CN notice"
        });

        _company.Should().BeEquivalentTo(new
        {
            EmailGreetingEn = "Hi,",
            EmailClosingEn = "Cheers",
            PdfHeaderTextEn = "New header",
            PdfFooterTextEn = "New footer",
            PdfPaymentNoticeEn = "New notice",
            PdfCreditNoteHeaderTextEn = "New CN header",
            PdfCreditNoteFooterTextEn = "New CN footer",
            PdfCreditNotePaymentNoticeEn = "New CN notice"
        });
        _companies.Verify(c => c.UpdateCompanyAsync(_company));
    }

    [Fact]
    public async Task UpdateCompany_OhneEnglischeTexte_LaesstSieUnveraendert()
    {
        // Ältere Modulversionen kennen die englischen Felder nicht und dürfen sie beim Speichern nicht löschen
        await _controller.UpdateCompany(new UpdateCompanyRequest { OwnerFullName = "Erika Musterfrau" });

        _company.EmailGreetingEn.Should().Be("Hello,");
        _company.PdfHeaderTextEn.Should().Be("Header");
        _company.PdfCreditNotePaymentNoticeEn.Should().Be("CN notice");
    }
}

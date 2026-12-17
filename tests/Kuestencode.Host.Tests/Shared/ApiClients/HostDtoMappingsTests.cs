using FluentAssertions;
using Kuestencode.Core.Enums;
using Kuestencode.Core.Models;
using Kuestencode.Shared.ApiClients;
using Kuestencode.Shared.Contracts.Host;
using Xunit;

namespace Kuestencode.Host.Tests.Shared.ApiClients;

public class HostDtoMappingsTests
{
    private static CompanyDto CompanyDto() => new()
    {
        Id = 1,
        OwnerFullName = "Erika Musterfrau",
        BusinessName = "Nordlicht GmbH",
        EmailLayout = "Betont",
        PdfLayout = "Strukturiert",
        EmailGreeting = "Moin,",
        EmailGreetingEn = "Hello,",
        EmailClosingEn = "Best regards",
        PdfHeaderTextEn = "Header",
        PdfFooterTextEn = "Footer",
        PdfPaymentNoticeEn = "Notice",
        PdfCreditNoteHeaderTextEn = "CN header",
        PdfCreditNoteFooterTextEn = "CN footer",
        PdfCreditNotePaymentNoticeEn = "CN notice",
        AdditionalBankAccounts =
        [
            new AdditionalBankAccountDto { BankName = "GLS", Iban = "DE02430609671234567890", Bic = "GENODEM1GLS", AccountHolder = "Erika", SortOrder = 2 }
        ]
    };

    [Fact]
    public void ToCompany_UebernimmtEnglischeTexteLayoutsUndBankverbindungen()
    {
        var company = CompanyDto().ToCompany();

        company.EmailLayout.Should().Be(EmailLayout.Betont);
        company.PdfLayout.Should().Be(PdfLayout.Strukturiert);
        company.EmailGreeting.Should().Be("Moin,");
        company.EmailGreetingEn.Should().Be("Hello,");
        company.EmailClosingEn.Should().Be("Best regards");
        company.PdfHeaderTextEn.Should().Be("Header");
        company.PdfFooterTextEn.Should().Be("Footer");
        company.PdfPaymentNoticeEn.Should().Be("Notice");
        company.PdfCreditNoteHeaderTextEn.Should().Be("CN header");
        company.PdfCreditNoteFooterTextEn.Should().Be("CN footer");
        company.PdfCreditNotePaymentNoticeEn.Should().Be("CN notice");
        company.AdditionalBankAccounts.Should().ContainSingle().Which.Iban.Should().Be("DE02430609671234567890");
    }

    [Fact]
    public void ToCompany_UnbekannteLayoutsFallenAufKlarZurueck()
    {
        var company = (CompanyDto() with { EmailLayout = "Unbekannt", PdfLayout = "" }).ToCompany();

        company.EmailLayout.Should().Be(EmailLayout.Klar);
        company.PdfLayout.Should().Be(PdfLayout.Klar);
    }

    [Fact]
    public void ToUpdateRequest_ZurueckgeschriebeneFirmaBehaeltBankverbindungenUndEnglischeTexte()
    {
        // Regression: ohne Bankverbindungen im Request setzte der Host die Liste beim Speichern der PDF-Anpassung leer
        var request = CompanyDto().ToCompany().ToUpdateRequest();

        request.AdditionalBankAccounts.Should().ContainSingle().Which.Should().BeEquivalentTo(new UpdateAdditionalBankAccountRequest
        {
            BankName = "GLS", Iban = "DE02430609671234567890", Bic = "GENODEM1GLS", AccountHolder = "Erika", SortOrder = 2
        });
        request.EmailLayout.Should().Be("Betont");
        request.PdfLayout.Should().Be("Strukturiert");
        request.EmailGreetingEn.Should().Be("Hello,");
        request.EmailClosingEn.Should().Be("Best regards");
        request.PdfHeaderTextEn.Should().Be("Header");
        request.PdfFooterTextEn.Should().Be("Footer");
        request.PdfPaymentNoticeEn.Should().Be("Notice");
        request.PdfCreditNoteHeaderTextEn.Should().Be("CN header");
        request.PdfCreditNoteFooterTextEn.Should().Be("CN footer");
        request.PdfCreditNotePaymentNoticeEn.Should().Be("CN notice");
    }

    [Theory]
    [InlineData("English", DocumentLanguage.English)]
    [InlineData("German", DocumentLanguage.German)]
    [InlineData("Klingonisch", DocumentLanguage.German)]
    public void ToCustomer_UebernimmtBelegspracheUndAnrede(string language, DocumentLanguage expected)
    {
        var customer = new CustomerDto { Id = 4, Name = "Acme Ltd", Salutation = "Dear Ms Smith,", DocumentLanguage = language }.ToCustomer();

        customer.DocumentLanguage.Should().Be(expected);
        customer.Salutation.Should().Be("Dear Ms Smith,");
        customer.Name.Should().Be("Acme Ltd");
    }
}

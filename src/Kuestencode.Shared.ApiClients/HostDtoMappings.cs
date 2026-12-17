using Kuestencode.Core.Enums;
using Kuestencode.Core.Models;
using Kuestencode.Shared.Contracts.Host;

namespace Kuestencode.Shared.ApiClients;

/// <summary>
/// Zuordnung zwischen Host-DTOs und Core-Modellen für alle Module an einer Stelle: Fehlt beim Zurückschreiben
/// der Firma ein Feld, geht es im Host verloren (die Bankverbindungen etwa ersetzt er durch die übergebene Liste).
/// </summary>
public static class HostDtoMappings
{
    public static Company ToCompany(this CompanyDto dto) => new()
    {
        Id = dto.Id,
        OwnerFullName = dto.OwnerFullName,
        BusinessName = dto.BusinessName,
        Address = dto.Address,
        PostalCode = dto.PostalCode,
        City = dto.City,
        Country = dto.Country,
        Phone = dto.Phone,
        Email = dto.Email,
        Website = dto.Website,
        TaxNumber = dto.TaxNumber,
        VatId = dto.VatId,
        IsKleinunternehmer = dto.IsKleinunternehmer,
        BankName = dto.BankName,
        BankAccount = dto.BankAccount,
        Bic = dto.Bic,
        AccountHolder = dto.AccountHolder,
        SmtpHost = dto.SmtpHost,
        SmtpPort = dto.SmtpPort,
        SmtpUseSsl = dto.SmtpUseSsl,
        SmtpUsername = dto.SmtpUsername,
        SmtpPassword = dto.SmtpPassword,
        EmailSenderEmail = dto.EmailSenderEmail,
        EmailSenderName = dto.EmailSenderName,
        EmailSignature = dto.EmailSignature,
        DefaultPaymentTermDays = dto.DefaultPaymentTermDays,
        FooterText = dto.FooterText,
        LogoData = dto.LogoData,
        LogoContentType = dto.LogoContentType,
        EndpointId = dto.EndpointId,
        EndpointSchemeId = dto.EndpointSchemeId,
        EmailLayout = Enum.TryParse<EmailLayout>(dto.EmailLayout, out var emailLayout) ? emailLayout : EmailLayout.Klar,
        EmailPrimaryColor = dto.EmailPrimaryColor,
        EmailAccentColor = dto.EmailAccentColor,
        EmailGreeting = dto.EmailGreeting,
        EmailClosing = dto.EmailClosing,
        EmailGreetingEn = dto.EmailGreetingEn,
        EmailClosingEn = dto.EmailClosingEn,
        PdfLayout = Enum.TryParse<PdfLayout>(dto.PdfLayout, out var pdfLayout) ? pdfLayout : PdfLayout.Klar,
        PdfPrimaryColor = dto.PdfPrimaryColor,
        PdfAccentColor = dto.PdfAccentColor,
        PdfHeaderText = dto.PdfHeaderText,
        PdfFooterText = dto.PdfFooterText,
        PdfPaymentNotice = dto.PdfPaymentNotice,
        PdfCreditNoteHeaderText = dto.PdfCreditNoteHeaderText,
        PdfCreditNoteFooterText = dto.PdfCreditNoteFooterText,
        PdfCreditNotePaymentNotice = dto.PdfCreditNotePaymentNotice,
        PdfHeaderTextEn = dto.PdfHeaderTextEn,
        PdfFooterTextEn = dto.PdfFooterTextEn,
        PdfPaymentNoticeEn = dto.PdfPaymentNoticeEn,
        PdfCreditNoteHeaderTextEn = dto.PdfCreditNoteHeaderTextEn,
        PdfCreditNoteFooterTextEn = dto.PdfCreditNoteFooterTextEn,
        PdfCreditNotePaymentNoticeEn = dto.PdfCreditNotePaymentNoticeEn,
        AdditionalBankAccounts = dto.AdditionalBankAccounts
            .Select(a => new AdditionalBankAccount
            {
                BankName = a.BankName,
                Iban = a.Iban,
                Bic = a.Bic,
                AccountHolder = a.AccountHolder,
                SortOrder = a.SortOrder
            }).ToList()
    };

    public static UpdateCompanyRequest ToUpdateRequest(this Company company) => new()
    {
        OwnerFullName = company.OwnerFullName,
        BusinessName = company.BusinessName,
        Address = company.Address,
        PostalCode = company.PostalCode,
        City = company.City,
        Country = company.Country,
        TaxNumber = company.TaxNumber,
        VatId = company.VatId,
        IsKleinunternehmer = company.IsKleinunternehmer,
        BankName = company.BankName,
        BankAccount = company.BankAccount,
        Bic = company.Bic,
        AccountHolder = company.AccountHolder,
        Email = company.Email,
        Phone = company.Phone,
        Website = company.Website,
        DefaultPaymentTermDays = company.DefaultPaymentTermDays,
        FooterText = company.FooterText,
        EndpointId = company.EndpointId,
        EndpointSchemeId = company.EndpointSchemeId,
        SmtpHost = company.SmtpHost,
        SmtpPort = company.SmtpPort,
        SmtpUseSsl = company.SmtpUseSsl,
        SmtpUsername = company.SmtpUsername,
        SmtpPassword = company.SmtpPassword,
        EmailSenderEmail = company.EmailSenderEmail,
        EmailSenderName = company.EmailSenderName,
        EmailSignature = company.EmailSignature,
        EmailLayout = company.EmailLayout.ToString(),
        EmailPrimaryColor = company.EmailPrimaryColor,
        EmailAccentColor = company.EmailAccentColor,
        EmailGreeting = company.EmailGreeting,
        EmailClosing = company.EmailClosing,
        EmailGreetingEn = company.EmailGreetingEn,
        EmailClosingEn = company.EmailClosingEn,
        PdfLayout = company.PdfLayout.ToString(),
        PdfPrimaryColor = company.PdfPrimaryColor,
        PdfAccentColor = company.PdfAccentColor,
        PdfHeaderText = company.PdfHeaderText,
        PdfFooterText = company.PdfFooterText,
        PdfPaymentNotice = company.PdfPaymentNotice,
        PdfCreditNoteHeaderText = company.PdfCreditNoteHeaderText,
        PdfCreditNoteFooterText = company.PdfCreditNoteFooterText,
        PdfCreditNotePaymentNotice = company.PdfCreditNotePaymentNotice,
        PdfHeaderTextEn = company.PdfHeaderTextEn,
        PdfFooterTextEn = company.PdfFooterTextEn,
        PdfPaymentNoticeEn = company.PdfPaymentNoticeEn,
        PdfCreditNoteHeaderTextEn = company.PdfCreditNoteHeaderTextEn,
        PdfCreditNoteFooterTextEn = company.PdfCreditNoteFooterTextEn,
        PdfCreditNotePaymentNoticeEn = company.PdfCreditNotePaymentNoticeEn,
        AdditionalBankAccounts = company.AdditionalBankAccounts
            .Select(a => new UpdateAdditionalBankAccountRequest
            {
                BankName = a.BankName,
                Iban = a.Iban,
                Bic = a.Bic,
                AccountHolder = a.AccountHolder,
                SortOrder = a.SortOrder
            }).ToList()
    };

    public static Customer ToCustomer(this CustomerDto dto) => new()
    {
        Id = dto.Id,
        CustomerNumber = dto.CustomerNumber,
        Name = dto.Name,
        Address = dto.Address,
        PostalCode = dto.PostalCode,
        City = dto.City,
        Country = dto.Country,
        Email = dto.Email,
        Phone = dto.Phone,
        Notes = dto.Notes,
        Salutation = dto.Salutation,
        DocumentLanguage = Enum.TryParse<DocumentLanguage>(dto.DocumentLanguage, out var language) ? language : DocumentLanguage.German
    };
}

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Kuestencode.Core.Enums;
using Kuestencode.Core.Validation;
using Kuestencode.Core.Localization;

namespace Kuestencode.Core.Models;

/// <summary>
/// Represents company/business information.
/// This is the central entity for company data across all modules.
/// </summary>
public class Company : BaseEntity, IValidatableObject
{
    // === Grunddaten ===

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.VollstaendigerNameIstErforderlich))]
    [MaxLength(200)]
    [FullName]
    public string OwnerFullName { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? BusinessName { get; set; }

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.AdresseIstErforderlich))]
    [MaxLength(500)]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.PLZIstErforderlich))]
    [GermanPostalCode]
    [MaxLength(10)]
    public string PostalCode { get; set; } = string.Empty;

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.StadtIstErforderlich))]
    [MaxLength(100)]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.LandIstErforderlich))]
    [MaxLength(100)]
    public string Country { get; set; } = "Deutschland";

    // === Steuer & Recht ===

    [MaxLength(50)]
    public string TaxNumber { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? VatId { get; set; }

    public bool IsKleinunternehmer { get; set; } = true;

    // === Bankverbindung ===

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.BanknameIstErforderlich))]
    [MaxLength(100)]
    public string BankName { get; set; } = string.Empty;

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.IBANIstErforderlich))]
    [Iban]
    [MaxLength(50)]
    public string BankAccount { get; set; } = string.Empty;

    [MaxLength(11)]
    public string? Bic { get; set; }

    [MaxLength(200)]
    public string? AccountHolder { get; set; }

    // === Kontakt ===

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.EmailIstErforderlich))]
    [EmailAddress(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.UngueltigeEmailAdresse))]
    [MaxLength(100)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? Phone { get; set; }

    [MaxLength(200)]
    [Url(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.UngueltigeURL))]
    public string? Website { get; set; }

    // === Rechnungseinstellungen ===

    public int DefaultPaymentTermDays { get; set; } = 14;

    [MaxLength(1000)]
    public string? FooterText { get; set; }

    // === Logo ===

    public byte[]? LogoData { get; set; }

    [MaxLength(100)]
    public string? LogoContentType { get; set; }

    // === XRechnung/PEPPOL ===

    public string? EndpointId { get; set; }
    public string? EndpointSchemeId { get; set; }

    // === SMTP Email Settings ===

    [MaxLength(200)]
    public string? SmtpHost { get; set; }

    public int? SmtpPort { get; set; }

    public bool SmtpUseSsl { get; set; } = true;

    [MaxLength(200)]
    public string? SmtpUsername { get; set; }

    [MaxLength(500)]
    public string? SmtpPassword { get; set; }

    [EmailAddress(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.UngueltigeEmailAdresse))]
    [MaxLength(200)]
    public string? EmailSenderEmail { get; set; }

    [MaxLength(200)]
    public string? EmailSenderName { get; set; }

    [MaxLength(2000)]
    public string? EmailSignature { get; set; }

    // === Email Design Settings ===

    public EmailLayout EmailLayout { get; set; } = EmailLayout.Klar;

    [MaxLength(7)]
    public string EmailPrimaryColor { get; set; } = "#0F2A3D";

    [MaxLength(7)]
    public string EmailAccentColor { get; set; } = "#3FA796";

    [MaxLength(500)]
    public string? EmailGreeting { get; set; }

    [MaxLength(500)]
    public string? EmailClosing { get; set; }

    [MaxLength(500)]
    public string? EmailGreetingEn { get; set; }

    [MaxLength(500)]
    public string? EmailClosingEn { get; set; }

    // === PDF Design Settings ===

    public PdfLayout PdfLayout { get; set; } = PdfLayout.Klar;

    [MaxLength(7)]
    public string PdfPrimaryColor { get; set; } = "#1f3a5f";

    [MaxLength(7)]
    public string PdfAccentColor { get; set; } = "#3FA796";

    [MaxLength(500)]
    public string? PdfHeaderText { get; set; }

    [MaxLength(1000)]
    public string? PdfFooterText { get; set; }

    [MaxLength(500)]
    public string? PdfPaymentNotice { get; set; }

    [MaxLength(500)]
    public string? PdfCreditNoteHeaderText { get; set; }

    [MaxLength(1000)]
    public string? PdfCreditNoteFooterText { get; set; }

    [MaxLength(500)]
    public string? PdfCreditNotePaymentNotice { get; set; }

    // === Englische Fassungen für Kunden mit Belegsprache Englisch (leer = eingebauter englischer Standardtext) ===

    [MaxLength(500)]
    public string? PdfHeaderTextEn { get; set; }

    [MaxLength(1000)]
    public string? PdfFooterTextEn { get; set; }

    [MaxLength(500)]
    public string? PdfPaymentNoticeEn { get; set; }

    [MaxLength(500)]
    public string? PdfCreditNoteHeaderTextEn { get; set; }

    [MaxLength(1000)]
    public string? PdfCreditNoteFooterTextEn { get; set; }

    [MaxLength(500)]
    public string? PdfCreditNotePaymentNoticeEn { get; set; }

    // === Weitere Bankverbindungen ===

    public List<AdditionalBankAccount> AdditionalBankAccounts { get; set; } = [];

    // === Computed Properties ===

    /// <summary>
    /// Returns the display name (BusinessName if set, otherwise OwnerFullName).
    /// </summary>
    [NotMapped]
    public string DisplayName => !string.IsNullOrWhiteSpace(BusinessName) ? BusinessName : OwnerFullName;

    // === Methods ===

    /// <summary>
    /// Returns the full formatted address.
    /// </summary>
    public string GetFormattedAddress()
    {
        return $"{Address}\n{PostalCode} {City}\n{Country}";
    }

    /// <summary>
    /// Checks if SMTP email is properly configured.
    /// </summary>
    public bool IsEmailConfigured()
    {
        return !string.IsNullOrWhiteSpace(EmailSenderEmail) &&
               !string.IsNullOrWhiteSpace(SmtpHost) &&
               SmtpPort.HasValue &&
               !string.IsNullOrWhiteSpace(SmtpUsername) &&
               !string.IsNullOrWhiteSpace(SmtpPassword);
    }

    /// <summary>
    /// Checks if essential company data is filled.
    /// </summary>
    public bool HasRequiredData()
    {
        return !string.IsNullOrWhiteSpace(OwnerFullName) &&
               !string.IsNullOrWhiteSpace(Address) &&
               !string.IsNullOrWhiteSpace(PostalCode) &&
               !string.IsNullOrWhiteSpace(City) &&
               !string.IsNullOrWhiteSpace(TaxNumber) &&
               !string.IsNullOrWhiteSpace(Email) &&
               !string.IsNullOrWhiteSpace(BankName) &&
               !string.IsNullOrWhiteSpace(BankAccount);
    }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(TaxNumber) && string.IsNullOrWhiteSpace(VatId))
        {
            yield return new ValidationResult(
                "Bitte Steuernummer oder USt-IdNr. angeben.",
                new[] { nameof(TaxNumber), nameof(VatId) });
        }
    }
}

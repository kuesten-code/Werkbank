using System.ComponentModel.DataAnnotations;
using Kuestencode.Core.Enums;
using Kuestencode.Core.Localization;

namespace Kuestencode.Core.Models;

/// <summary>
/// Represents a customer entity.
/// </summary>
public class Customer : BaseEntity
{
    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.KundennummerIstErforderlich))]
    [MaxLength(20)]
    public string CustomerNumber { get; set; } = string.Empty;

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.NameIstErforderlich))]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.AdresseIstErforderlich))]
    [MaxLength(500)]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.PLZIstErforderlich))]
    [MaxLength(10)]
    public string PostalCode { get; set; } = string.Empty;

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.StadtIstErforderlich))]
    [MaxLength(100)]
    public string City { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Country { get; set; } = "Deutschland";

    [EmailAddress(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.UngueltigeEmailAdresse))]
    [MaxLength(100)]
    public string? Email { get; set; }

    [MaxLength(50)]
    public string? Phone { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    /// <summary>
    /// Custom salutation for this customer (e.g. "Sehr geehrter Herr Müller,").
    /// If empty, the default salutation from company settings will be used.
    /// </summary>
    [MaxLength(200)]
    public string? Salutation { get; set; }

    /// <summary>
    /// Sprache, in der dieser Kunde Rechnungen, Angebote, Tätigkeitsnachweise und E-Mails erhält.
    /// </summary>
    public DocumentLanguage DocumentLanguage { get; set; } = DocumentLanguage.German;

    /// <summary>
    /// Returns the full formatted address.
    /// </summary>
    public string GetFormattedAddress()
    {
        return $"{Address}\n{PostalCode} {City}\n{Country}";
    }
}

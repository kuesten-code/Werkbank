using System.ComponentModel.DataAnnotations;
using Kuestencode.Core.Validation;
using Kuestencode.Core.Localization;

namespace Kuestencode.Core.Models;

/// <summary>
/// Value object representing bank account information.
/// </summary>
public class BankAccount
{
    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.BanknameIstErforderlich))]
    [MaxLength(100)]
    public string BankName { get; set; } = string.Empty;

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.IBANIstErforderlich))]
    [Iban]
    [MaxLength(50)]
    public string Iban { get; set; } = string.Empty;

    [MaxLength(11)]
    public string? Bic { get; set; }

    [MaxLength(200)]
    public string? AccountHolder { get; set; }
}

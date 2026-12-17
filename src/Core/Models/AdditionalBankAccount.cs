using System.ComponentModel.DataAnnotations;
using Kuestencode.Core.Validation;
using Kuestencode.Core.Localization;

namespace Kuestencode.Core.Models;

public class AdditionalBankAccount
{
    public int Id { get; set; }
    public int CompanyId { get; set; }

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

    public int SortOrder { get; set; }
}

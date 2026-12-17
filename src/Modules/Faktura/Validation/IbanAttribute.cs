using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Kuestencode.Core.Localization;

namespace Kuestencode.Faktura.Validation;

public class IbanAttribute : ValidationAttribute
{
    private static readonly Regex IbanRegex = new Regex(@"^DE\d{20}$", RegexOptions.Compiled);

    public IbanAttribute()
    {
        ErrorMessageResourceType = typeof(ValidationMessages);
        ErrorMessageResourceName = nameof(ValidationMessages.UngueltigeIBANFormatDE20Ziffern);
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value == null || string.IsNullOrWhiteSpace(value.ToString()))
        {
            return ValidationResult.Success;
        }

        var iban = value.ToString()!.Replace(" ", "").ToUpper();

        if (!IbanRegex.IsMatch(iban))
        {
            return new ValidationResult(ErrorMessageString);
        }

        return ValidationResult.Success;
    }
}

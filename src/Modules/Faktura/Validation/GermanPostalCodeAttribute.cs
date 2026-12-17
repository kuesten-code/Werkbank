using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Kuestencode.Core.Localization;

namespace Kuestencode.Faktura.Validation;

public class GermanPostalCodeAttribute : ValidationAttribute
{
    private static readonly Regex PostalCodeRegex = new Regex(@"^\d{5}$", RegexOptions.Compiled);

    public GermanPostalCodeAttribute()
    {
        ErrorMessageResourceType = typeof(ValidationMessages);
        ErrorMessageResourceName = nameof(ValidationMessages.DiePostleitzahlMussAus5ZiffernBestehen);
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value == null || string.IsNullOrWhiteSpace(value.ToString()))
        {
            return ValidationResult.Success;
        }

        var postalCode = value.ToString()!;

        if (!PostalCodeRegex.IsMatch(postalCode))
        {
            return new ValidationResult(ErrorMessageString);
        }

        return ValidationResult.Success;
    }
}

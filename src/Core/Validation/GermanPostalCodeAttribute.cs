using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Kuestencode.Core.Localization;

namespace Kuestencode.Core.Validation;

/// <summary>
/// Validates German postal codes (5 digits).
/// </summary>
public partial class GermanPostalCodeAttribute : ValidationAttribute
{
    [GeneratedRegex(@"^\d{5}$", RegexOptions.Compiled)]
    private static partial Regex PostalCodeRegex();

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

        if (!PostalCodeRegex().IsMatch(postalCode))
        {
            return new ValidationResult(ErrorMessageString);
        }

        return ValidationResult.Success;
    }
}

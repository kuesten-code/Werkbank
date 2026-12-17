using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Kuestencode.Core.Localization;

namespace Kuestencode.Core.Validation;

/// <summary>
/// Validates customer number format (K + 5 digits, e.g., K00001).
/// </summary>
public partial class CustomerNumberAttribute : ValidationAttribute
{
    [GeneratedRegex(@"^K\d{5}$", RegexOptions.Compiled)]
    private static partial Regex CustomerNumberRegex();

    public CustomerNumberAttribute()
    {
        ErrorMessageResourceType = typeof(ValidationMessages);
        ErrorMessageResourceName = nameof(ValidationMessages.DieKundennummerMussImFormatK00001Sein);
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value == null || string.IsNullOrWhiteSpace(value.ToString()))
        {
            return new ValidationResult(ValidationMessages.KundennummerIstErforderlich);
        }

        var customerNumber = value.ToString()!;

        if (!CustomerNumberRegex().IsMatch(customerNumber))
        {
            return new ValidationResult(ErrorMessageString);
        }

        return ValidationResult.Success;
    }

    /// <summary>
    /// Generates the next customer number based on the current highest number.
    /// </summary>
    public static string GenerateNext(int currentHighest)
    {
        return $"K{(currentHighest + 1):D5}";
    }
}

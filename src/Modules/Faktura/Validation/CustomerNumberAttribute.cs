using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Kuestencode.Core.Localization;

namespace Kuestencode.Faktura.Validation;

public class CustomerNumberAttribute : ValidationAttribute
{
    private static readonly Regex CustomerNumberRegex = new Regex(@"^K\d{5}$", RegexOptions.Compiled);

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

        if (!CustomerNumberRegex.IsMatch(customerNumber))
        {
            return new ValidationResult(ErrorMessageString);
        }

        return ValidationResult.Success;
    }
}

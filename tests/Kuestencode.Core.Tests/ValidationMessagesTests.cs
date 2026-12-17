using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using FluentAssertions;
using Kuestencode.Core.Localization;
using Kuestencode.Core.Models;
using Kuestencode.Core.Validation;
using Xunit;

namespace Kuestencode.Core.Tests;

public class ValidationMessagesTests
{
    private static readonly CultureInfo German = new("de-DE");
    private static readonly CultureInfo English = new("en-DE");

    private static T InCulture<T>(CultureInfo culture, Func<T> action)
    {
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = culture;
        try
        {
            return action();
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    public static TheoryData<string> AllMessages()
    {
        var data = new TheoryData<string>();
        foreach (var property in typeof(ValidationMessages).GetProperties(BindingFlags.Public | BindingFlags.Static))
            data.Add(property.Name);
        return data;
    }

    private static string Message(string propertyName) =>
        (string)typeof(ValidationMessages).GetProperty(propertyName)!.GetValue(null)!;

    [Theory]
    [MemberData(nameof(AllMessages))]
    public void JedeMeldung_HatEineEnglischeUebersetzung(string propertyName)
    {
        var german = InCulture(German, () => Message(propertyName));
        var english = InCulture(English, () => Message(propertyName));

        german.Should().NotBeNullOrWhiteSpace();
        english.Should().NotBeNullOrWhiteSpace().And.NotBe(german);
    }

    [Fact]
    public void Meldung_FolgtDerOberflaechensprache()
    {
        InCulture(German, () => ValidationMessages.NameIstErforderlich).Should().Be("Name ist erforderlich");
        InCulture(English, () => ValidationMessages.NameIstErforderlich).Should().Be("Name is required");
    }

    [Fact]
    public void RequiredAnModel_LiefertMeldungInDerOberflaechensprache()
    {
        var required = typeof(Customer).GetProperty(nameof(Customer.Name))!.GetCustomAttribute<RequiredAttribute>()!;

        InCulture(German, () => required.FormatErrorMessage("Name")).Should().Be("Name ist erforderlich");
        InCulture(English, () => required.FormatErrorMessage("Name")).Should().Be("Name is required");
    }

    [Fact]
    public void EigenesAttribut_UngueltigerWert_LiefertUebersetzteMeldung()
    {
        var context = new ValidationContext(new object()) { MemberName = "Iban" };
        var attribute = new IbanAttribute();

        InCulture(German, () => attribute.GetValidationResult("XX00", context)!.ErrorMessage)
            .Should().Be("Ungültige IBAN (Format: DE + 20 Ziffern)");
        InCulture(English, () => attribute.GetValidationResult("XX00", context)!.ErrorMessage)
            .Should().Be("Invalid IBAN (format: DE + 20 digits)");
    }

    [Fact]
    public void Kundennummer_Leer_LiefertUebersetztePflichtmeldung()
    {
        var context = new ValidationContext(new object()) { MemberName = "CustomerNumber" };
        var attribute = new CustomerNumberAttribute();

        InCulture(English, () => attribute.GetValidationResult("", context)!.ErrorMessage)
            .Should().Be("Customer number is required");
    }
}

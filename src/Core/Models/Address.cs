using System.ComponentModel.DataAnnotations;
using Kuestencode.Core.Localization;

namespace Kuestencode.Core.Models;

/// <summary>
/// Value object representing a postal address.
/// Can be used for both company and customer addresses.
/// </summary>
public class Address
{
    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.AdresseIstErforderlich))]
    [MaxLength(500)]
    public string Street { get; set; } = string.Empty;

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.PLZIstErforderlich))]
    [MaxLength(10)]
    public string PostalCode { get; set; } = string.Empty;

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.StadtIstErforderlich))]
    [MaxLength(100)]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.LandIstErforderlich))]
    [MaxLength(100)]
    public string Country { get; set; } = "Deutschland";

    /// <summary>
    /// Returns the full formatted address.
    /// </summary>
    public string GetFormattedAddress()
    {
        return $"{Street}\n{PostalCode} {City}\n{Country}";
    }

    /// <summary>
    /// Returns a single-line formatted address.
    /// </summary>
    public string GetSingleLineAddress()
    {
        return $"{Street}, {PostalCode} {City}, {Country}";
    }
}

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Kuestencode.Core.Localization;

namespace Kuestencode.Faktura.Models;

public class InvoiceItem
{
    public int Id { get; set; }

    [Required]
    public int InvoiceId { get; set; }

    public int Position { get; set; }

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.BeschreibungIstErforderlich))]
    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? Unit { get; set; }

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.MengeIstErforderlich))]
    [Column(TypeName = "decimal(18,3)")]
    public decimal Quantity { get; set; }

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.EinzelpreisIstErforderlich))]
    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitPrice { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal VatRate { get; set; } = 0;

    public bool IsHeader { get; set; } = false;

    // Navigation Properties
    public Invoice Invoice { get; set; } = null!;

    // Computed Properties
    [NotMapped]
    public decimal TotalNet => IsHeader ? 0 : Math.Round(Quantity * UnitPrice, 2, MidpointRounding.AwayFromZero);

    [NotMapped]
    public decimal TotalVat => IsHeader ? 0 : Math.Round(TotalNet * VatRate / 100, 2, MidpointRounding.AwayFromZero);

    [NotMapped]
    public decimal TotalGross => TotalNet + TotalVat;
}

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Kuestencode.Werkbank.Recepta.Domain.Enums;
using Kuestencode.Core.Localization;

namespace Kuestencode.Werkbank.Recepta.Domain.Entities;

/// <summary>
/// Ein Beleg (Eingangsrechnung) in der Eingangsrechnungsverwaltung.
/// </summary>
public class Document
{
    public Guid Id { get; set; }

    /// <summary>
    /// Interne Belegnummer.
    /// </summary>
    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.BelegnummerIstErforderlich))]
    [MaxLength(50)]
    public string DocumentNumber { get; set; } = string.Empty;

    /// <summary>
    /// Referenz zum Lieferanten.
    /// </summary>
    public Guid SupplierId { get; set; }

    /// <summary>
    /// Rechnungsnummer des Lieferanten.
    /// </summary>
    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.RechnungsnummerIstErforderlich))]
    [MaxLength(100)]
    public string InvoiceNumber { get; set; } = string.Empty;

    /// <summary>
    /// Rechnungsdatum.
    /// </summary>
    public DateOnly InvoiceDate { get; set; }

    /// <summary>
    /// Optionales Fälligkeitsdatum.
    /// </summary>
    public DateOnly? DueDate { get; set; }

    /// <summary>
    /// Datum der Zahlung (relevant für EÜR: Zufluss-/Abflussprinzip).
    /// </summary>
    public DateOnly? PaidDate { get; set; }

    /// <summary>
    /// Nettobetrag zu 19% MwSt.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal AmountNet19 { get; set; }

    /// <summary>
    /// MwSt-Betrag zu 19%.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal AmountTax19 { get; set; }

    /// <summary>
    /// Nettobetrag zu 7% MwSt.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal AmountNet7 { get; set; }

    /// <summary>
    /// MwSt-Betrag zu 7%.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal AmountTax7 { get; set; }

    /// <summary>
    /// Betrag ohne MwSt (0% — steuerfrei oder Kleinunternehmer).
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal AmountNet0 { get; set; }

    /// <summary>
    /// Gesamter Nettobetrag (Summe aller Steuer-Buckets).
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal AmountNet { get; set; }

    /// <summary>
    /// Effektiver Steuersatz in Prozent (für Zuteilungsberechnung).
    /// </summary>
    [Column(TypeName = "decimal(5,2)")]
    public decimal TaxRate { get; set; }

    /// <summary>
    /// Gesamter Steuerbetrag.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal AmountTax { get; set; }

    /// <summary>
    /// Bruttobetrag.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal AmountGross { get; set; }

    /// <summary>
    /// Kategorie des Belegs.
    /// </summary>
    public DocumentCategory Category { get; set; } = DocumentCategory.Other;

    /// <summary>
    /// Status des Belegs.
    /// </summary>
    public DocumentStatus Status { get; set; } = DocumentStatus.Draft;

    /// <summary>
    /// Gibt an, ob der Beleg bereits als Rechnungsanhang in Faktura verwendet wurde.
    /// </summary>
    public bool HasBeenAttached { get; set; }

    /// <summary>
    /// OCR-Rohtext aus dem gescannten Dokument.
    /// </summary>
    public string? OcrRawText { get; set; }

    /// <summary>
    /// Skonto-Prozentsatz (z. B. 2,00 für 2 %). Null = kein Skonto vereinbart.
    /// </summary>
    [Column(TypeName = "decimal(5,2)")]
    public decimal? SkontoPercent { get; set; }

    /// <summary>
    /// Zahlungsziel für Skonto in Tagen ab Rechnungsdatum. Null = kein Skonto vereinbart.
    /// </summary>
    public int? SkontoDays { get; set; }

    /// <summary>
    /// Gibt an, ob Skonto tatsächlich angewendet wurde (manuell gesetzt).
    /// </summary>
    public bool SkontoApplied { get; set; }

    /// <summary>
    /// Manuell eingegebener Skontobetrag. Überschreibt die Prozent-Berechnung wenn gesetzt.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal? SkontoAmountOverride { get; set; }

    /// <summary>
    /// Optionale Notizen.
    /// </summary>
    [MaxLength(2000)]
    public string? Notes { get; set; }

    // Timestamps
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Navigation Properties
    public Supplier Supplier { get; set; } = null!;
    public List<DocumentFile> Files { get; set; } = new();
    public List<DocumentProjectAllocation> ProjectAllocations { get; set; } = new();
    public List<DocumentPayment> Payments { get; set; } = new();

    // Berechnete Eigenschaften

    /// <summary>
    /// Prüft, ob der Beleg bearbeitet werden kann.
    /// </summary>
    [NotMapped]
    public bool IsEditable => Status == DocumentStatus.Draft;

    [NotMapped]
    public decimal TotalPaid => Payments?.Sum(p => p.Amount) ?? 0;

    [NotMapped]
    public decimal RemainingAmount => AmountGross - TotalPaid;

    /// <summary>
    /// Prüft, ob der Beleg überfällig ist.
    /// </summary>
    [NotMapped]
    public bool IsOverdue => DueDate.HasValue
        && DateOnly.FromDateTime(DateTime.UtcNow) > DueDate.Value
        && Status != DocumentStatus.Paid
        && Status != DocumentStatus.PartiallyPaid;

    /// <summary>
    /// Letzter Tag, an dem Skonto noch gilt. Null wenn kein Skonto hinterlegt.
    /// </summary>
    [NotMapped]
    public DateOnly? SkontoDeadline => SkontoDays.HasValue
        ? InvoiceDate.AddDays(SkontoDays.Value)
        : null;

    /// <summary>
    /// Absoluter Skontobetrag. Nutzt SkontoAmountOverride wenn gesetzt, sonst AmountGross × SkontoPercent / 100.
    /// Null wenn weder Override noch Prozentsatz hinterlegt.
    /// </summary>
    [NotMapped]
    public decimal? SkontoAmount => SkontoAmountOverride
        ?? (SkontoPercent.HasValue ? Math.Round(Math.Abs(AmountGross) * SkontoPercent.Value / 100, 2) : null);
}

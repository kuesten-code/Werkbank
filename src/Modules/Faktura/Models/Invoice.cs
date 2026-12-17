using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Kuestencode.Core.Enums;
using Kuestencode.Core.Models;
using Kuestencode.Core.Localization;

namespace Kuestencode.Faktura.Models;

public class Invoice
{
    public int Id { get; set; }

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.RechnungsnummerIstErforderlich))]
    [MaxLength(20)]
    public string InvoiceNumber { get; set; } = string.Empty;

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.RechnungsdatumIstErforderlich))]
    public DateTime InvoiceDate { get; set; }

    public DateTime? ServicePeriodStart { get; set; }

    public DateTime? ServicePeriodEnd { get; set; }

    public DateTime? DueDate { get; set; }

    /// <summary>
    /// Nach einer Teilzahlung vereinbartes Zahlungsziel. Bleibt bewusst getrennt von <see cref="DueDate"/>,
    /// damit das gedruckte/versendete Dokument unverändert bleibt (GoBD).
    /// </summary>
    public DateTime? RevisedDueDate { get; set; }

    [NotMapped]
    public DateTime? EffectiveDueDate => RevisedDueDate ?? DueDate;

    [Required]
    public int CustomerId { get; set; }

    public int? ProjectId { get; set; }

    [MaxLength(2000)]
    public string? Notes { get; set; }

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;

    public DateTime? PaidDate { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    // Email Tracking
    public DateTime? EmailSentAt { get; set; }

    [MaxLength(200)]
    public string? EmailSentTo { get; set; }

    public int EmailSendCount { get; set; } = 0;

    [MaxLength(500)]
    public string? EmailCcRecipients { get; set; }

    [MaxLength(500)]
    public string? EmailBccRecipients { get; set; }

    // Print Tracking
    public DateTime? PrintedAt { get; set; }

    public int PrintCount { get; set; } = 0;

    // Discount
    public DiscountType DiscountType { get; set; } = DiscountType.None;
    public decimal? DiscountValue { get; set; }

    // Skonto ist ein Zahlungsangebot und ändert den Belegbetrag nicht; Prozent beziehen sich auf den Zahlbetrag
    public DiscountType SkontoType { get; set; } = DiscountType.None;
    public decimal? SkontoValue { get; set; }
    public int? SkontoDays { get; set; }

    /// <summary>
    /// Rechnung: Kunde hat skontiert gezahlt. Gutschrift: Skonto der Bezugsrechnung wird anteilig nicht erstattet,
    /// siehe <see cref="AdoptGrantedSkonto"/>.
    /// </summary>
    public bool SkontoApplied { get; set; }

    // Tax Mode
    public bool IsReverseCharge { get; set; } = false;

    /// <summary>
    /// Offener Posten aus dem Vorsystem: Beleg ist das hochgeladene Original-PDF (eingefrorener Snapshot),
    /// die einzige Position bildet nur die Summen ab. Faktura erzeugt dafür kein eigenes PDF/XRechnung.
    /// </summary>
    public bool IsImported { get; set; }

    public InvoiceType Type { get; set; } = InvoiceType.Invoice;

    public int? RelatedInvoiceId { get; set; }

    // Storno
    public DateTime? CancelledAt { get; set; }

    [MaxLength(500)]
    public string? CancellationReason { get; set; }

    /// <summary>
    /// Rechnungen außerhalb des Draft-Status sind unveränderlich (GoBD) — Korrektur nur über
    /// Gutschrift oder Storno, siehe <see cref="Services.InvoiceService.UpdateAsync"/>.
    /// </summary>
    [NotMapped]
    public bool IsLocked => Status != InvoiceStatus.Draft;

    // Eine Altrechnung ist eine Erfassung, kein von Faktura ausgestellter Beleg — Tippfehler müssen sich durch
    // Löschen und Neuerfassen korrigieren lassen, da die Rechnungsnummer sonst dauerhaft belegt bliebe
    [NotMapped]
    public bool IsDeletable => !IsLocked || (IsImported && Payments.Count == 0);

    // Navigation Properties
    // Customer ist in einem anderen Schema (host) - wird separat geladen
    [NotMapped]
    public Customer? Customer { get; set; }

    // Projektname aus Acta - wird separat geladen
    [NotMapped]
    public string? ProjectName { get; set; }

    // Bezugsrechnung bei Gutschriften - wird separat geladen
    [NotMapped]
    public Invoice? RelatedInvoice { get; set; }

    [NotMapped]
    public string DocumentLabel
    {
        get
        {
            var t = DocumentLocalizer.For(DocumentLanguage);
            return Type == InvoiceType.CreditNote ? t["Gutschrift"] : t["Rechnung"];
        }
    }

    // Verschickte Rechnungen sind als PDF eingefroren – ein späterer Sprachwechsel am Kunden ändert sie nicht mehr
    [NotMapped]
    public DocumentLanguage DocumentLanguage => Customer?.DocumentLanguage ?? DocumentLanguage.German;

    // Gutschriften tragen negative Positionen und Zahlungen; absoluter Rabatt und Abschläge werden als
    // positive Beträge erfasst und erst hier mit dem Belegvorzeichen verrechnet
    [NotMapped]
    public int DocumentSign => Type == InvoiceType.CreditNote ? -1 : 1;

    public List<InvoiceItem> Items { get; set; } = new();
    public List<DownPayment> DownPayments { get; set; } = new();
    public List<InvoiceAttachment> Attachments { get; set; } = new();
    public List<InvoicePayment> Payments { get; set; } = new();

    // Computed Properties
    [NotMapped]
    public decimal TotalNet => Items.Sum(i => i.TotalNet);

    [NotMapped]
    public decimal DiscountAmount
    {
        get
        {
            if (DiscountType == DiscountType.None || !DiscountValue.HasValue)
                return 0;

            if (DiscountType == DiscountType.Percentage)
                return TotalNet * (DiscountValue.Value / 100);

            return DocumentSign * DiscountValue.Value;
        }
    }

    [NotMapped]
    public decimal TotalNetAfterDiscount => TotalNet - DiscountAmount;

    [NotMapped]
    public decimal DiscountRatio => TotalNet == 0 ? 0 : TotalNetAfterDiscount / TotalNet;

    [NotMapped]
    public decimal TotalVat => Items.Sum(i => i.TotalVat) * DiscountRatio;

    [NotMapped]
    public decimal TotalGross => TotalNetAfterDiscount + TotalVat;

    /// <summary>
    /// MwSt je Steuersatz (§14 Abs. 4 Nr. 8 UStG), Rabatt anteilig wie in <see cref="TotalVat"/> verteilt.
    /// </summary>
    [NotMapped]
    public IReadOnlyList<VatGroup> VatBreakdown
    {
        get
        {
            var discountRatio = DiscountRatio;
            return Items
                .Where(i => !i.IsHeader)
                .GroupBy(i => i.VatRate)
                .OrderByDescending(g => g.Key)
                .Select(g => new VatGroup(
                    g.Key,
                    g.Sum(i => i.TotalNet),
                    g.Sum(i => i.TotalNet) * discountRatio,
                    g.Sum(i => i.TotalVat) * discountRatio))
                .ToList();
        }
    }

    [NotMapped]
    public decimal TotalDownPayments => DocumentSign * (DownPayments?.Sum(d => d.Amount) ?? 0);

    [NotMapped]
    public decimal AmountDue => TotalGross - TotalDownPayments;

    [NotMapped]
    public DateTime? SkontoDeadline => SkontoDays.HasValue ? InvoiceDate.Date.AddDays(SkontoDays.Value) : null;

    // Abschläge wurden bereits über die Abschlagsrechnungen bezahlt und dort ggf. skontiert
    [NotMapped]
    public decimal SkontoAmount
    {
        get
        {
            if (SkontoType == DiscountType.None || !SkontoValue.HasValue)
                return 0;

            if (SkontoType == DiscountType.Percentage)
                return Math.Round(AmountDue * SkontoValue.Value / 100, 2);

            return DocumentSign * SkontoValue.Value;
        }
    }

    [NotMapped]
    public decimal AmountDueWithSkonto => AmountDue - SkontoAmount;

    [NotMapped]
    public decimal GrantedSkonto => SkontoApplied ? SkontoAmount : 0;

    [NotMapped]
    public decimal SettlementAmount => AmountDue - GrantedSkonto;

    // Rechnungen weisen Skonto nur als Angebot aus (GoBD: Beleg bleibt nach der Zahlung unverändert),
    // Gutschriften ziehen das bereits gewährte Skonto der Bezugsrechnung direkt ab
    [NotMapped]
    public decimal DocumentAmount => Type == InvoiceType.CreditNote ? SettlementAmount : AmountDue;

    [NotMapped]
    public decimal TotalPaid => Payments?.Sum(p => p.Amount) ?? 0;

    // Abschläge wurden bereits über die Abschlagsrechnungen bezahlt — offen ist nur der Rest von "Zu zahlen"
    [NotMapped]
    public decimal RemainingAmount => SettlementAmount - TotalPaid;

    // Wie in Saldo (§11 EStG): Zahlungen sind brutto, der Netto-Anteil wird im Verhältnis zum Rechnungsbrutto umgelegt
    [NotMapped]
    public decimal TotalPaidNet => TotalGross == 0 ? 0 : TotalNetAfterDiscount * TotalPaid / TotalGross;

    // Der Kunde hat nur den skontierten Betrag gezahlt. Als Prozentsatz übernommen, damit Teilgutschriften anteilig
    // gemindert werden; sechs Nachkommastellen halten den Rundungsfehler bei absolutem Skonto unter einem Cent
    public void AdoptGrantedSkonto(Invoice? relatedInvoice)
    {
        SkontoDays = null;

        if (relatedInvoice == null || relatedInvoice.GrantedSkonto == 0 || relatedInvoice.AmountDue == 0)
        {
            SkontoType = DiscountType.None;
            SkontoValue = null;
            SkontoApplied = false;
            return;
        }

        SkontoType = DiscountType.Percentage;
        SkontoValue = Math.Round(relatedInvoice.GrantedSkonto / relatedInvoice.AmountDue * 100, 6);
        SkontoApplied = true;
    }
}

public record VatGroup(decimal Rate, decimal LineNet, decimal NetAfterDiscount, decimal Vat);

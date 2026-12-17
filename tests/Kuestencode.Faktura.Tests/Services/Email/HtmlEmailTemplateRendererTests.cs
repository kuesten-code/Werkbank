using FluentAssertions;
using Kuestencode.Core.Models;
using Kuestencode.Faktura.Models;
using Kuestencode.Faktura.Services.Email;
using Xunit;
using Kuestencode.Core.Enums;

namespace Kuestencode.Faktura.Tests.Services.Email;

public class HtmlEmailTemplateRendererTests
{
    private readonly HtmlEmailTemplateRenderer _renderer = new();

    private static Invoice MakeInvoice(
        DiscountType discountType = DiscountType.None,
        decimal? discountValue = null,
        List<DownPayment>? downPayments = null,
        DateTime? dueDate = null) =>
        new()
        {
            InvoiceNumber = "R-2026-0001",
            InvoiceDate = new DateTime(2026, 3, 1),
            DueDate = dueDate,
            DiscountType = discountType,
            DiscountValue = discountValue,
            DownPayments = downPayments ?? [],
            Items = [new InvoiceItem { Quantity = 1, UnitPrice = 100, VatRate = 19 }]
        };

    private static Company MakeCompany(string? bic = null) =>
        new()
        {
            AccountHolder = "Max Mustermann",
            BankName = "Sparkasse",
            BankAccount = "DE89370400440532013000",
            Bic = bic
        };

    // ─── RenderContentHtml ────────────────────────────────────────────────────

    /// <summary>
    /// Security-Audit N2: Rechnungsnummer und Bankdaten sind Nutzereingaben und werden kodiert.
    /// </summary>
    [Fact]
    public void RenderContentHtml_MarkupInRechnungsnummerUndBankdaten_WirdKodiert()
    {
        var invoice = MakeInvoice();
        invoice.InvoiceNumber = "<script>x</script>";
        var company = MakeCompany(bic: "<b>BIC</b>");
        company.BankName = "Bank \"><img src=x>";

        var html = _renderer.RenderContentHtml(invoice, company);

        html.Should().NotContain("<script>").And.NotContain("<img").And.NotContain("<b>BIC");
        html.Should().Contain("&lt;script&gt;x&lt;/script&gt;");
    }

    [Fact]
    public void RenderContentHtml_OhneFaelligkeitsdatum_ZeigtSofortFaellig()
    {
        var html = _renderer.RenderContentHtml(MakeInvoice(), MakeCompany());

        html.Should().Contain("Sofort fällig");
    }

    [Fact]
    public void RenderContentHtml_MitFaelligkeitsdatum_ZeigtFormatiertesDatum()
    {
        var html = _renderer.RenderContentHtml(MakeInvoice(dueDate: new DateTime(2026, 3, 15)), MakeCompany());

        html.Should().Contain("15.03.2026");
    }

    [Fact]
    public void RenderContentHtml_OhneRabatt_ZeigtKeinenRabattHinweis()
    {
        var html = _renderer.RenderContentHtml(MakeInvoice(), MakeCompany());

        html.Should().NotContain("inkl. Rabatt");
    }

    [Fact]
    public void RenderContentHtml_MitProzentualemRabatt_ZeigtProzentwert()
    {
        var html = _renderer.RenderContentHtml(
            MakeInvoice(discountType: DiscountType.Percentage, discountValue: 10), MakeCompany());

        html.Should().Contain("inkl. Rabatt: 10%");
    }

    private static Invoice MakeSkontoInvoice()
    {
        var invoice = MakeInvoice();
        invoice.SkontoType = DiscountType.Percentage;
        invoice.SkontoValue = 2;
        invoice.SkontoDays = 10;
        return invoice;
    }

    [Fact]
    public void RenderContentHtml_MitSkonto_ZeigtSkontoAngebot()
    {
        var html = _renderer.RenderContentHtml(MakeSkontoInvoice(), MakeCompany());

        html.Should().Contain("<strong>Skonto:</strong>");
        html.Should().Contain("Bei Zahlung bis zum 11.03.2026 gewähren wir 2 % Skonto (2,38 €). Zahlbetrag dann: 116,62 €");
    }

    [Fact]
    public void RenderContentHtml_OhneSkonto_KeinSkontoHinweis()
    {
        _renderer.RenderContentHtml(MakeInvoice(), MakeCompany()).Should().NotContain("Skonto");
    }

    [Fact]
    public void RenderContentText_MitSkonto_ZeigtSkontoZeileNachFaelligkeit()
    {
        var text = _renderer.RenderContentText(MakeSkontoInvoice(), MakeCompany());

        text.Should().Contain("Fällig am:       Sofort fällig\nSkonto:          Bei Zahlung bis zum 11.03.2026");
    }

    [Fact]
    public void RenderContentText_OhneSkonto_KeinSkontoHinweis()
    {
        _renderer.RenderContentText(MakeInvoice(), MakeCompany()).Should().NotContain("Skonto");
    }

    [Fact]
    public void RenderContentHtml_GutschriftMitGewaehrtemSkonto_ZeigtErstattungsbetrag()
    {
        var creditNote = MakeInvoice();
        creditNote.Type = InvoiceType.CreditNote;
        creditNote.Items[0].UnitPrice = -100;
        creditNote.SkontoType = DiscountType.Percentage;
        creditNote.SkontoValue = 2;
        creditNote.SkontoApplied = true;

        _renderer.RenderContentHtml(creditNote, MakeCompany()).Should().Contain("-116,62 €");
    }

    [Fact]
    public void RenderContentHtml_MitAnzahlungen_ZeigtOffenenBetragStattGesamtbetrag()
    {
        var invoice = MakeInvoice(downPayments: [new DownPayment { Amount = 50 }]);

        var html = _renderer.RenderContentHtml(invoice, MakeCompany());

        // TotalGross = 119, davon 50 angezahlt -> AmountDue = 69
        html.Should().Contain("69,00");
        html.Should().NotContain("119,00");
    }

    [Fact]
    public void RenderContentHtml_OhneBic_ZeigtKeineBicZeile()
    {
        var html = _renderer.RenderContentHtml(MakeInvoice(), MakeCompany(bic: null));

        html.Should().NotContain("<strong>BIC:</strong>");
    }

    [Fact]
    public void RenderContentHtml_MitBic_ZeigtBicZeile()
    {
        var html = _renderer.RenderContentHtml(MakeInvoice(), MakeCompany(bic: "COBADEFFXXX"));

        html.Should().Contain("COBADEFFXXX");
    }

    // ─── RenderContentText ────────────────────────────────────────────────────

    [Fact]
    public void RenderContentText_EnthaeltRechnungsnummerUndBankverbindung()
    {
        var text = _renderer.RenderContentText(MakeInvoice(), MakeCompany());

        text.Should().Contain("R-2026-0001");
        text.Should().Contain("Sparkasse");
        text.Should().Contain("DE89370400440532013000");
    }

    // ─── ResolveGreeting ──────────────────────────────────────────────────────

    [Fact]
    public void ResolveGreeting_CustomMessageHatVorrang()
    {
        var invoice = MakeInvoice();
        invoice.Customer = new Customer { Salutation = "Sehr geehrte Frau Müller" };

        var greeting = _renderer.ResolveGreeting(invoice, "Individuelle Nachricht");

        greeting.Should().Be("Individuelle Nachricht");
    }

    [Fact]
    public void ResolveGreeting_OhneCustomMessage_NutztKundenAnrede()
    {
        var invoice = MakeInvoice();
        invoice.Customer = new Customer { Salutation = "Sehr geehrte Frau Müller" };

        var greeting = _renderer.ResolveGreeting(invoice, null);

        greeting.Should().Be("Sehr geehrte Frau Müller");
    }

    [Fact]
    public void ResolveGreeting_OhneCustomMessageUndOhneKundenAnrede_GibtNullZurueck()
    {
        var invoice = MakeInvoice();

        var greeting = _renderer.ResolveGreeting(invoice, null);

        greeting.Should().BeNull();
    }

    // ─── Belegsprache Englisch ────────────────────────────────────────────────

    private static Invoice MakeEnglishInvoice(DateTime? dueDate = null)
    {
        var invoice = MakeInvoice(DiscountType.Percentage, 10m, dueDate: dueDate);
        invoice.Customer = new Customer { Name = "Acme Ltd", DocumentLanguage = DocumentLanguage.English };
        return invoice;
    }

    [Fact]
    public void RenderContentHtml_Englisch_UebersetztBeschriftungenUndFormate()
    {
        var html = _renderer.RenderContentHtml(MakeEnglishInvoice(new DateTime(2026, 3, 15)), MakeCompany(bic: "COBADEFFXXX"));

        html.Should().ContainAll(
            "Please find attached invoice <strong>R-2026-0001</strong>.",
            "<strong>Invoice amount:</strong>", "€107.10", "incl. discount: 10%",
            "<strong>Invoice number:</strong>", "<strong>Invoice date:</strong>", "01/03/2026",
            "<strong>Due date:</strong>", "15/03/2026",
            "<strong>Bank details</strong>", "<strong>Account holder:</strong>", "<strong>Payment reference:</strong>",
            "You will find the invoice attached to this email as a PDF file.");
        html.Should().NotContainAny("Rechnungsbetrag", "anbei", "Bankverbindung");
    }

    [Fact]
    public void RenderContentText_Englisch_BuendigeWertespalte()
    {
        var text = _renderer.RenderContentText(MakeEnglishInvoice(), MakeCompany());

        text.Should().StartWith("Please find attached invoice R-2026-0001.\n\nINVOICE DETAILS:\n----------------\n");
        text.Should().Contain("Invoice amount:  €107.10\n  (incl. discount: 10%)\n");
        text.Should().Contain("Due date:        Due immediately\n");
        text.Should().Contain("BANK DETAILS:\n-------------\nAccount holder:  Max Mustermann\n");
        text.Should().Contain("Payment reference: R-2026-0001\n");
        text.Should().EndWith("You will find the invoice attached to this email as a PDF file.");
    }

    [Fact]
    public void RenderContentHtml_AbsoluterRabatt_ZeigtBetragInBelegwaehrung()
    {
        var invoice = MakeInvoice(DiscountType.Absolute, 5m);
        invoice.Customer = new Customer { DocumentLanguage = DocumentLanguage.English };

        _renderer.RenderContentHtml(invoice, MakeCompany()).Should().Contain("incl. discount: €5.00");
    }
}

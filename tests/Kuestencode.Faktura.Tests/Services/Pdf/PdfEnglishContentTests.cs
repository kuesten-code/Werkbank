using FluentAssertions;
using Kuestencode.Core.Enums;
using Kuestencode.Core.Models;
using Kuestencode.Faktura.Models;
using Kuestencode.Faktura.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Kuestencode.Faktura.Data;
using Kuestencode.Shared.ApiClients;
using Kuestencode.Shared.Contracts.Host;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Kuestencode.Faktura.Tests.Services.Pdf;

/// <summary>
/// Rechnungen an Kunden mit Belegsprache Englisch: Texte, Zahlen- und Datumsformate sowie die
/// englischen Fassungen der Firmentexte – über alle Layouts.
/// </summary>
public class PdfEnglishContentTests : IClassFixture<FakturaWebApplicationFactory>
{
    private readonly FakturaWebApplicationFactory _factory;

    public PdfEnglishContentTests(FakturaWebApplicationFactory factory)
    {
        _factory = factory;
    }

    public static TheoryData<PdfLayout> Layouts => new() { PdfLayout.Klar, PdfLayout.Strukturiert, PdfLayout.Betont };

    private static Company MakeCompany(PdfLayout layout, bool kleinunternehmer = false) => new()
    {
        OwnerFullName = "Erika Musterfrau",
        Address = "Hafenstraße 1",
        PostalCode = "20457",
        City = "Hamburg",
        BankName = "VR Bank Nord eG",
        BankAccount = "DE23217635420032798824",
        Email = "info@kuestencode.de",
        VatId = "DE123456789",
        IsKleinunternehmer = kleinunternehmer,
        PdfLayout = layout
    };

    private static Invoice MakeInvoice(DocumentLanguage language = DocumentLanguage.English, decimal vatRate = 19) => new()
    {
        InvoiceNumber = "R-2026-0042",
        InvoiceDate = new DateTime(2026, 3, 15),
        DueDate = new DateTime(2026, 3, 29),
        ServicePeriodStart = new DateTime(2026, 3, 1),
        ServicePeriodEnd = new DateTime(2026, 3, 14),
        CustomerId = 1,
        Customer = new Customer { Name = "Acme Ltd", Address = "1 King Street", City = "London", PostalCode = "EC2V 8AU", DocumentLanguage = language },
        Items = [new InvoiceItem { Description = "Consulting", Quantity = 2, UnitPrice = 100m, VatRate = vatRate }]
    };

    private string Render(Invoice invoice, Company company)
    {
        using var scope = _factory.Services.CreateScope();
        var bytes = scope.ServiceProvider.GetRequiredService<IPdfGeneratorService>().GeneratePdfWithCompany(invoice, company);
        return TestPdf.Text(bytes);
    }

    [Theory]
    [MemberData(nameof(Layouts))]
    public void Rechnung_IstKomplettEnglischMitEnglischenFormaten(PdfLayout layout)
    {
        var text = Render(MakeInvoice(), MakeCompany(layout));

        text.Should().ContainAll(
            "R-2026-0042", "Date: 15/03/2026", "Due: 29/03/2026",
            "Dear Sir or Madam,", "We hereby invoice you for the following services:",
            "Item", "Description", "Quantity", "Unit price", "Total price",
            "Net total:", "VAT (19%):", "€38.00", "Gross total:", "€238.00",
            "Please transfer the amount by 29/03/2026 to the following account:",
            "Bank: VR Bank Nord eG", "Account holder: Erika Musterfrau", "Payment reference: R-2026-0042",
            "QR code for bank transfer", "Thank you for your business!",
            "VAT ID: DE123456789", "IBAN: DE23217635420032798824");
        text.Should().NotContainAny("Rechnung ", "Datum:", "Nettosumme", "Bitte überweisen", "Vielen Dank", "238,00 €");
    }

    [Fact]
    public void Rechnung_KlarZeigtLeistungszeitraumUndRechnungstitelEnglisch()
    {
        var text = Render(MakeInvoice(), MakeCompany(PdfLayout.Klar));

        text.Should().Contain("Invoice R-2026-0042");
        text.Should().Contain("Service period:").And.Contain("01/03/2026 - 14/03/2026");
    }

    [Fact]
    public void Rechnung_BetontSchreibtDenTitelInGrossbuchstaben()
    {
        Render(MakeInvoice(), MakeCompany(PdfLayout.Betont)).Should().Contain("INVOICE R-2026-0042");
    }

    [Theory]
    [MemberData(nameof(Layouts))]
    public void Kleinunternehmer_EnglischerParagraph19Hinweis(PdfLayout layout)
    {
        var text = Render(MakeInvoice(vatRate: 0), MakeCompany(layout, kleinunternehmer: true));

        text.Should().Contain("VAT (0%, Section 19 UStG):");
        text.Should().Contain("No VAT is charged pursuant to Section 19 UStG (small business regulation).");
    }

    [Theory]
    [MemberData(nameof(Layouts))]
    public void ReverseCharge_EnglischerHinweis(PdfLayout layout)
    {
        var invoice = MakeInvoice(vatRate: 0);
        invoice.IsReverseCharge = true;

        var text = Render(invoice, MakeCompany(layout));

        text.Should().Contain("VAT (0%, Section 13b UStG):");
        text.Should().Contain("Reverse charge: the recipient of the service is liable for VAT pursuant to Section 13b UStG");
    }

    [Theory]
    [MemberData(nameof(Layouts))]
    public void Gutschrift_EnglischeBezeichnungen(PdfLayout layout)
    {
        var invoice = MakeInvoice();
        invoice.Type = InvoiceType.CreditNote;
        invoice.Items[0].UnitPrice = -100m;

        var text = Render(invoice, MakeCompany(layout));

        text.Should().Contain("Credit note").And.Contain("Credit note amount:").And.Contain("€238.00");
        text.Should().Contain("We hereby credit you with the following items:");
    }

    [Fact]
    public void RabattUndSkonto_EnglischFormatiert()
    {
        var invoice = MakeInvoice();
        invoice.DiscountType = DiscountType.Percentage;
        invoice.DiscountValue = 10;
        invoice.SkontoType = DiscountType.Percentage;
        invoice.SkontoValue = 2m;
        invoice.SkontoDays = 10;

        var text = Render(invoice, MakeCompany(PdfLayout.Klar));

        text.Should().Contain("Discount (10%):").And.Contain("-€20.00").And.Contain("Subtotal:");
        text.Should().Contain("For payment by 25/03/2026, we grant a 2% early payment discount (€4.28).");
    }

    [Fact]
    public void Abschlag_EnglischeAbschlagstabelle()
    {
        var invoice = MakeInvoice();
        invoice.DownPayments.Add(new DownPayment { Description = "Abschlag 1", Amount = 100m, NetAmount = 84.03m, VatRate = 19 });

        var text = Render(invoice, MakeCompany(PdfLayout.Klar));

        // Die Bezeichnung bricht in der schmalen Tabellenspalte nach "(19%" um
        text.Should().ContainAll("Progress invoices", "Total invoice amount", "Progress invoice 1 (19%", "Amount due:", "€138.00");
    }

    [Fact]
    public void EnglischeFirmentexte_ErsetzenDieDeutschen()
    {
        var company = MakeCompany(PdfLayout.Klar);
        company.PdfHeaderText = "Deutscher Kopftext";
        company.PdfFooterText = "Deutscher Schlusstext";
        company.PdfPaymentNotice = "Deutscher Zahlungshinweis";
        company.PdfHeaderTextEn = "Thanks for choosing us, invoice {{Rechnungsnummer}}";
        company.PdfFooterTextEn = "Cheers from Hamburg";
        company.PdfPaymentNoticeEn = "Please pay by {{Faelligkeitsdatum}}";

        var english = Render(MakeInvoice(), company);
        var german = Render(MakeInvoice(DocumentLanguage.German), company);

        english.Should().ContainAll("Thanks for choosing us, invoice R-2026-0042", "Cheers from Hamburg", "Please pay by 29/03/2026");
        english.Should().NotContainAny("Deutscher Kopftext", "Deutscher Schlusstext", "Deutscher Zahlungshinweis");
        german.Should().ContainAll("Deutscher Kopftext", "Deutscher Schlusstext", "Deutscher Zahlungshinweis");
        german.Should().NotContain("Cheers from Hamburg");
    }

    [Fact]
    public void EnglischeGutschriftTexte_WerdenFuerGutschriftenVerwendet()
    {
        var company = MakeCompany(PdfLayout.Klar);
        company.PdfCreditNoteHeaderTextEn = "Your credit note";
        company.PdfCreditNoteFooterTextEn = "We will refund you shortly";
        company.PdfCreditNotePaymentNoticeEn = "Refund to your account";
        var invoice = MakeInvoice();
        invoice.Type = InvoiceType.CreditNote;
        invoice.Items[0].UnitPrice = -100m;

        Render(invoice, company).Should().ContainAll("Your credit note", "We will refund you shortly", "Refund to your account");
    }

    [Theory]
    [MemberData(nameof(Layouts))]
    public void AbschnittProjektZweiteBankverbindungUndSteuernummer_Englisch(PdfLayout layout)
    {
        var company = MakeCompany(layout);
        company.VatId = null;
        company.TaxNumber = "12/345/67890";
        company.AdditionalBankAccounts.Add(new AdditionalBankAccount { BankName = "GLS Bank", Iban = "DE02430609671234567890" });
        var invoice = MakeInvoice();
        invoice.ProjectName = "Relaunch";
        invoice.Items =
        [
            new InvoiceItem { Position = 1, Description = "Phase 1", IsHeader = true },
            new InvoiceItem { Position = 2, Description = "Consulting", Quantity = 2, UnitPrice = 100m, VatRate = 19 }
        ];

        var text = Render(invoice, company);

        text.Should().ContainAll("Project: Relaunch", "Phase 1", "Subtotal:", "Tax no.: 12/345/67890", "GLS Bank", "IBAN: DE02430609671234567890");
    }

    [Fact]
    public void OhnePositionen_ZeigtNullProzentMehrwertsteuerEnglisch()
    {
        var invoice = MakeInvoice();
        invoice.Items = [];

        Render(invoice, MakeCompany(PdfLayout.Klar)).Should().Contain("VAT (0%):");
    }

    [Fact]
    public async Task GenerateInvoicePdfAsync_UebernimmtBelegspracheUndFirmentexteVomHost()
    {
        // Regression: der Generator lud Kunde und Firma mit eigener Zuordnung ohne Belegsprache, englische Texte und Fußzeile
        using var scope = _factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var context = services.GetRequiredService<FakturaDbContext>();
        var invoice = MakeInvoice();
        invoice.Customer = null;
        invoice.CustomerId = 77;
        invoice.InvoiceNumber = "R-2026-0077";
        context.Invoices.Add(invoice);
        await context.SaveChangesAsync();

        var host = new Mock<IHostApiClient>();
        host.Setup(h => h.GetCustomerAsync(77)).ReturnsAsync(new CustomerDto { Id = 77, Name = "Acme Ltd", DocumentLanguage = "English" });
        host.Setup(h => h.GetCompanyAsync()).ReturnsAsync(new CompanyDto
        {
            OwnerFullName = "Erika Musterfrau",
            BankName = "VR Bank Nord eG",
            BankAccount = "DE23217635420032798824",
            PdfLayout = "Klar",
            EmailLayout = "Klar",
            FooterText = "Amtsgericht Hamburg HRB 12345",
            PdfFooterTextEn = "Cheers from Hamburg"
        });
        var generator = new PdfGeneratorService(context, host.Object, Mock.Of<IActaApiClient>(), services,
            NullLogger<PdfGeneratorService>.Instance);

        var text = TestPdf.Text(await generator.GenerateInvoicePdfAsync(invoice.Id));

        text.Should().ContainAll("Invoice R-2026-0077", "Acme Ltd", "Cheers from Hamburg", "Amtsgericht Hamburg HRB 12345");
        text.Should().NotContain("Rechnung R-2026-0077");
    }
}

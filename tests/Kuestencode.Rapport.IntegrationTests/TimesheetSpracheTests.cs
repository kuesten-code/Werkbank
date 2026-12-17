using FluentAssertions;
using Kuestencode.Core.Enums;
using Kuestencode.Core.Interfaces;
using Kuestencode.Core.Models;
using Kuestencode.Rapport.IntegrationTests.TestDoubles;
using Kuestencode.Rapport.Models;
using Kuestencode.Rapport.Models.Timesheets;
using Kuestencode.Rapport.Services;
using Kuestencode.Shared.Contracts.Rapport;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace Kuestencode.Rapport.IntegrationTests;

/// <summary>
/// Tätigkeitsnachweise an Kunden mit Belegsprache Englisch: Titel, Projektgruppen, PDF und E-Mail.
/// </summary>
public class TimesheetSpracheTests : IClassFixture<RapportWebApplicationFactory>
{
    private readonly RapportWebApplicationFactory _factory;

    public TimesheetSpracheTests(RapportWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private static readonly Company Firma = new() { OwnerFullName = "Erika Musterfrau" };

    private static string Text(byte[] pdf)
    {
        using var document = PdfDocument.Open(pdf);
        return string.Join("\n", document.GetPages().Select(page => ContentOrderTextExtractor.GetText(page)));
    }

    private static TimesheetDto Timesheet(DocumentLanguage language) => new()
    {
        Title = language == DocumentLanguage.English ? "Timesheet" : "Tätigkeitsnachweis",
        From = new DateTime(2026, 3, 1),
        To = new DateTime(2026, 3, 31),
        Customer = new TimesheetCustomerInfoDto { Name = "Acme Ltd", CustomerNumber = "K-0042", DocumentLanguage = language },
        HourlyRate = 95m,
        TotalAmount = 285m,
        TotalHours = 3m,
        Groups =
        [
            new TimesheetProjectGroupDto
            {
                ProjectId = 1,
                ProjectName = "Relaunch",
                SubtotalHours = 3m,
                Entries =
                [
                    new TimesheetEntryDto
                    {
                        Date = new DateTime(2026, 3, 5),
                        StartTime = new DateTime(2026, 3, 5, 8, 0, 0, DateTimeKind.Utc),
                        EndTime = new DateTime(2026, 3, 5, 11, 0, 0, DateTimeKind.Utc),
                        Description = "Workshop",
                        Duration = TimeSpan.FromHours(3)
                    }
                ]
            }
        ]
    };

    [Theory]
    [InlineData(Kuestencode.Core.Enums.PdfLayout.Klar)]
    [InlineData(Kuestencode.Core.Enums.PdfLayout.Strukturiert)]
    [InlineData(Kuestencode.Core.Enums.PdfLayout.Betont)]
    public void Pdf_EnglischerKunde_IstEnglischMitEnglischenFormaten(Kuestencode.Core.Enums.PdfLayout layout)
    {
        using var scope = _factory.Services.CreateScope();
        var pdfService = scope.ServiceProvider.GetRequiredService<TimesheetPdfService>();
        var settings = RapportSettings.CreateDefault();
        settings.PdfLayout = layout;
        settings.PdfHeaderText = "Deutscher Kopftext";
        settings.PdfHeaderTextEn = "English header";
        settings.PdfFooterTextEn = "English footer";

        var text = Text(pdfService.Render(Timesheet(DocumentLanguage.English), Firma, settings));

        text.Should().ContainAll(
            "Timesheet", "Period: 01/03/2026 - 31/03/2026", "For: Acme Ltd", "Customer number: K-0042",
            "Date", "Description", "Start", "End", "Duration", "Amount", "05/03/2026", "€285.00",
            "Subtotal: 3:00 h", "TOTAL: 3:00 h", "Hourly rate: €95.00/h", "Total amount: €285.00",
            "Created on", "English header", "English footer");
        text.Should().NotContainAny("Zeitraum", "Kundennummer", "GESAMT", "Deutscher Kopftext");
    }

    [Fact]
    public void Pdf_DeutscherKunde_BleibtDeutsch()
    {
        using var scope = _factory.Services.CreateScope();
        var pdfService = scope.ServiceProvider.GetRequiredService<TimesheetPdfService>();
        var settings = RapportSettings.CreateDefault();
        settings.PdfHeaderText = "Deutscher Kopftext";
        settings.PdfHeaderTextEn = "English header";

        var text = Text(pdfService.Render(Timesheet(DocumentLanguage.German), Firma, settings));

        text.Should().ContainAll("Zeitraum: 01.03.2026 - 31.03.2026", "Für: Acme Ltd", "GESAMT: 3:00 h", "Stundensatz: 95,00 €/h", "Deutscher Kopftext");
        text.Should().NotContain("English header");
    }

    [Fact]
    public async Task Export_EnglischerKunde_TitelUndProjektgruppeAufEnglisch()
    {
        using var scope = _factory.Services.CreateScope();
        var customerService = scope.ServiceProvider.GetRequiredService<TestCustomerService>();
        var timeEntryService = scope.ServiceProvider.GetRequiredService<TimeEntryService>();
        var exportService = scope.ServiceProvider.GetRequiredService<TimesheetExportService>();

        var customer = await customerService.CreateAsync(new Customer { Name = "Acme Ltd", CustomerNumber = "C-9001", DocumentLanguage = DocumentLanguage.English });
        var end = DateTime.UtcNow.AddHours(-1);
        await timeEntryService.CreateManualEntryAsync(end.AddHours(-2), end, null, customer.Id, "Support");

        var timesheet = await exportService.BuildAsync(new TimesheetExportRequestDto
        {
            CustomerId = customer.Id,
            From = DateTime.UtcNow.AddDays(-1),
            To = DateTime.UtcNow
        });

        timesheet.Title.Should().Be("Timesheet");
        timesheet.Customer.DocumentLanguage.Should().Be(DocumentLanguage.English);
        timesheet.Groups.Should().ContainSingle().Which.ProjectName.Should().Be("Without project");
    }

    [Fact]
    public async Task Email_EnglischerKunde_BetreffInhaltUndSpracheEnglisch()
    {
        using var scope = _factory.Services.CreateScope();
        var services = scope.ServiceProvider;
        var customer = await services.GetRequiredService<TestCustomerService>()
            .CreateAsync(new Customer { Name = "Acme Ltd", CustomerNumber = "C-9002", DocumentLanguage = DocumentLanguage.English });
        var engine = new Mock<IEmailEngine>();
        engine.Setup(e => e.SendEmailAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string?>(),
                It.IsAny<IEnumerable<EmailAttachment>?>(), It.IsAny<string?>(), It.IsAny<string?>(),
                It.IsAny<string?>(), It.IsAny<bool>(), It.IsAny<DocumentLanguage>()))
            .ReturnsAsync(true);
        var emailService = new TimesheetEmailService(
            engine.Object,
            services.GetRequiredService<TimesheetPdfService>(),
            services.GetRequiredService<TimesheetCsvService>(),
            services.GetRequiredService<TimesheetExportService>(),
            NullLogger<TimesheetEmailService>.Instance);

        await emailService.SendAsync(new TimesheetEmailRequest
        {
            CustomerId = customer.Id,
            From = new DateTime(2026, 3, 1),
            To = new DateTime(2026, 3, 31),
            RecipientEmail = "buyer@acme.co.uk"
        });

        engine.Verify(e => e.SendEmailAsync(
            "buyer@acme.co.uk",
            "Timesheet - Acme Ltd (01/03/2026 - 31/03/2026)",
            It.Is<string>(html => html.Contains("Please find attached the Timesheet for <strong>Acme Ltd</strong> covering the period <strong>01/03/2026 - 31/03/2026</strong>.")),
            It.Is<string?>(text => text!.StartsWith("Please find attached the Timesheet for Acme Ltd covering the period 01/03/2026 - 31/03/2026.")),
            It.IsAny<IEnumerable<EmailAttachment>?>(), null, null, null, true, DocumentLanguage.English));
    }

    [Fact]
    public void Vorschau_InEnglisch_ZeigtEnglischeBeispieltexte()
    {
        using var scope = _factory.Services.CreateScope();
        var preview = scope.ServiceProvider.GetRequiredService<TimesheetPreviewService>();

        var text = Text(preview.GeneratePreview(RapportSettings.CreateDefault(), Firma, DocumentLanguage.English));

        // Gruppen ohne Projekt erscheinen ohne Überschrift; geprüft werden Titel, Zeitraum und Summen
        text.Should().ContainAll("Timesheet", "Period:", "Subtotal:", "TOTAL:");
    }

    [Fact]
    public void Pdf_MitMitarbeiterspalte_Englisch()
    {
        using var scope = _factory.Services.CreateScope();
        var pdfService = scope.ServiceProvider.GetRequiredService<TimesheetPdfService>();
        var timesheet = Timesheet(DocumentLanguage.English);
        timesheet.ShowEmployeeColumn = true;
        timesheet.Groups[0].Entries[0].EmployeeName = "Jane Doe";

        var text = Text(pdfService.Render(timesheet, Firma, RapportSettings.CreateDefault()));

        text.Should().ContainAll("Employee", "Jane Doe");
    }
}

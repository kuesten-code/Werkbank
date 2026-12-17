using System.Globalization;
using System.Linq;
using Kuestencode.Core.Localization;
using Kuestencode.Core.Models;
using Kuestencode.Core.Interfaces;
using Kuestencode.Rapport.Models.Timesheets;
using Kuestencode.Rapport.Models;
using Kuestencode.Shared.Contracts.Rapport;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Kuestencode.Rapport.Services;

/// <summary>
/// Generates a PDF timesheet document.
/// </summary>
public class TimesheetPdfService
{
    private readonly TimesheetExportService _exportService;
    private readonly ICompanyService _companyService;
    private readonly SettingsService _settingsService;
    private readonly ILogger<TimesheetPdfService> _logger;

    public TimesheetPdfService(
        TimesheetExportService exportService,
        ICompanyService companyService,
        SettingsService settingsService,
        ILogger<TimesheetPdfService> logger)
    {
        _exportService = exportService;
        _companyService = companyService;
        _settingsService = settingsService;
        _logger = logger;
    }

    public async Task<(byte[] Bytes, string FileName)> GenerateAsync(TimesheetExportRequestDto request)
    {
        var timesheet = await _exportService.BuildAsync(request);
        var company = await _companyService.GetCompanyAsync();
        var settings = await _settingsService.GetSettingsAsync();

        var fileName = BuildFileName(request, timesheet);

        _logger.LogInformation("TimesheetPdfService: render start (CustomerId={CustomerId})", request.CustomerId);
        var document = new TimesheetDocument(timesheet, company, settings);
        var pdf = document.GeneratePdf();
        _logger.LogInformation("TimesheetPdfService: render done (CustomerId={CustomerId}, Size={Size})", request.CustomerId, pdf.Length);

        return (pdf, fileName);
    }


    public async Task<byte[]> RenderAsync(TimesheetDto timesheet)
    {
        var company = await _companyService.GetCompanyAsync();
        var settings = await _settingsService.GetSettingsAsync();
        var document = new TimesheetDocument(timesheet, company, settings);
        return document.GeneratePdf();
    }

    /// <summary>
    /// Synchronous render method for use in preview callbacks where async is not supported.
    /// Requires pre-loaded company and settings.
    /// </summary>
    public byte[] Render(TimesheetDto timesheet, Company company, RapportSettings settings)
    {
        var document = new TimesheetDocument(timesheet, company, settings);
        return document.GeneratePdf();
    }

    private static string BuildFileName(TimesheetExportRequestDto request, TimesheetDto timesheet)
    {
        if (!string.IsNullOrWhiteSpace(request.FileName))
        {
            var raw = request.FileName.Trim();
            if (!raw.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                raw += ".pdf";
            }

            return SanitizeFileName(raw);
        }

        var title = string.IsNullOrWhiteSpace(request.Title) ? timesheet.Title : request.Title.Trim();
        var customer = timesheet.Customer.Name;
        var period = timesheet.From.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        var baseName = $"{title}_{customer}_{period}.pdf";

        return SanitizeFileName(baseName);
    }

    private static string SanitizeFileName(string fileName)
    {
        foreach (var invalid in Path.GetInvalidFileNameChars())
        {
            fileName = fileName.Replace(invalid, '_');
        }

        return fileName;
    }

    private sealed class TimesheetDocument : IDocument
    {
        private readonly TimesheetDto _timesheet;
        private readonly Company _company;
        private readonly RapportSettings _settings;
        private readonly DocumentLocalizer _t;
        private readonly bool _includeDescription;

        public TimesheetDocument(TimesheetDto timesheet, Company company, RapportSettings settings)
        {
            _timesheet = timesheet;
            _company = company;
            _settings = settings;
            _t = DocumentLocalizer.For(timesheet.Customer.DocumentLanguage);
            _includeDescription = timesheet.Groups
                .SelectMany(g => g.Entries)
                .Any(e => !string.IsNullOrWhiteSpace(e.Description));
        }

        public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

        public void Compose(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.Margin(30);
                page.Size(PageSizes.A4);
                page.DefaultTextStyle(x => x.FontSize(10));

                page.Header().Element(ComposeHeader);
                page.Content().Element(ComposeContent);
                page.Footer().AlignCenter().Column(col =>
                {
                    var nowInBerlin = RapportTimeZone.UtcToBerlin(DateTime.UtcNow);
                    col.Item().Text(_t["Erstellt am {0}", _t.Date(nowInBerlin)]).FontSize(8).FontColor(Colors.Grey.Medium);
                    var footerText = _t.Choose(_settings.PdfFooterText, _settings.PdfFooterTextEn);
                    if (!string.IsNullOrWhiteSpace(footerText))
                    {
                        col.Item().Text(footerText).FontSize(8).FontColor(Colors.Grey.Medium);
                    }
                });
            });
        }

        private void ComposeHeader(IContainer container)
        {
            var primary = _settings.PdfPrimaryColor;
            var accent = _settings.PdfAccentColor;

            container.Column(col =>
            {
                col.Item().Element(header =>
                {
                    if (_settings.PdfLayout == Kuestencode.Core.Enums.PdfLayout.Betont)
                    {
                        header.Background(primary).Padding(12).Row(row =>
                        {
                            row.RelativeItem(1).AlignLeft().AlignMiddle().Height(50).Element(logo =>
                            {
                                if (_company.LogoData != null && _company.LogoData.Length > 0)
                                {
                                    logo.Image(_company.LogoData).FitHeight();
                                }
                                else
                                {
                                    logo.Text(_company.DisplayName).FontSize(14).Bold().FontColor(Colors.White);
                                }
                            });

                            row.RelativeItem(2).AlignRight().AlignMiddle().Text(text =>
                            {
                                text.Line(_timesheet.Title).FontSize(18).Bold().FontColor(Colors.White);
                                text.Line(_t["Zeitraum: {0} - {1}", _t.Date(_timesheet.From), _t.Date(_timesheet.To)])
                                    .FontSize(10).FontColor(Colors.White);
                            });
                        });
                    }
                    else
                    {
                        header.Row(row =>
                        {
                            row.RelativeItem(1).AlignLeft().AlignMiddle().Height(50).Element(logo =>
                            {
                                if (_company.LogoData != null && _company.LogoData.Length > 0)
                                {
                                    logo.Image(_company.LogoData).FitHeight();
                                }
                                else
                                {
                                    logo.Text(_company.DisplayName).FontSize(14).Bold().FontColor(primary);
                                }
                            });

                            row.RelativeItem(2).AlignRight().AlignMiddle().Text(text =>
                            {
                                text.Line(_timesheet.Title).FontSize(18).Bold().FontColor(primary);
                                text.Line(_t["Zeitraum: {0} - {1}", _t.Date(_timesheet.From), _t.Date(_timesheet.To)])
                                    .FontSize(10).FontColor(Colors.Grey.Darken2);
                            });
                        });
                    }
                });

                var headerText = _t.Choose(_settings.PdfHeaderText, _settings.PdfHeaderTextEn);
                if (!string.IsNullOrWhiteSpace(headerText))
                {
                    col.Item().PaddingTop(6).Text(headerText).FontSize(9).FontColor(accent);
                }
            });
        }

        private void ComposeContent(IContainer container)
        {
            container.Column(column =>
            {
                column.Spacing(16);

                column.Item().Element(ComposeCustomerBlock);

                foreach (var group in _timesheet.Groups)
                {
                    column.Item().Element(c => ComposeGroup(c, group));
                }

                column.Item().Element(ComposeTotals);
            });
        }

        private void ComposeCustomerBlock(IContainer container)
        {
            var borderColor = _settings.PdfLayout == Kuestencode.Core.Enums.PdfLayout.Strukturiert ? _settings.PdfAccentColor : "#E5E7EB";
            var background = _settings.PdfLayout == Kuestencode.Core.Enums.PdfLayout.Strukturiert ? "#FFFFFF" : "#F5F5F5";
            container.Background(background).Border(1).BorderColor(borderColor).Padding(12).Column(col =>
            {
                col.Item().Text(_t["Für: {0}", _timesheet.Customer.Name]).Bold().FontSize(12);
                if (!string.IsNullOrWhiteSpace(_timesheet.Customer.CustomerNumber))
                {
                    col.Item().Text(_t["Kundennummer: {0}", _timesheet.Customer.CustomerNumber]);
                }
                if (!string.IsNullOrWhiteSpace(_timesheet.Customer.Address))
                {
                    col.Item().Text(_timesheet.Customer.Address);
                }
                var cityLine = string.Join(" ", new[] { _timesheet.Customer.PostalCode, _timesheet.Customer.City }
                    .Where(s => !string.IsNullOrWhiteSpace(s)));
                if (!string.IsNullOrWhiteSpace(cityLine))
                {
                    col.Item().Text(cityLine);
                }
                if (!string.IsNullOrWhiteSpace(_timesheet.Customer.Country))
                {
                    col.Item().Text(_timesheet.Customer.Country);
                }
            });
        }

        private void ComposeGroup(IContainer container, TimesheetProjectGroupDto group)
        {
            container.Column(col =>
            {
                col.Spacing(6);
                var showHeader = !(_timesheet.Project is null && group.ProjectId is null);
                if (showHeader)
                {
                    col.Item().Text(group.ProjectName).FontSize(12).Bold();
                    col.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
                }
                col.Item().Element(c => ComposeEntriesTable(c, group));
                col.Item().AlignRight().Text(_t["Zwischensumme: {0} h", FormatHours(group.SubtotalHours)]).Bold();
            });
        }

        private void ComposeEntriesTable(IContainer container, TimesheetProjectGroupDto group)
        {
            var includeAmount = _timesheet.HourlyRate.HasValue;
            var includeEmployee = _timesheet.ShowEmployeeColumn;

            container.Table(table =>
            {
                table.ColumnsDefinition(cols =>
                {
                    cols.ConstantColumn(70);
                    if (_includeDescription)
                        cols.RelativeColumn();
                    if (includeEmployee)
                        cols.ConstantColumn(80);
                    cols.ConstantColumn(55);
                    cols.ConstantColumn(55);
                    cols.ConstantColumn(55);
                    if (includeAmount)
                        cols.ConstantColumn(70);
                });

                table.Header(header =>
                {
                    header.Cell().Element(CellHeader).Text(_t["Datum"]);
                    if (_includeDescription)
                        header.Cell().Element(CellHeader).Text(_t["Beschreibung"]);
                    if (includeEmployee)
                        header.Cell().Element(CellHeader).Text(_t["Mitarbeiter"]);
                    header.Cell().Element(CellHeader).AlignRight().Text(_t["Start"]);
                    header.Cell().Element(CellHeader).AlignRight().Text(_t["Ende"]);
                    header.Cell().Element(CellHeader).AlignRight().Text(_t["Dauer"]);
                    if (includeAmount)
                        header.Cell().Element(CellHeader).AlignRight().Text(_t["Betrag"]);
                });

                foreach (var entry in group.Entries)
                {
                    var durationHours = (decimal)entry.Duration.TotalHours;
                    var amount = includeAmount ? durationHours * _timesheet.HourlyRate!.Value : 0m;

                    table.Cell().Element(CellBody).Text(_t.Date(entry.Date));
                    if (_includeDescription)
                        table.Cell().Element(CellBody).Text(string.IsNullOrWhiteSpace(entry.Description) ? "–" : entry.Description);
                    if (includeEmployee)
                        table.Cell().Element(CellBody).Text(string.IsNullOrWhiteSpace(entry.EmployeeName) ? "–" : entry.EmployeeName);
                    var startInBerlin = RapportTimeZone.UtcToBerlin(entry.StartTime);
                    var endInBerlin = entry.EndTime.HasValue ? RapportTimeZone.UtcToBerlin(entry.EndTime.Value) : (DateTime?)null;
                    table.Cell().Element(CellBody).AlignRight().Text(startInBerlin.ToString("HH:mm"));
                    table.Cell().Element(CellBody).AlignRight().Text(endInBerlin?.ToString("HH:mm") ?? "–");
                    table.Cell().Element(CellBody).AlignRight().Text(FormatDuration(entry.Duration));
                    if (includeAmount)
                        table.Cell().Element(CellBody).AlignRight().Text(_t.Money(amount));
                }
            });
        }

        private void ComposeTotals(IContainer container)
        {
            container.PaddingTop(10).Column(col =>
            {
                col.Item().LineHorizontal(1).LineColor(Colors.Grey.Lighten2);
                col.Item().AlignRight().Text(_t["GESAMT: {0} h", FormatHours(_timesheet.TotalHours)]).FontSize(12).Bold();

                if (_timesheet.HourlyRate.HasValue)
                {
                    col.Item().AlignRight().Text(_t["Stundensatz: {0}/h", _t.Money(_timesheet.HourlyRate.Value)]);
                    if (_timesheet.TotalAmount.HasValue)
                    {
                        col.Item().AlignRight().Text(_t["Gesamtbetrag: {0}", _t.Money(_timesheet.TotalAmount.Value)]).Bold();
                    }
                }
            });
        }

        private static string FormatDuration(TimeSpan duration)
        {
            var totalMinutes = (int)Math.Round(duration.TotalMinutes);
            var hours = totalMinutes / 60;
            var minutes = totalMinutes % 60;
            return $"{hours}:{minutes:D2}";
        }

        private static string FormatHours(decimal hours)
        {
            var totalMinutes = (int)Math.Round(hours * 60);
            var h = totalMinutes / 60;
            var m = totalMinutes % 60;
            return $"{h}:{m:D2}";
        }

        private IContainer CellHeader(IContainer container)
        {
            var style = container.DefaultTextStyle(x => x.SemiBold()).PaddingVertical(4).BorderBottom(1).BorderColor(Colors.Grey.Lighten2);
            if (_settings.PdfLayout != Kuestencode.Core.Enums.PdfLayout.Klar)
            {
                style = style.Background(_settings.PdfPrimaryColor).PaddingHorizontal(4).DefaultTextStyle(x => x.SemiBold().FontColor(Colors.White));
            }
            return style;
        }

        private static IContainer CellBody(IContainer container)
        {
            return container.PaddingVertical(3).BorderBottom(1).BorderColor(Colors.Grey.Lighten4);
        }
    }
}



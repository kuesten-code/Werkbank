using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.JSInterop;
using MudBlazor;
using Kuestencode.Core.Enums;
using Kuestencode.Core.Models;
using Kuestencode.Faktura.Models;
using Kuestencode.Faktura.Services;
using Kuestencode.Faktura.Shared;
using Kuestencode.Faktura.Shared.Components;

namespace Kuestencode.Faktura.Pages.Invoices;

public partial class Details
{
    [Parameter]
    public int Id { get; set; }

    private Invoice? _invoice;
    private List<Kuestencode.Shared.Contracts.Faktura.AuditLogEntryDto> _auditLog = new();
    private Company? _company;
    private bool _loading = true;
    private string? _fromFilter;
    private string? _fromSearch;
    private bool _downloading = false;
    private bool _isEmailConfigured = false;
    private System.Globalization.CultureInfo _culture = new System.Globalization.CultureInfo("de-DE");

    // Zahlung erfassen Modal
    private bool _zahlungModalOpen = false;
    private decimal _zahlungBetrag;
    private DateTime? _zahlungDatum = DateTime.Today;
    private string? _zahlungNotiz;
    private bool _zahlungMitSkonto;
    private bool _zahlungSaving = false;

    private bool _zahlungszielModalOpen = false;
    private DateTime? _zahlungszielInput;

    protected override async Task OnInitializedAsync()
    {
        var queryParams = QueryHelpers.ParseQuery(new Uri(NavigationManager.Uri).Query);
        if (queryParams.TryGetValue("from", out var from)) _fromFilter = from.ToString();
        if (queryParams.TryGetValue("fromsearch", out var fromsearch)) _fromSearch = fromsearch.ToString();

        await LoadInvoice();
        await LoadCompany();
        await CheckEmailConfiguration();
        await CheckForSendAction();
    }

    private async Task CheckForSendAction()
    {
        var uri = new Uri(NavigationManager.Uri);
        var queryParams = QueryHelpers.ParseQuery(uri.Query);

        if (queryParams.TryGetValue("action", out var action) && action == "send")
        {
            // Navigiere zu bereinigter URL
            NavigationManager.NavigateTo($"/faktura/invoices/details/{Id}", replace: true);

            // Warte kurz damit die Navigation abgeschlossen ist
            await Task.Delay(100);

            // Öffne den E-Mail-Dialog
            if (_invoice != null && _isEmailConfigured)
            {
                await OpenEmailDialog();
            }
            else if (!_isEmailConfigured)
            {
                Snackbar.Add(L["E-Mail-Versand ist nicht konfiguriert."], Severity.Warning);
            }
        }
    }

    private async Task CheckEmailConfiguration()
    {
        try
        {
            _isEmailConfigured = await CompanyService.IsEmailConfiguredAsync();
        }
        catch
        {
            _isEmailConfigured = false;
        }
    }

    private async Task LoadCompany()
    {
        try
        {
            _company = await CompanyService.GetCompanyAsync();
        }
        catch
        {
            // Fehler ignorieren, falls Firmendaten noch nicht angelegt
        }
    }

    private async Task LoadInvoice()
    {
        _loading = true;
        try
        {
            _invoice = await InvoiceService.GetByIdAsync(Id, includeCustomer: true, includeItems: true);
            await LoadProjectNameAsync();
            _auditLog = await InvoiceService.GetAuditLogAsync(Id);
        }
        catch (Exception ex)
        {
            Snackbar.Add(L["Fehler beim Laden der Rechnung: {0}", ex.Message], Severity.Error);
        }
        finally
        {
            _loading = false;
        }
    }

    private async Task LoadProjectNameAsync()
    {
        if (_invoice?.ProjectId == null)
        {
            return;
        }

        try
        {
            var project = await ActaApiClient.GetProjectByExternalIdAsync(_invoice.ProjectId.Value);
            _invoice.ProjectName = project?.Name;
        }
        catch
        {
            // Acta-Modul evtl. nicht verfügbar - Projektname bleibt leer
        }
    }

    private bool _markAsPaidOpen = false;
    private DateTime? _paidDateInput = DateTime.Today;

    private void OpenMarkAsPaidDialog()
    {
        _paidDateInput = DateTime.Today;
        _markAsPaidOpen = true;
    }

    private void CloseMarkAsPaidDialog()
    {
        _markAsPaidOpen = false;
    }

    private async Task ConfirmMarkAsPaid()
    {
        if (_invoice == null) return;

        var paidDate = (_paidDateInput ?? DateTime.Today).Date;
        _markAsPaidOpen = false;

        try
        {
            await InvoiceService.MarkAsPaidAsync(_invoice.Id, paidDate);
            Snackbar.Add(L["Faktura {0} wurde als beglichen markiert.", _invoice.InvoiceNumber], Severity.Success);
            await LoadInvoice();
        }
        catch (Exception ex)
        {
            Snackbar.Add(L["Fehler: {0}", ex.Message], Severity.Error);
        }
    }

    private async Task CreateCreditNote()
    {
        if (_invoice == null) return;
        try
        {
            var creditNote = await InvoiceService.CreateCreditNoteFromInvoiceAsync(_invoice.Id, DateTime.Today);
            NavigationManager.NavigateTo($"/faktura/credit-notes/edit/{creditNote.Id}");
        }
        catch (Exception ex)
        {
            Snackbar.Add(L["Fehler beim Erstellen der Gutschrift: {0}", ex.Message], Severity.Error);
        }
    }

    private async Task CancelInvoice()
    {
        if (_invoice == null) return;

        var parameters = new DialogParameters<ConfirmDialog>
        {
            { x => x.ContentText, L["Rechnung {0} wirklich stornieren? Die Rechnung bleibt als storniert erhalten und kann danach nicht mehr geändert werden.", _invoice.InvoiceNumber] },
            { x => x.ButtonText, L["Stornieren"] },
            { x => x.Color, Color.Error }
        };

        var dialog = await DialogService.ShowAsync<ConfirmDialog>(L["Rechnung stornieren"], parameters);
        var result = await dialog.Result;

        if (result is null || result.Canceled) return;

        try
        {
            await InvoiceService.CancelAsync(_invoice.Id, null);
            Snackbar.Add(L["Rechnung {0} wurde storniert", _invoice.InvoiceNumber], Severity.Success);
            await LoadInvoice();
        }
        catch (Exception ex)
        {
            Snackbar.Add(L["Fehler beim Stornieren: {0}", ex.Message], Severity.Error);
        }
    }

    private async Task DeleteImportedInvoice()
    {
        if (_invoice == null) return;

        var parameters = new DialogParameters<ConfirmDialog>
        {
            { x => x.ContentText, L["Altrechnung {0} wirklich löschen? Sie kann danach mit derselben Nummer neu übernommen werden.", _invoice.InvoiceNumber] },
            { x => x.ButtonText, L["Löschen"] },
            { x => x.Color, Color.Error }
        };

        var dialog = await DialogService.ShowAsync<ConfirmDialog>(L["Altrechnung löschen"], parameters);
        var result = await dialog.Result;

        if (result is null || result.Canceled) return;

        try
        {
            await InvoiceService.DeleteAsync(_invoice.Id);
            Snackbar.Add(L["Altrechnung {0} wurde gelöscht.", _invoice.InvoiceNumber], Severity.Success);
            NavigationManager.NavigateTo("/faktura/invoices");
        }
        catch (Exception ex)
        {
            Snackbar.Add(L["Fehler beim Löschen: {0}", ex.Message], Severity.Error);
        }
    }

    private Color GetStatusColor(InvoiceStatus status)
    {
        return status switch
        {
            InvoiceStatus.Draft => Color.Default,
            InvoiceStatus.Sent => Color.Info,
            InvoiceStatus.Paid => Color.Success,
            InvoiceStatus.Overdue => Color.Error,
            InvoiceStatus.Cancelled => Color.Dark,
            InvoiceStatus.PartiallyPaid => Color.Warning,
            _ => Color.Default
        };
    }

    private string GetStatusText(InvoiceStatus status)
    {
        return status switch
        {
            InvoiceStatus.Draft => L["Entwurf"],
            InvoiceStatus.Sent => L["Versendet"],
            InvoiceStatus.Paid => L["Beglichen"],
            InvoiceStatus.Overdue => L["Überfällig"],
            InvoiceStatus.Cancelled => L["Storniert"],
            InvoiceStatus.PartiallyPaid => L["Teilgezahlt"],
            _ => status.ToString()
        };
    }

    private bool CanGrantSkonto => _invoice is { SkontoApplied: false } && _invoice.SkontoAmount != 0;

    private string SkontoCheckboxLabel =>
        L["Skonto gewähren ({0}, Frist bis {1})", _invoice!.SkontoAmount.ToString("C2", _culture), _invoice.SkontoDeadline?.ToString("dd.MM.yyyy") ?? string.Empty];

    private void OpenZahlungModal()
    {
        if (_invoice == null) return;
        _zahlungMitSkonto = CanGrantSkonto && DateTime.Today <= _invoice.SkontoDeadline;
        _zahlungBetrag = OffenerZahlbetrag();
        _zahlungDatum = DateTime.Today;
        _zahlungNotiz = null;
        _zahlungModalOpen = true;
    }

    private decimal OffenerZahlbetrag()
    {
        var offen = _invoice!.RemainingAmount - (_zahlungMitSkonto ? _invoice.SkontoAmount : 0);
        return offen > 0 ? offen : 0;
    }

    private void OnZahlungMitSkontoChanged(bool mitSkonto)
    {
        _zahlungMitSkonto = mitSkonto;
        _zahlungBetrag = OffenerZahlbetrag();
    }

    private void CloseZahlungModal()
    {
        _zahlungModalOpen = false;
    }

    private async Task ErfasseZahlung()
    {
        if (_invoice == null || _zahlungBetrag <= 0) return;

        _zahlungSaving = true;
        try
        {
            if (_zahlungMitSkonto)
                await PaymentService.SkontoGewaehrenAsync(_invoice.Id);

            await PaymentService.ZahlungErfassenAsync(
                _invoice.Id,
                _zahlungBetrag,
                _zahlungDatum ?? DateTime.Today,
                _zahlungNotiz);

            _zahlungModalOpen = false;
            Snackbar.Add(L["Zahlung über {0} wurde erfasst.", _zahlungBetrag.ToString("C2", _culture)], Severity.Success);
            await LoadInvoice();

            if (_invoice is { TotalPaid: > 0, RemainingAmount: > 0 })
            {
                _zahlungszielInput = null;
                _zahlungszielModalOpen = true;
            }
        }
        catch (Exception ex)
        {
            Snackbar.Add(L["Fehler beim Erfassen der Zahlung: {0}", ex.Message], Severity.Error);
        }
        finally
        {
            _zahlungSaving = false;
        }
    }

    private void CloseZahlungszielModal()
    {
        _zahlungszielModalOpen = false;
    }

    private async Task SetzeZahlungsziel()
    {
        if (_invoice == null || !_zahlungszielInput.HasValue) return;

        _zahlungszielModalOpen = false;
        try
        {
            await PaymentService.ZahlungszielSetzenAsync(_invoice.Id, _zahlungszielInput.Value);
            Snackbar.Add(L["Neues Zahlungsziel {0:dd.MM.yyyy} wurde gesetzt.", _zahlungszielInput.Value], Severity.Success);
            await LoadInvoice();
        }
        catch (Exception ex)
        {
            Snackbar.Add(L["Fehler beim Setzen des Zahlungsziels: {0}", ex.Message], Severity.Error);
        }
    }

    private async Task LoescheZahlung(int zahlungId)
    {
        if (_invoice == null) return;
        try
        {
            await PaymentService.ZahlungLoeschenAsync(zahlungId);
            Snackbar.Add(L["Zahlung wurde gelöscht."], Severity.Success);
            await LoadInvoice();
        }
        catch (Exception ex)
        {
            Snackbar.Add(L["Fehler beim Löschen der Zahlung: {0}", ex.Message], Severity.Error);
        }
    }

    private async Task DownloadPdf()
    {
        if (_invoice == null) return;

        _downloading = true;
        try
        {
            var pdfBytes = await PdfGeneratorService.GetDocumentPdfAsync(_invoice.Id);
            var fileName = $"{_invoice.InvoiceNumber}.pdf";

            await JSRuntime.InvokeVoidAsync("downloadFile", fileName, Convert.ToBase64String(pdfBytes));
            Snackbar.Add(L["PDF für Rechnung {0} wurde heruntergeladen.", _invoice.InvoiceNumber], Severity.Success);
        }
        catch (Exception ex)
        {
            Snackbar.Add(L["Fehler beim Generieren des PDFs: {0}", ex.Message], Severity.Error);
        }
        finally
        {
            _downloading = false;
        }
    }

    private async Task DownloadZugferdPdf()
    {
        if (_invoice == null) return;

        _downloading = true;
        try
        {
            // Validierung
            var (isValid, missingFields) = await XRechnungService.ValidateForXRechnungAsync(_invoice.Id);
            if (!isValid)
            {
                Snackbar.Add(L["XRechnung erfordert vollständige Firmen- und Kundendaten. Fehlend: {0}", string.Join(", ", missingFields)], Severity.Warning);
                return;
            }

            var pdfBytes = await XRechnungService.GenerateZugferdPdfAsync(_invoice.Id);
            var fileName = $"{_invoice.InvoiceNumber}_zugferd.pdf";

            await JSRuntime.InvokeVoidAsync("downloadFile", fileName, Convert.ToBase64String(pdfBytes));
            Snackbar.Add(L["ZUGFeRD-PDF für Rechnung {0} wurde heruntergeladen.", _invoice.InvoiceNumber], Severity.Success);
        }
        catch (Exception ex)
        {
            Snackbar.Add(L["Fehler beim Generieren des ZUGFeRD-PDFs: {0}", ex.Message], Severity.Error);
        }
        finally
        {
            _downloading = false;
        }
    }

    private async Task DownloadXRechnung()
    {
        if (_invoice == null) return;

        _downloading = true;
        try
        {
            // Validierung
            var (isValid, missingFields) = await XRechnungService.ValidateForXRechnungAsync(_invoice.Id);
            if (!isValid)
            {
                Snackbar.Add(L["XRechnung erfordert vollständige Firmen- und Kundendaten. Fehlend: {0}", string.Join(", ", missingFields)], Severity.Warning);
                return;
            }

            var xmlContent = await XRechnungService.GenerateXRechnungXmlAsync(_invoice.Id);
            var fileName = $"{_invoice.InvoiceNumber}_xrechnung.xml";

            // Convert XML string to base64
            var xmlBytes = System.Text.Encoding.UTF8.GetBytes(xmlContent);
            await JSRuntime.InvokeVoidAsync("downloadFile", fileName, Convert.ToBase64String(xmlBytes));

            Snackbar.Add(L["XRechnung (XML) für Rechnung {0} wurde heruntergeladen.", _invoice.InvoiceNumber], Severity.Success);
        }
        catch (Exception ex)
        {
            Snackbar.Add(L["Fehler beim Generieren der XRechnung: {0}", ex.Message], Severity.Error);
        }
        finally
        {
            _downloading = false;
        }
    }

    private async Task OpenEmailDialog()
    {
        if (_invoice == null) return;

        var parameters = new DialogParameters<SendEmailDialog>
        {
            { x => x.Invoice, _invoice },
            { x => x.CustomerEmail, _invoice.Customer?.Email },
            { x => x.OnSend, EventCallback.Factory.Create<(string Email, string? Message, EmailAttachmentFormat Format, string? CcEmails, string? BccEmails, bool IncludeClosing)>(this, SendInvoiceEmail) }
        };

        var options = new DialogOptions { CloseOnEscapeKey = true, MaxWidth = MaxWidth.Small, FullWidth = true };
        var dialog = await DialogService.ShowAsync<SendEmailDialog>(L["E-Mail versenden"], parameters, options);
    }

    private async Task SendInvoiceEmail((string Email, string? Message, EmailAttachmentFormat Format, string? CcEmails, string? BccEmails, bool IncludeClosing) data)
    {
        if (_invoice == null) return;

        try
        {
            var success = await EmailService.SendInvoiceEmailAsync(
                _invoice.Id,
                data.Email,
                data.Message,
                data.Format,
                data.CcEmails,
                data.BccEmails,
                data.IncludeClosing);

            if (success)
            {
                var formatText = data.Format switch
                {
                    EmailAttachmentFormat.ZugferdPdf => L[" als ZUGFeRD-PDF"],
                    EmailAttachmentFormat.XRechnungXmlOnly => L[" als XRechnung-XML"],
                    EmailAttachmentFormat.XRechnungXmlAndPdf => L[" als XRechnung (XML + PDF)"],
                    _ => ""
                };

                Snackbar.Add(
                    L["Rechnung {0}{1} wurde erfolgreich an {2} versendet.", _invoice.InvoiceNumber, formatText, data.Email],
                    Severity.Success);
                await LoadInvoice(); // Reload to update email tracking info
            }
        }
        catch (Exception ex)
        {
            Snackbar.Add(L["Fehler beim Versenden der E-Mail: {0}", ex.Message], Severity.Error);
            throw; // Re-throw to prevent dialog from closing
        }
    }

    private async Task PrintAndConfirm()
    {
        if (_invoice == null) return;

        try
        {
            await JSRuntime.InvokeVoidAsync("openInNewTab", $"api/invoice/{_invoice.Id}/pdf-print");

            var parameters = new DialogParameters();
            var options = new DialogOptions { CloseOnEscapeKey = true, MaxWidth = MaxWidth.Small };
            var dialog = await DialogService.ShowAsync<PrintConfirmationDialog>(L["Rechnung gedruckt?"], parameters, options);
            var result = await dialog.Result;

            if (result is not null && !result.Canceled)
            {
                await InvoiceService.MarkAsPrintedAsync(_invoice.Id);
                Snackbar.Add(L["Rechnung als gedruckt markiert"], Severity.Success);
                await LoadInvoice();
            }
        }
        catch (Exception ex)
        {
            Snackbar.Add(L["Fehler: {0}", ex.Message], Severity.Error);
        }
    }

    private static string FormatFileSize(long size)
    {
        const long kb = 1024;
        const long mb = 1024 * 1024;

        if (size >= mb)
        {
            return $"{size / (double)mb:F1} MB";
        }

        if (size >= kb)
        {
            return $"{size / (double)kb:F1} KB";
        }

        return $"{size} B";
    }

    private record ItemSection(InvoiceItem? Header, List<InvoiceItem> Items);

    private List<ItemSection> GetItemSections()
    {
        if (_invoice == null) return [];
        var result = new List<ItemSection>();
        InvoiceItem? currentHeader = null;
        var currentItems = new List<InvoiceItem>();

        foreach (var item in _invoice.Items.OrderBy(i => i.Position))
        {
            if (item.IsHeader)
            {
                result.Add(new ItemSection(currentHeader, currentItems));
                currentHeader = item;
                currentItems = new List<InvoiceItem>();
            }
            else
            {
                currentItems.Add(item);
            }
        }
        result.Add(new ItemSection(currentHeader, currentItems));
        return result.Where(s => s.Header != null || s.Items.Count > 0).ToList();
    }
}

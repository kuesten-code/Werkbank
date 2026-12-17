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
using Kuestencode.Core.Localization;
using Kuestencode.Core.Models;
using Kuestencode.Faktura.Models;
using Kuestencode.Faktura.Services;
using Kuestencode.Faktura.Shared;
using Kuestencode.Faktura.Shared.Components;

namespace Kuestencode.Faktura.Pages.Settings;

public partial class PdfCustomization
{
    [Inject] private IPdfGeneratorService PdfGeneratorService { get; set; } = default!;
    [Inject] private IPreviewService PreviewService { get; set; } = default!;

    private Company _company = new();
    private bool _loading = true;
    private bool _saving = false;
    private int _activeTextTab;
    private DocumentLanguage _textLanguage = DocumentLanguage.German;
    private MudBlazor.Utilities.MudColor _primaryColorValue = new("#1f3a5f");
    private MudBlazor.Utilities.MudColor _accentColorValue = new("#3FA796");

    private bool IsEnglish => _textLanguage == DocumentLanguage.English;

    private DocumentLocalizer DocumentText => DocumentLocalizer.For(_textLanguage);

    private string? HeaderText
    {
        get => IsEnglish ? _company.PdfHeaderTextEn : _company.PdfHeaderText;
        set { if (IsEnglish) _company.PdfHeaderTextEn = value; else _company.PdfHeaderText = value; }
    }

    private string? FooterText
    {
        get => IsEnglish ? _company.PdfFooterTextEn : _company.PdfFooterText;
        set { if (IsEnglish) _company.PdfFooterTextEn = value; else _company.PdfFooterText = value; }
    }

    private string? PaymentNotice
    {
        get => IsEnglish ? _company.PdfPaymentNoticeEn : _company.PdfPaymentNotice;
        set { if (IsEnglish) _company.PdfPaymentNoticeEn = value; else _company.PdfPaymentNotice = value; }
    }

    private string? CreditNoteHeaderText
    {
        get => IsEnglish ? _company.PdfCreditNoteHeaderTextEn : _company.PdfCreditNoteHeaderText;
        set { if (IsEnglish) _company.PdfCreditNoteHeaderTextEn = value; else _company.PdfCreditNoteHeaderText = value; }
    }

    private string? CreditNoteFooterText
    {
        get => IsEnglish ? _company.PdfCreditNoteFooterTextEn : _company.PdfCreditNoteFooterText;
        set { if (IsEnglish) _company.PdfCreditNoteFooterTextEn = value; else _company.PdfCreditNoteFooterText = value; }
    }

    private string? CreditNotePaymentNotice
    {
        get => IsEnglish ? _company.PdfCreditNotePaymentNoticeEn : _company.PdfCreditNotePaymentNotice;
        set { if (IsEnglish) _company.PdfCreditNotePaymentNoticeEn = value; else _company.PdfCreditNotePaymentNotice = value; }
    }

    private byte[]? GeneratePreviewPdf()
    {
        var sample = _activeTextTab == 1
            ? PreviewService.GenerateSampleCreditNote(_company)
            : PreviewService.GenerateSampleInvoice(_company);
        sample.Customer!.DocumentLanguage = _textLanguage;
        return PdfGeneratorService.GeneratePdfWithCompany(sample, _company);
    }

    protected override async Task OnInitializedAsync()
    {
        try
        {
            _company = await CompanyService.GetCompanyAsync();
            _primaryColorValue = new MudBlazor.Utilities.MudColor(_company.PdfPrimaryColor);
            _accentColorValue = new MudBlazor.Utilities.MudColor(_company.PdfAccentColor);
        }
        catch (Exception ex)
        {
            Snackbar.Add(L["Fehler beim Laden: {0}", ex.Message], Severity.Error);
        }
        finally
        {
            _loading = false;
        }
    }

    protected override void OnAfterRender(bool firstRender)
    {
        if (!firstRender)
        {
            _company.PdfPrimaryColor = _primaryColorValue.ToString(MudBlazor.Utilities.MudColorOutputFormats.Hex);
            _company.PdfAccentColor = _accentColorValue.ToString(MudBlazor.Utilities.MudColorOutputFormats.Hex);
        }
    }

    private void SetPrimaryColor(string color)
    {
        _primaryColorValue = new MudBlazor.Utilities.MudColor(color);
        _company.PdfPrimaryColor = color;
    }

    private void SetAccentColor(string color)
    {
        _accentColorValue = new MudBlazor.Utilities.MudColor(color);
        _company.PdfAccentColor = color;
    }

    private async Task HandleSubmit()
    {
        _saving = true;
        try
        {
            _company.PdfPrimaryColor = _primaryColorValue.ToString(MudBlazor.Utilities.MudColorOutputFormats.Hex);
            _company.PdfAccentColor = _accentColorValue.ToString(MudBlazor.Utilities.MudColorOutputFormats.Hex);

            await CompanyService.UpdateCompanyAsync(_company);
            Snackbar.Add(L["PDF-Anpassungen gespeichert"], Severity.Success);
        }
        catch (Exception ex)
        {
            Snackbar.Add(L["Fehler beim Speichern: {0}", ex.Message], Severity.Error);
        }
        finally
        {
            _saving = false;
        }
    }

    private async Task ResetToDefaults()
    {
        var result = await DialogService.ShowMessageBox(
            L["Auf Standard zurücksetzen"],
            L["Möchten Sie wirklich alle PDF-Anpassungen auf die Standardwerte zurücksetzen?"],
            yesText: L["Ja, zurücksetzen"],
            cancelText: L["Abbrechen"]);

        if (result == true)
        {
            _company.PdfLayout = PdfLayout.Klar;
            _company.PdfPrimaryColor = "#1f3a5f";
            _company.PdfAccentColor = "#3FA796";
            _company.PdfHeaderText = null;
            _company.PdfFooterText = null;
            _company.PdfPaymentNotice = null;
            _company.PdfCreditNoteHeaderText = null;
            _company.PdfCreditNoteFooterText = null;
            _company.PdfCreditNotePaymentNotice = null;
            _company.PdfHeaderTextEn = null;
            _company.PdfFooterTextEn = null;
            _company.PdfPaymentNoticeEn = null;
            _company.PdfCreditNoteHeaderTextEn = null;
            _company.PdfCreditNoteFooterTextEn = null;
            _company.PdfCreditNotePaymentNoticeEn = null;

            _primaryColorValue = new MudBlazor.Utilities.MudColor(_company.PdfPrimaryColor);
            _accentColorValue = new MudBlazor.Utilities.MudColor(_company.PdfAccentColor);

            Snackbar.Add(L["Auf Standardwerte zurückgesetzt"], Severity.Info);
        }
    }
}

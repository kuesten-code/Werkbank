using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using MudBlazor;
using Kuestencode.Core.Enums;
using Kuestencode.Core.Localization;
using Kuestencode.Core.Models;
using Kuestencode.Core.Services;
using Kuestencode.Shared.UI.Components.Settings;

namespace Kuestencode.Werkbank.Host.Pages.Settings;

public partial class EmailDesign
{
    private Company _company = new();
    private EmailSettingsModel _model = new();
    private bool _loading = true;
    private bool _saving = false;
    private List<PreviewTab> _previewTabs = new();

    private DocumentLanguage _language = DocumentLanguage.German;

    private record PreviewTab(string Title, string Html);

    // Beispielinhalte mit denselben Belegtexten wie die Module, damit die Vorschau in beiden Sprachen echt aussieht.
    private static readonly Dictionary<string, (string Title, Func<DocumentLocalizer, string> ContentHtml)> ModuleExamples = new()
    {
        ["Faktura"] = ("Rechnung", FakturaExampleHtml),
        ["Offerte"] = ("Angebot", OfferteExampleHtml),
        ["Rapport"] = ("Tätigkeitsnachweis", RapportExampleHtml)
    };

    private const string ExampleTableStyle = "width:100%; border-collapse:collapse; background-color:white; padding:15px; margin:15px 0;";

    private static string FakturaExampleHtml(DocumentLocalizer t) =>
        $"<p>{t["anbei erhalten Sie die Rechnung {0}.", "<strong>RE-2025-001</strong>"]}</p>" +
        $"<table style='{ExampleTableStyle}'>" +
        $"<tr><td><strong>{t["Rechnungsbetrag:"]}</strong></td><td><strong>{t.Money(1190m)}</strong></td></tr>" +
        $"<tr><td><strong>{t["Rechnungsnummer:"]}</strong></td><td>RE-2025-001</td></tr>" +
        $"<tr><td><strong>{t["Rechnungsdatum:"]}</strong></td><td>{t.Date(new DateTime(2025, 1, 17))}</td></tr>" +
        $"<tr><td><strong>{t["Fällig am:"]}</strong></td><td>{t.Date(new DateTime(2025, 1, 31))}</td></tr>" +
        "</table>" +
        $"<p>{t["Die Rechnung finden Sie im Anhang dieser E-Mail als PDF-Datei."]}</p>";

    private static string OfferteExampleHtml(DocumentLocalizer t) =>
        $"<p>{t["anbei erhalten Sie unser Angebot {0}.", "<strong>AN-2025-001</strong>"]}</p>" +
        $"<table style='{ExampleTableStyle}'>" +
        $"<tr><td><strong>{t["Angebotsbetrag:"]}</strong></td><td><strong>{t.Money(3925m)}</strong></td></tr>" +
        $"<tr><td><strong>{t["Angebotsnummer:"]}</strong></td><td>AN-2025-001</td></tr>" +
        $"<tr><td><strong>{t["Angebotsdatum:"]}</strong></td><td>{t.Date(new DateTime(2025, 1, 17))}</td></tr>" +
        $"<tr><td><strong>{t["Gültig bis:"]}</strong></td><td>{t.Date(new DateTime(2025, 2, 15))}</td></tr>" +
        "</table>" +
        $"<p>{t["Das Angebot finden Sie im Anhang dieser E-Mail als PDF-Datei."]}</p>";

    private static string RapportExampleHtml(DocumentLocalizer t)
    {
        var period = $"{t.Date(new DateTime(2025, 1, 1))} - {t.Date(new DateTime(2025, 1, 31))}";
        return $"<p>{t["anbei erhalten Sie den {0} für {1} im Zeitraum {2}.", t["Tätigkeitsnachweis"], "<strong>Musterkunde GmbH</strong>", $"<strong>{period}</strong>"]}</p>" +
            $"<table style='{ExampleTableStyle}'>" +
            $"<tr><td><strong>{t["Kunde:"]}</strong></td><td>Musterkunde GmbH</td></tr>" +
            $"<tr><td><strong>{t["Zeitraum:"]}</strong></td><td>{period}</td></tr>" +
            $"<tr><td><strong>{t["Gesamtstunden:"]}</strong></td><td>{t["{0} Std.", 42.5m.ToString("0.##", t.Culture)]}</td></tr>" +
            "</table>" +
            $"<p>{t["Den Tätigkeitsnachweis finden Sie im Anhang dieser E-Mail als PDF-Datei."]}</p>";
    }

    protected override async Task OnInitializedAsync()
    {
        try
        {
            _company = await CompanyService.GetCompanyAsync();
            _model = FromCompany(_company);
            RebuildPreviews();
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

    private void OnSettingsChanged(EmailSettingsModel model)
    {
        ApplyToCompany(_company, model);
        RebuildPreviews();
    }

    private void OnLanguageChanged(DocumentLanguage language)
    {
        _language = language;
        RebuildPreviews();
    }

    private async Task HandleSubmit()
    {
        _saving = true;
        try
        {
            ApplyToCompany(_company, _model);
            await CompanyService.UpdateCompanyAsync(_company);
            Snackbar.Add(L["E-Mail-Design gespeichert"], Severity.Success);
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
            L["Möchten Sie wirklich alle E-Mail-Design-Einstellungen auf die Standardwerte zurücksetzen?"],
            yesText: L["Ja, zurücksetzen"],
            cancelText: L["Abbrechen"]);

        if (result == true)
        {
            _model = new EmailSettingsModel();
            ApplyToCompany(_company, _model);
            RebuildPreviews();
            Snackbar.Add(L["Auf Standardwerte zurückgesetzt"], Severity.Info);
        }
    }

    private void RebuildPreviews()
    {
        _previewTabs = ModuleRegistry.GetAllModules()
            .Where(m => ModuleExamples.ContainsKey(m.ModuleName))
            .Select(m =>
            {
                var (title, contentHtml) = ModuleExamples[m.ModuleName];
                var html = EmailTemplateRenderer.WrapHtml(_company, contentHtml(DocumentLocalizer.For(_language)), greeting: null, includeClosing: true, _language);
                return new PreviewTab(L[title], html);
            })
            .ToList();
    }

    private static EmailSettingsModel FromCompany(Company company) => new()
    {
        Layout = company.EmailLayout,
        PrimaryColor = company.EmailPrimaryColor,
        AccentColor = company.EmailAccentColor,
        Greeting = company.EmailGreeting,
        Closing = company.EmailClosing,
        GreetingEn = company.EmailGreetingEn,
        ClosingEn = company.EmailClosingEn,
        Signature = company.EmailSignature
    };

    private static void ApplyToCompany(Company company, EmailSettingsModel model)
    {
        company.EmailLayout = model.Layout;
        company.EmailPrimaryColor = model.PrimaryColor;
        company.EmailAccentColor = model.AccentColor;
        company.EmailGreeting = model.Greeting;
        company.EmailClosing = model.Closing;
        company.EmailGreetingEn = model.GreetingEn;
        company.EmailClosingEn = model.ClosingEn;
        company.EmailSignature = model.Signature;
    }
}

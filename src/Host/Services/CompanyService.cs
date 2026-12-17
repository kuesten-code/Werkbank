using Kuestencode.Core.Enums;
using Kuestencode.Core.Interfaces;
using Kuestencode.Core.Models;
using Kuestencode.Werkbank.Host.Data;
using Microsoft.EntityFrameworkCore;

namespace Kuestencode.Werkbank.Host.Services;

/// <summary>
/// Service für Firmenstammdaten-Verwaltung.
/// </summary>
public class CompanyService : ICompanyService
{
    private readonly HostDbContext _context;
    private readonly PasswordEncryptionService _passwordEncryption;
    private readonly ILogger<CompanyService> _logger;

    public CompanyService(HostDbContext context, PasswordEncryptionService passwordEncryption, ILogger<CompanyService> logger)
    {
        _context = context;
        _passwordEncryption = passwordEncryption;
        _logger = logger;
    }

    public async Task<Company> GetCompanyAsync()
    {
        var company = await _context.Companies
            .Include(c => c.AdditionalBankAccounts)
            .FirstOrDefaultAsync();

        if (company == null)
        {
            // Create default company if none exists
            company = new Company
            {
                OwnerFullName = "Max Mustermann",
                BusinessName = "IT-Solutions Mustermann",
                Address = "",
                PostalCode = "",
                City = "",
                Country = "Deutschland",
                TaxNumber = "",
                Email = "",
                BankName = "",
                BankAccount = "",
                IsKleinunternehmer = true,
                DefaultPaymentTermDays = 14,
                EmailLayout = EmailLayout.Klar,
                EmailPrimaryColor = "#0F2A3D",
                EmailAccentColor = "#3FA796",
                EmailGreeting = "Sehr geehrte Damen und Herren,\n\nanbei erhalten Sie Ihre Rechnung.",
                EmailClosing = "Mit freundlichen Grüßen\n\n{{Firmenname}}",
                PdfLayout = PdfLayout.Klar,
                PdfPrimaryColor = "#1f3a5f",
                PdfAccentColor = "#3FA796",
                PdfPaymentNotice = "Bitte überweisen Sie den Betrag bis zum {{Faelligkeitsdatum}} auf unser Konto."
            };

            _context.Companies.Add(company);
            await _context.SaveChangesAsync();
        }

        // Set AccountHolder to OwnerFullName if not set
        if (string.IsNullOrWhiteSpace(company.AccountHolder))
        {
            company.AccountHolder = company.OwnerFullName;
        }

        return company;
    }

    public async Task<Company> UpdateCompanyAsync(Company company)
    {
        var existing = await _context.Companies.FindAsync(company.Id);

        if (existing == null)
        {
            throw new InvalidOperationException("Firma nicht gefunden");
        }

        ValidateFieldLengths(company);

        // Update all properties
        existing.OwnerFullName = company.OwnerFullName;
        existing.BusinessName = company.BusinessName;
        existing.Address = company.Address;
        existing.PostalCode = company.PostalCode;
        existing.City = company.City;
        existing.Country = company.Country;
        existing.TaxNumber = company.TaxNumber;
        existing.VatId = company.VatId;
        existing.IsKleinunternehmer = company.IsKleinunternehmer;
        existing.BankName = company.BankName;
        existing.BankAccount = company.BankAccount;
        existing.Bic = company.Bic;
        existing.AccountHolder = company.AccountHolder;
        existing.Email = company.Email;
        existing.Phone = company.Phone;
        existing.Website = company.Website;
        existing.DefaultPaymentTermDays = company.DefaultPaymentTermDays;
        existing.FooterText = company.FooterText;
        existing.LogoData = company.LogoData;
        existing.LogoContentType = company.LogoContentType;

        // Update SMTP email settings
        existing.SmtpHost = company.SmtpHost;
        existing.SmtpPort = company.SmtpPort;
        existing.SmtpUseSsl = company.SmtpUseSsl;
        existing.SmtpUsername = company.SmtpUsername;

        // Nur verschlüsseln, wenn tatsächlich ein NEUES Klartext-Passwort hereinkommt
        // (die Einstellungsseiten geben bei unverändertem Passwort das bereits gespeicherte
        // SmtpPassword unverändert zurück). Ein Decrypt+Encrypt-Roundtrip des unveränderten
        // Ciphertexts war zuvor fehleranfällig: schlägt Decrypt fehl (z.B. abhanden gekommener
        // DataProtection-Key), behandelt der Fallback den Ciphertext als Klartext und
        // verschlüsselt ihn erneut — bei jedem Speichern ein Stück länger, bis die Spalte überläuft.
        if (!string.IsNullOrWhiteSpace(company.SmtpPassword) && company.SmtpPassword != existing.SmtpPassword)
        {
            existing.SmtpPassword = _passwordEncryption.Encrypt(company.SmtpPassword);
        }
        existing.EmailSenderEmail = company.EmailSenderEmail;
        existing.EmailSenderName = company.EmailSenderName;
        existing.EmailSignature = company.EmailSignature;

        // Update email customization
        existing.EmailLayout = company.EmailLayout;
        existing.EmailPrimaryColor = company.EmailPrimaryColor;
        existing.EmailAccentColor = company.EmailAccentColor;
        existing.EmailGreeting = company.EmailGreeting;
        existing.EmailClosing = company.EmailClosing;
        existing.EmailGreetingEn = company.EmailGreetingEn;
        existing.EmailClosingEn = company.EmailClosingEn;

        // Update PDF customization
        existing.PdfLayout = company.PdfLayout;
        existing.PdfPrimaryColor = company.PdfPrimaryColor;
        existing.PdfAccentColor = company.PdfAccentColor;
        existing.PdfHeaderText = company.PdfHeaderText;
        existing.PdfFooterText = company.PdfFooterText;
        existing.PdfPaymentNotice = company.PdfPaymentNotice;
        existing.PdfCreditNoteHeaderText = company.PdfCreditNoteHeaderText;
        existing.PdfCreditNoteFooterText = company.PdfCreditNoteFooterText;
        existing.PdfCreditNotePaymentNotice = company.PdfCreditNotePaymentNotice;
        existing.PdfHeaderTextEn = company.PdfHeaderTextEn;
        existing.PdfFooterTextEn = company.PdfFooterTextEn;
        existing.PdfPaymentNoticeEn = company.PdfPaymentNoticeEn;
        existing.PdfCreditNoteHeaderTextEn = company.PdfCreditNoteHeaderTextEn;
        existing.PdfCreditNoteFooterTextEn = company.PdfCreditNoteFooterTextEn;
        existing.PdfCreditNotePaymentNoticeEn = company.PdfCreditNotePaymentNoticeEn;

        // Snapshot additional bank accounts before EF can touch the collection.
        var newAccounts = company.AdditionalBankAccounts
            .Select(a => (a.BankName, a.Iban, a.Bic, a.AccountHolder, a.SortOrder))
            .ToList();

        // Detach all tracked AdditionalBankAccount entries so SaveChanges ignores them.
        foreach (var entry in _context.ChangeTracker.Entries<AdditionalBankAccount>().ToList())
            entry.State = EntityState.Detached;

        // Detach() leaves the (now stale) instances sitting in the in-memory collection.
        // Since the DbContext lives for the whole Blazor-Server circuit, a leftover instance
        // here would collide with the next newly-added (still Id=0) entry on the following
        // save and make EF Core throw "another instance with the same key value is already
        // being tracked". Clear the collection and mark it unloaded so the next GetCompanyAsync
        // repopulates it cleanly from the database.
        existing.AdditionalBankAccounts.Clear();
        _context.Entry(existing).Collection(c => c.AdditionalBankAccounts).IsLoaded = false;

        try
        {
            // Save Company entity only — additional bank accounts handled via raw SQL below
            // to avoid EF relationship fixup modifying the navigation collection mid-render.
            await _context.SaveChangesAsync();

            await _context.Database.ExecuteSqlAsync(
                $"DELETE FROM host.\"AdditionalBankAccounts\" WHERE \"CompanyId\" = {existing.Id}");

            for (int i = 0; i < newAccounts.Count; i++)
            {
                var (bankName, iban, bic, accountHolder, sortOrder) = newAccounts[i];
                await _context.Database.ExecuteSqlAsync(
                    $"INSERT INTO host.\"AdditionalBankAccounts\" (\"CompanyId\", \"BankName\", \"Iban\", \"Bic\", \"AccountHolder\", \"SortOrder\") VALUES ({existing.Id}, {bankName}, {iban}, {bic}, {accountHolder}, {sortOrder})");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Fehler beim Speichern der Firma/Bankverbindungen (CompanyId={CompanyId}, Bankverbindungen={Count}, Detail={Detail})",
                existing.Id, newAccounts.Count, ExceptionHelper.Describe(ex));
            throw;
        }

        return existing;
    }

    /// <summary>
    /// Prüft Feldlängen serverseitig, bevor gespeichert wird: der clientseitige
    /// DataAnnotationsValidator validiert nur die auf der jeweils aktuellen Seite
    /// sichtbaren Felder, während UpdateCompanyAsync immer den gesamten Company-Datensatz
    /// zurückschreibt — ein zu langer Wert in einem hier nicht editierten Feld würde sonst
    /// nur als kryptischer Postgres-Fehler ("value too long for type character varying(n)")
    /// ohne Angabe der betroffenen Spalte auftauchen.
    /// </summary>
    private static void ValidateFieldLengths(Company company)
    {
        var fields = new (string Label, string? Value, int MaxLength)[]
        {
            ("Vollständiger Name", company.OwnerFullName, 200),
            ("Geschäftsbezeichnung", company.BusinessName, 200),
            ("Adresse", company.Address, 500),
            ("PLZ", company.PostalCode, 10),
            ("Stadt", company.City, 100),
            ("Land", company.Country, 100),
            ("Steuernummer", company.TaxNumber, 50),
            ("USt-IdNr.", company.VatId, 50),
            ("Bankname", company.BankName, 100),
            ("IBAN", company.BankAccount, 50),
            ("BIC", company.Bic, 11),
            ("Kontoinhaber", company.AccountHolder, 200),
            ("E-Mail", company.Email, 100),
            ("Telefon", company.Phone, 50),
            ("Website", company.Website, 200),
            ("Kleingedrucktes/Fußzeile", company.FooterText, 1000),
            ("SMTP-Host", company.SmtpHost, 200),
            ("SMTP-Benutzername", company.SmtpUsername, 200),
            ("Absender-E-Mail", company.EmailSenderEmail, 200),
            ("Absender-Name", company.EmailSenderName, 200),
            ("E-Mail-Signatur", company.EmailSignature, 2000),
            ("E-Mail-Anrede", company.EmailGreeting, 500),
            ("E-Mail-Grußformel", company.EmailClosing, 500),
            ("E-Mail-Anrede (Englisch)", company.EmailGreetingEn, 500),
            ("E-Mail-Grußformel (Englisch)", company.EmailClosingEn, 500),
            ("PDF-Kopftext", company.PdfHeaderText, 500),
            ("PDF-Fußzeile", company.PdfFooterText, 1000),
            ("PDF-Zahlungshinweis", company.PdfPaymentNotice, 500),
            ("PDF-Kopftext Gutschrift", company.PdfCreditNoteHeaderText, 500),
            ("PDF-Fußzeile Gutschrift", company.PdfCreditNoteFooterText, 1000),
            ("PDF-Zahlungshinweis Gutschrift", company.PdfCreditNotePaymentNotice, 500),
            ("PDF-Kopftext (Englisch)", company.PdfHeaderTextEn, 500),
            ("PDF-Fußzeile (Englisch)", company.PdfFooterTextEn, 1000),
            ("PDF-Zahlungshinweis (Englisch)", company.PdfPaymentNoticeEn, 500),
            ("PDF-Kopftext Gutschrift (Englisch)", company.PdfCreditNoteHeaderTextEn, 500),
            ("PDF-Fußzeile Gutschrift (Englisch)", company.PdfCreditNoteFooterTextEn, 1000),
            ("PDF-Zahlungshinweis Gutschrift (Englisch)", company.PdfCreditNotePaymentNoticeEn, 500),
        };

        var tooLong = fields
            .Where(f => f.Value != null && f.Value.Length > f.MaxLength)
            .Select(f => $"{f.Label} ({f.Value!.Length}/{f.MaxLength} Zeichen)")
            .ToList();

        if (tooLong.Count > 0)
        {
            throw new InvalidOperationException(
                $"Folgende Felder überschreiten die maximal zulässige Länge: {string.Join(", ", tooLong)}. " +
                "Bitte kürzen (auch auf anderen Einstellungsseiten wie E-Mail-Design oder PDF-Anpassung).");
        }
    }

    public async Task<bool> HasCompanyDataAsync()
    {
        var company = await _context.Companies.FirstOrDefaultAsync();

        if (company == null)
        {
            return false;
        }

        return company.HasRequiredData();
    }

    public async Task<bool> IsEmailConfiguredAsync()
    {
        var company = await _context.Companies.FirstOrDefaultAsync();

        if (company == null)
        {
            return false;
        }

        return company.IsEmailConfigured();
    }
}

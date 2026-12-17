using System.Resources;

namespace Kuestencode.Core.Localization;

/// <summary>
/// Meldungen für DataAnnotations (ErrorMessageResourceType), aufgelöst zur Validierungszeit in der UI-Sprache.
/// Schlüssel ist der deutsche Text; fehlt eine Übersetzung, bleibt die Meldung deutsch.
/// </summary>
public static class ValidationMessages
{
    private static readonly ResourceManager Resources = new(typeof(ValidationMessages));

    public static string AbsenderEMailIstErforderlich => Get("Absender-E-Mail ist erforderlich");
    public static string AdresseIstErforderlich => Get("Adresse ist erforderlich");
    public static string AngebotsnummerIstErforderlich => Get("Angebotsnummer ist erforderlich");
    public static string BanknameIstErforderlich => Get("Bankname ist erforderlich");
    public static string BelegnummerIstErforderlich => Get("Belegnummer ist erforderlich");
    public static string BenutzernameIstErforderlich => Get("Benutzername ist erforderlich");
    public static string BeschreibungIstErforderlich => Get("Beschreibung ist erforderlich");
    public static string BestaetigungIstErforderlich => Get("Bestätigung ist erforderlich");
    public static string BetragIstErforderlich => Get("Betrag ist erforderlich");
    public static string BetragMussGroesserAls0Sein => Get("Betrag muss größer als 0 sein");
    public static string BitteGebenSieVorUndNachnamenEin => Get("Bitte geben Sie Vor- und Nachnamen ein");
    public static string DieKundennummerMussImFormatK00001Sein => Get("Die Kundennummer muss im Format 'K00001' sein.");
    public static string DiePostleitzahlMussAus5ZiffernBestehen => Get("Die Postleitzahl muss aus 5 Ziffern bestehen.");
    public static string EMailIstErforderlich => Get("E-Mail ist erforderlich");
    public static string EinzelpreisIstErforderlich => Get("Einzelpreis ist erforderlich");
    public static string EmailIstErforderlich => Get("Email ist erforderlich");
    public static string IBANIstErforderlich => Get("IBAN ist erforderlich");
    public static string KundennummerIstErforderlich => Get("Kundennummer ist erforderlich");
    public static string LandIstErforderlich => Get("Land ist erforderlich");
    public static string LieferantennameIstErforderlich => Get("Lieferantenname ist erforderlich");
    public static string LieferantennummerIstErforderlich => Get("Lieferantennummer ist erforderlich");
    public static string MengeIstErforderlich => Get("Menge ist erforderlich");
    public static string Mindestens8Zeichen => Get("Mindestens 8 Zeichen");
    public static string MwStSatzMussZwischen0Und100Liegen => Get("MwSt-Satz muss zwischen 0 und 100 liegen");
    public static string NameIstErforderlich => Get("Name ist erforderlich");
    public static string PLZIstErforderlich => Get("PLZ ist erforderlich");
    public static string PasswoerterStimmenNichtUeberein => Get("Passwörter stimmen nicht überein");
    public static string PasswortIstErforderlich => Get("Passwort ist erforderlich");
    public static string PortMussZwischen1Und65535Liegen => Get("Port muss zwischen 1 und 65535 liegen");
    public static string ProjektnameIstErforderlich => Get("Projektname ist erforderlich");
    public static string ProjektnummerIstErforderlich => Get("Projektnummer ist erforderlich");
    public static string RechnungsdatumIstErforderlich => Get("Rechnungsdatum ist erforderlich");
    public static string RechnungsnummerIstErforderlich => Get("Rechnungsnummer ist erforderlich");
    public static string SMTPHostIstErforderlich => Get("SMTP Host ist erforderlich");
    public static string SMTPPortIstErforderlich => Get("SMTP Port ist erforderlich");
    public static string StadtIstErforderlich => Get("Stadt ist erforderlich");
    public static string TextIstErforderlich => Get("Text ist erforderlich");
    public static string TitelIstErforderlich => Get("Titel ist erforderlich");
    public static string UngueltigeEMailAdresse => Get("Ungültige E-Mail-Adresse");
    public static string UngueltigeEmailAdresse => Get("Ungültige Email-Adresse");
    public static string UngueltigeIBANFormatDE20Ziffern => Get("Ungültige IBAN (Format: DE + 20 Ziffern)");
    public static string UngueltigeURL => Get("Ungültige URL");
    public static string VollstaendigerNameIstErforderlich => Get("Vollständiger Name ist erforderlich");

    private static string Get(string german) => Resources.GetString(german) ?? german;
}

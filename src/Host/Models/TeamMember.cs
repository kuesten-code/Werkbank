using System.ComponentModel.DataAnnotations;
using Kuestencode.Core.Localization;

namespace Kuestencode.Werkbank.Host.Models;

/// <summary>
/// A team member/employee configured in Host and used across modules for task assignments etc.
/// </summary>
public class TeamMember
{
    public Guid Id { get; set; }

    [Required(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.NameIstErforderlich))]
    [MaxLength(200)]
    public string DisplayName { get; set; } = string.Empty;

    [EmailAddress(ErrorMessageResourceType = typeof(ValidationMessages), ErrorMessageResourceName = nameof(ValidationMessages.UngueltigeEmailAdresse))]
    [MaxLength(200)]
    public string? Email { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Offline-Mitarbeiter haben keinen System-Zugang. Die Sekretärin pflegt ihre Stunden manuell ein.
    /// </summary>
    public bool IsOffline { get; set; } = false;

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Auth
    public UserRole Role { get; set; } = UserRole.Mitarbeiter;

    public int? MitarbeiterRolleId { get; set; }
    public MitarbeiterRolle? MitarbeiterRolle { get; set; }

    /// <summary>
    /// Interner Kostensatz (€/h) für die Projektkalkulation (Lohn + Lohnnebenkosten).
    /// Pro Mitarbeiter, da individuell verhandelt.
    /// </summary>
    public decimal Kostensatz { get; set; }

    public string? PasswordHash { get; set; }

    // Einladung
    public string? InviteToken { get; set; }
    public DateTime? InviteTokenExpires { get; set; }
    public DateTime? InviteAcceptedAt { get; set; }

    // Passwort-Reset
    public string? ResetToken { get; set; }
    public DateTime? ResetTokenExpires { get; set; }

    // Lockout
    public int FailedLoginAttempts { get; set; } = 0;
    public DateTime? LockoutUntil { get; set; }
    public bool IsLockedByAdmin { get; set; } = false;

    /// <summary>
    /// Steht als Claim in jedem ausgestellten Token. Erhöhen macht alle bestehenden Sessions des Nutzers ungültig.
    /// </summary>
    public int SessionVersion { get; set; }

    /// <summary>
    /// Persönliche Oberflächensprache (Culture-Name); null = Sprache der Installation.
    /// </summary>
    [MaxLength(10)]
    public string? UiLanguage { get; set; }

    // TOTP MFA
    public string? TotpSecret { get; set; }
    public bool MfaEnabled { get; set; } = false;
    public string? MfaRecoveryCodes { get; set; }

    // Mobiler Schnellzugang (für Mitarbeiter-Zeiterfassung)
    [MaxLength(20)]
    public string? MobileToken { get; set; }                    // z.B. "a8f3x9k2m4"
    public string? PinHash { get; set; }                        // 4-stellige PIN, gehashed
    public bool MobilePinSet { get; set; } = false;             // PIN bereits gewählt?
    public int MobilePinFailedAttempts { get; set; } = 0;       // Fehlversuche
    public bool MobileTokenLocked { get; set; } = false;        // Nach 3 Fehlversuchen gesperrt

    // Computed
    public bool HasCompletedSetup => InviteAcceptedAt.HasValue;

    public bool CanSignIn => IsActive && !IsOffline && !IsLockedByAdmin;

    public void RevokeSessions() => SessionVersion++;
}


using Kuestencode.Shared.Contracts.Host;
using Microsoft.Extensions.Localization;

namespace Kuestencode.Werkbank.Host.Pages.TeamMembers;

/// <summary>
/// Anzeigenamen der Rollen für Liste, Auswahlfeld und Auswahlwert – das Auswahlfeld zeigte sonst den Enum-Namen.
/// </summary>
public static class RoleLabels
{
    public static string For(IStringLocalizer l, UserRole role) => role switch
    {
        UserRole.Admin => l["Admin"],
        UserRole.Buero => l["Büro"],
        _ => l["Mitarbeiter"]
    };
}

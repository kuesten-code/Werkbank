using Kuestencode.Shared.Contracts.Host;
using Kuestencode.Shared.Contracts.Navigation;
using Kuestencode.Shared.UI.Services;
using Kuestencode.Werkbank.Host.Models.Feedback;
using Kuestencode.Werkbank.Host.Services.Feedback;

namespace Kuestencode.Werkbank.Host.Services;

public interface IHostNavigationService
{
    List<NavItemDto> GetNavigationItems();
    List<NavItemDto> GetVisibleNavigationItems(UserRole currentUserRole, bool authEnabled);
}

public class HostNavigationService : IHostNavigationService
{
    private static readonly List<UserRole> AllRoles = new() { UserRole.Admin, UserRole.Buero, UserRole.Mitarbeiter };

    private readonly IModuleRegistry _moduleRegistry;
    private readonly IFeedbackModeState _feedbackMode;

    public HostNavigationService(IModuleRegistry moduleRegistry, IFeedbackModeState feedbackMode)
    {
        _moduleRegistry = moduleRegistry;
        _feedbackMode = feedbackMode;
    }

    public List<NavItemDto> GetNavigationItems()
    {
        var items = new List<NavItemDto>
        {
            new NavItemDto
            {
                Label = "Werkbank",
                Href = "/",
                Icon = "/company/logos/Werkbank_Logo.png",
                Type = NavItemType.Link
                // No AllowedRoles = accessible for all
            },
            new NavItemDto
            {
                Label = "Kunden",
                Href = "/customers",
                Icon = "",
                Type = NavItemType.Link,
                AllowedRoles = new List<UserRole> { UserRole.Buero, UserRole.Admin }
            },
            new NavItemDto
            {
                Label = "Mitarbeiter (Mehrzahl)",
                Href = "/team-members",
                Icon = "",
                Type = NavItemType.Link,
                AllowedRoles = new List<UserRole> { UserRole.Admin }
            }
        };

        var modules = _moduleRegistry.GetAllModules();
        var moduleOrder = modules
            .Select((module, index) => new
            {
                Module = module,
                Index = index,
                Priority = GetModulePriority(module.ModuleName)
            })
            .OrderBy(entry => entry.Priority.HasValue ? 0 : 1)
            .ThenBy(entry => entry.Priority ?? int.MaxValue)
            .ThenBy(entry => entry.Priority.HasValue ? entry.Module.ModuleName : string.Empty)
            .ThenBy(entry => entry.Priority.HasValue ? 0 : entry.Index);

        // Collect all Settings items from modules
        var moduleSettingsItems = new List<NavItemDto>();

        foreach (var entry in moduleOrder)
        {
            var module = entry.Module;
            if (module.NavigationItems.Count == 0)
            {
                continue;
            }

            // Separate Settings items from regular navigation items
            var regularItems = module.NavigationItems.Where(item => item.Type != NavItemType.Settings).ToList();
            var settingsItems = module.NavigationItems.Where(item => item.Type == NavItemType.Settings).ToList();

            // Add regular navigation items
            if (regularItems.Count > 0)
            {
                items.Add(new NavItemDto { Type = NavItemType.Divider });
                items.AddRange(regularItems);
            }

            // Collect settings for aggregation
            moduleSettingsItems.AddRange(settingsItems);
        }

        // Über die Host-Navigation erscheinen die Feedback-Links auch in allen Modulen.
        var feedbackItems = BuildFeedbackItems(_feedbackMode.Role);
        if (feedbackItems.Count > 0)
        {
            items.Add(new NavItemDto { Type = NavItemType.Divider });
            items.AddRange(feedbackItems);
        }

        // Build aggregated Einstellungen group
        var settingsGroup = BuildSettingsGroup(moduleSettingsItems);
        items.Add(new NavItemDto { Type = NavItemType.Divider });
        items.Add(settingsGroup);

        return items;
    }

    public List<NavItemDto> GetVisibleNavigationItems(UserRole currentUserRole, bool authEnabled)
    {
        var allItems = GetNavigationItems();

        if (!authEnabled)
        {
            return allItems;
        }

        return NavigationFilterService.FilterNavigationByRole(allItems, currentUserRole);
    }

    private static List<NavItemDto> BuildFeedbackItems(FeedbackRole role) => role switch
    {
        FeedbackRole.Client => new List<NavItemDto>
        {
            new() { Label = "Problem melden", Href = "/feedback/new", Icon = "", Type = NavItemType.Link, AllowedRoles = AllRoles },
            new() { Label = "Meine Meldungen", Href = "/feedback", Icon = "", Type = NavItemType.Link, AllowedRoles = AllRoles }
        },
        FeedbackRole.Hub => new List<NavItemDto>
        {
            new()
            {
                Label = "Feedback-Hub", Href = "/feedback/hub", Icon = "", Type = NavItemType.Link,
                AllowedRoles = new List<UserRole> { UserRole.Admin }
            }
        },
        _ => new List<NavItemDto>()
    };

    private static NavItemDto BuildSettingsGroup(List<NavItemDto> moduleSettingsItems)
    {
        // Group settings by category
        var settingsByCategory = new Dictionary<NavSettingsCategory, List<NavItemDto>>
        {
            { NavSettingsCategory.Allgemein, new List<NavItemDto>() },
            { NavSettingsCategory.Vorlagen, new List<NavItemDto>() },
            { NavSettingsCategory.Dokumente, new List<NavItemDto>() },
            { NavSettingsCategory.Versand, new List<NavItemDto>() },
            { NavSettingsCategory.Abrechnung, new List<NavItemDto>() },
            { NavSettingsCategory.Buchhaltung, new List<NavItemDto>() }
        };

        // Add Host settings to "Allgemein" - nur Admin
        settingsByCategory[NavSettingsCategory.Allgemein].Add(new NavItemDto
        {
            Label = "Firmendaten",
            Href = "/settings/company",
            Icon = "",
            Type = NavItemType.Link,
            AllowedRoles = new List<UserRole> { UserRole.Admin }
        });

        settingsByCategory[NavSettingsCategory.Allgemein].Add(new NavItemDto
        {
            Label = "Authentifizierung",
            Href = "/settings/auth",
            Icon = "",
            Type = NavItemType.Link,
            AllowedRoles = new List<UserRole> { UserRole.Admin }
        });

        settingsByCategory[NavSettingsCategory.Allgemein].Add(new NavItemDto
        {
            Label = "Nummernkreise",
            Href = "/settings/nummernkreise",
            Icon = "",
            Type = NavItemType.Link,
            AllowedRoles = new List<UserRole> { UserRole.Admin }
        });

        // Sicherheit - alle eingeloggten Benutzer (MFA-Einrichtung für sich selbst)
        settingsByCategory[NavSettingsCategory.Allgemein].Add(new NavItemDto
        {
            Label = "Sicherheit (MFA)",
            Href = "/settings/security",
            Icon = "",
            Type = NavItemType.Link,
            AllowedRoles = new List<UserRole> { UserRole.Admin, UserRole.Buero, UserRole.Mitarbeiter }
        });

        settingsByCategory[NavSettingsCategory.Allgemein].Add(new NavItemDto
        {
            Label = "Backup",
            Href = "/settings/backup",
            Icon = "",
            Type = NavItemType.Link,
            AllowedRoles = new List<UserRole> { UserRole.Admin }
        });

        settingsByCategory[NavSettingsCategory.Allgemein].Add(new NavItemDto
        {
            Label = "Feedback",
            Href = "/settings/feedback",
            Icon = "",
            Type = NavItemType.Link,
            AllowedRoles = new List<UserRole> { UserRole.Admin }
        });

        settingsByCategory[NavSettingsCategory.Allgemein].Add(new NavItemDto
        {
            Label = "Modulsteuerung",
            Href = "/settings/modulsteuerung",
            Icon = "",
            Type = NavItemType.Link,
            AllowedRoles = new List<UserRole> { UserRole.Admin }
        });

        // Add Host email settings to "Versand" - nur Admin
        settingsByCategory[NavSettingsCategory.Versand].Add(new NavItemDto
        {
            Label = "SMTP-Server",
            Href = "/settings/email",
            Icon = "",
            Type = NavItemType.Link,
            AllowedRoles = new List<UserRole> { UserRole.Admin }
        });

        // Add Host email design settings to "Vorlagen" - nur Admin
        settingsByCategory[NavSettingsCategory.Vorlagen].Add(new NavItemDto
        {
            Label = "E-Mail-Design",
            Href = "/settings/email-design",
            Icon = "",
            Type = NavItemType.Link,
            AllowedRoles = new List<UserRole> { UserRole.Admin }
        });

        // Abrechnungsrollen - nur Admin
        settingsByCategory[NavSettingsCategory.Abrechnung].Add(new NavItemDto
        {
            Label = "Abrechnungsrollen",
            Href = "/settings/mitarbeiter-rollen",
            Icon = "",
            Type = NavItemType.Link,
            AllowedRoles = new List<UserRole> { UserRole.Admin }
        });

        settingsByCategory[NavSettingsCategory.Abrechnung].Add(new NavItemDto
        {
            Label = "Positionen",
            Href = "/settings/positionen",
            Icon = "",
            Type = NavItemType.Link,
            AllowedRoles = new List<UserRole> { UserRole.Admin }
        });

        // Distribute module settings by category
        foreach (var moduleSettings in moduleSettingsItems)
        {
            var category = moduleSettings.Category ?? NavSettingsCategory.Allgemein;

            if (!string.IsNullOrEmpty(moduleSettings.Href))
            {
                // Direct link - preserve AllowedRoles
                settingsByCategory[category].Add(new NavItemDto
                {
                    Label = moduleSettings.Label,
                    Href = moduleSettings.Href,
                    Icon = moduleSettings.Icon,
                    Type = NavItemType.Link,
                    AllowedRoles = moduleSettings.AllowedRoles
                });
            }
            else if (moduleSettings.Children.Count > 0)
            {
                // Multiple children - add them all to the category (they already have AllowedRoles)
                settingsByCategory[category].AddRange(moduleSettings.Children);
            }
        }

        // Build category groups (only include non-empty categories)
        var settingsChildren = new List<NavItemDto>();

        var categoryLabels = new Dictionary<NavSettingsCategory, string>
        {
            { NavSettingsCategory.Allgemein, "Allgemein" },
            { NavSettingsCategory.Vorlagen, "Vorlagen" },
            { NavSettingsCategory.Dokumente, "Dokumente" },
            { NavSettingsCategory.Versand, "Versand" },
            { NavSettingsCategory.Abrechnung, "Abrechnung" },
            { NavSettingsCategory.Buchhaltung, "Buchhaltung" }
        };

        foreach (var (category, items) in settingsByCategory)
        {
            if (items.Count == 0) continue;

            // If only one item, show it directly without a subgroup
            if (items.Count == 1)
            {
                settingsChildren.Add(new NavItemDto
                {
                    Label = categoryLabels[category],
                    Href = items[0].Href,
                    Icon = "",
                    Type = NavItemType.Link,
                    AllowedRoles = items[0].AllowedRoles
                });
            }
            else
            {
                settingsChildren.Add(new NavItemDto
                {
                    Label = categoryLabels[category],
                    Icon = "",
                    Type = NavItemType.Group,
                    Children = items
                });
            }
        }

        return new NavItemDto
        {
            Label = "Einstellungen",
            Icon = "",
            Type = NavItemType.Group,
            Children = settingsChildren,
            AllowedRoles = new List<UserRole> { UserRole.Admin }
        };
    }

    private static int? GetModulePriority(string moduleName)
    {
        return moduleName switch
        {
            "Faktura" => 1,
            "Offerte" => 2,
            "Rapport" => 3,
            "Acta"    => 4,
            "Recepta" => 5,
            "Saldo"   => 6,
            "Locatio" => 7,
            _ => null
        };
    }
}

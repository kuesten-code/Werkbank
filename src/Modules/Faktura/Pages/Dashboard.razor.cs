using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.JSInterop;
using MudBlazor;
using Kuestencode.Core.Enums;
using Kuestencode.Core.Models;
using Kuestencode.Faktura.Models;
using Kuestencode.Faktura.Models.Dashboard;
using Kuestencode.Faktura.Services;
using Kuestencode.Faktura.Shared;
using Kuestencode.Faktura.Shared.Components;

namespace Kuestencode.Faktura.Pages;

public partial class Dashboard
{
    private DashboardSummary _summary = new();
    private List<ActivityItem> _activities = new();

    private bool _loadingSummary = true;
    private bool _loadingActivities = true;

    private bool _summaryError = false;
    private bool _activitiesError = false;

    private System.Globalization.CultureInfo _culture = new System.Globalization.CultureInfo("de-DE");
    private Guid _refreshKey = Guid.NewGuid();

    protected override void OnInitialized()
    {
        NavigationManager.LocationChanged += HandleLocationChanged;
    }

    protected override async Task OnInitializedAsync()
    {
        await LoadDashboardDataAsync();
    }

    private void HandleLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        // Nur neu laden wenn wir auf die Startseite navigieren
        var uri = new Uri(e.Location);
        if (uri.AbsolutePath == "/" || uri.AbsolutePath == "")
        {
            _refreshKey = Guid.NewGuid(); // Force re-render
            InvokeAsync(async () =>
            {
                await LoadDashboardDataAsync();
                StateHasChanged();
            });
        }
    }

    public void Dispose()
    {
        NavigationManager.LocationChanged -= HandleLocationChanged;
    }

    private async Task LoadDashboardDataAsync()
    {
        _loadingSummary = true;
        _loadingActivities = true;
        _summaryError = false;
        _activitiesError = false;

        await LoadSummaryAsync();
        await LoadActivitiesAsync();
    }

    private async Task LoadSummaryAsync()
    {
        try
        {
            _summary = await DashboardService.GetSummaryAsync();
        }
        catch
        {
            _summaryError = true;
        }
        finally
        {
            _loadingSummary = false;
        }
    }

    private async Task LoadActivitiesAsync()
    {
        try
        {
            var activities = await DashboardService.GetRecentActivitiesAsync(5);
            _activities = activities.ToList();
        }
        catch
        {
            _activitiesError = true;
        }
        finally
        {
            _loadingActivities = false;
        }
    }

    private string GetRelativeTime(DateTime date)
    {
        var timeSpan = DateTime.Now - date;

        if (timeSpan.TotalMinutes < 1)
            return L["gerade eben"];
        if (timeSpan.TotalMinutes < 60)
            return L["vor {0} Min.", (int)timeSpan.TotalMinutes];
        if (timeSpan.TotalHours < 24)
            return L["vor {0} Std.", (int)timeSpan.TotalHours];
        if (timeSpan.TotalDays < 7)
        {
            var days = (int)timeSpan.TotalDays;
            return days == 1 ? L["vor 1 Tag"] : L["vor {0} Tagen", days];
        }

        return date.ToString("dd.MM.yyyy");
    }
}

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using MudBlazor;
using Kuestencode.Core.Interfaces;
using Kuestencode.Core.Models;
using Kuestencode.Werkbank.Host.Services;

namespace Kuestencode.Werkbank.Host.Pages.Customers;

public partial class Edit
{
    [Parameter]
    public int Id { get; set; }

    private Customer? _customer;
    private bool _loading = true;
    private bool _saving = false;
    private string? _errorMessage;

    protected override async Task OnInitializedAsync()
    {
        await LoadCustomer();
    }

    private async Task LoadCustomer()
    {
        _loading = true;
        try
        {
            _customer = await CustomerService.GetByIdAsync(Id);
        }
        catch (Exception ex)
        {
            _errorMessage = L["Fehler beim Laden des Kunden: {0}", ex.Message];
        }
        finally
        {
            _loading = false;
        }
    }

    private async Task HandleSubmit()
    {
        if (_customer == null) return;

        _saving = true;
        _errorMessage = null;

        try
        {
            await CustomerService.UpdateAsync(_customer);
            Snackbar.Add(L["Kunde '{0}' wurde erfolgreich aktualisiert.", _customer.Name], Severity.Success);
            NavigationManager.NavigateTo("/customers");
        }
        catch (Exception ex)
        {
            _errorMessage = L["Fehler beim Speichern: {0}", ex.Message];
        }
        finally
        {
            _saving = false;
        }
    }

    private async Task DeleteCustomer()
    {
        if (_customer == null) return;

        bool? result = await DialogService.ShowMessageBox(
            L["Kunde löschen"],
            L["Möchten Sie den Kunden '{0}' wirklich löschen?", _customer.Name],
            yesText: L["Löschen"],
            cancelText: L["Abbrechen"]);

        if (result == true)
        {
            try
            {
                await CustomerService.DeleteAsync(_customer.Id);
                Snackbar.Add(L["Kunde '{0}' wurde gelöscht.", _customer.Name], Severity.Success);
                NavigationManager.NavigateTo("/customers");
            }
            catch (Exception ex)
            {
                _errorMessage = L["Fehler beim Löschen: {0}", ex.Message];
            }
        }
    }

    private void Cancel()
    {
        NavigationManager.NavigateTo("/customers");
    }
}

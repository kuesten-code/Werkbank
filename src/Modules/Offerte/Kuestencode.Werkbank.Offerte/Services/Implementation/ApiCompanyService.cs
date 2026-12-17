using Kuestencode.Core.Interfaces;
using Kuestencode.Core.Models;
using Kuestencode.Shared.ApiClients;

namespace Kuestencode.Werkbank.Offerte.Services;

/// <summary>
/// Implementation of ICompanyService that communicates with Host via HTTP API.
/// Used when Offerte runs as a standalone microservice.
/// </summary>
public class ApiCompanyService : ICompanyService
{
    private readonly IHostApiClient _hostApiClient;
    private readonly ILogger<ApiCompanyService> _logger;

    public ApiCompanyService(IHostApiClient hostApiClient, ILogger<ApiCompanyService> logger)
    {
        _hostApiClient = hostApiClient;
        _logger = logger;
    }

    public async Task<Company> GetCompanyAsync()
    {
        try
        {
            var companyDto = await _hostApiClient.GetCompanyAsync();
            if (companyDto == null)
            {
                throw new InvalidOperationException("Company data not found in Host");
            }

            return companyDto.ToCompany();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching company data from Host API");
            throw;
        }
    }

    public async Task<Company> UpdateCompanyAsync(Company company)
    {
        await _hostApiClient.UpdateCompanyAsync(company.ToUpdateRequest());
        return await GetCompanyAsync();
    }

    public async Task<bool> HasCompanyDataAsync()
    {
        var company = await GetCompanyAsync();
        return !string.IsNullOrWhiteSpace(company.OwnerFullName);
    }

    public async Task<bool> IsEmailConfiguredAsync()
    {
        var company = await GetCompanyAsync();
        return !string.IsNullOrWhiteSpace(company.SmtpHost) &&
               company.SmtpPort.HasValue &&
               company.SmtpPort.Value > 0 &&
               !string.IsNullOrWhiteSpace(company.SmtpUsername);
    }
}

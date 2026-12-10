using Kuestencode.Werkbank.Locatio.Domain.Dtos;
using Kuestencode.Werkbank.Locatio.Domain.Entities;

namespace Kuestencode.Werkbank.Locatio.Services;

public interface IEinheitsbildService
{
    /// <summary>Bilder in Upload-Reihenfolge, ohne Dateiinhalte.</summary>
    Task<List<Einheitsbild>> GetByEinheitAsync(Guid einheitId);

    Task AddAsync(Guid einheitId, DateiUpload datei);
    Task DeleteAsync(Guid id);
}

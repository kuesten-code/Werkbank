namespace Kuestencode.Werkbank.Locatio.Domain.Entities;

/// <summary>
/// Foto einer Mieteinheit, z. B. zum Zustand oder für die Neuvermietung. Die Bilddatei liegt als Dokument bei.
/// </summary>
public class Einheitsbild
{
    public Guid Id { get; set; }
    public Guid MieteinheitId { get; set; }
    public Guid DokumentId { get; set; }
    public DateTime CreatedAt { get; set; }
}

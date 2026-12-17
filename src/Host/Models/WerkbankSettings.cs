using System.ComponentModel.DataAnnotations;

namespace Kuestencode.Werkbank.Host.Models;

public class WerkbankSettings
{
    public Guid Id { get; set; }
    public string? BaseUrl { get; set; }
    public bool AuthEnabled { get; set; } = false;

    /// <summary>
    /// Oberflächensprache für alle ohne eigene Wahl (Culture-Name, z. B. "de-DE"); im Setup gewählt.
    /// </summary>
    [MaxLength(10)]
    public string UiLanguage { get; set; } = "de-DE";
}

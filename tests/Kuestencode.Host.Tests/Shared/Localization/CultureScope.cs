using System.Globalization;

namespace Kuestencode.Host.Tests.Shared.Localization;

/// <summary>
/// Setzt Kultur und UI-Kultur für die Dauer eines Tests, unabhängig von der Spracheinstellung der Build-Maschine.
/// </summary>
public sealed class CultureScope : IDisposable
{
    private readonly CultureInfo _culture = CultureInfo.CurrentCulture;
    private readonly CultureInfo _uiCulture = CultureInfo.CurrentUICulture;

    public CultureScope(CultureInfo culture)
    {
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }

    public void Dispose()
    {
        CultureInfo.CurrentCulture = _culture;
        CultureInfo.CurrentUICulture = _uiCulture;
    }
}

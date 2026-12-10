using System.Globalization;

namespace Kuestencode.Werkbank.Locatio.Shared;

/// <summary>
/// MudBlazor 8 rendert ein MudNumericField ohne Culture als &lt;input type="number"&gt;, schreibt den Wert aber
/// deutsch formatiert hinein ("800,00"). Der Browser verwirft das: Das Feld bleibt leer, auch nach Pfeiltasten.
/// Mit gesetzter Culture wird es ein Textfeld, das deutsche Zahlen anzeigt und annimmt.
/// </summary>
public static class Zahlenfeld
{
    public static CultureInfo Kultur => CultureInfo.CurrentCulture;
}

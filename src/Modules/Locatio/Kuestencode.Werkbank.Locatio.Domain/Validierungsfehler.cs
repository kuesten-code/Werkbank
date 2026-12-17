namespace Kuestencode.Werkbank.Locatio.Domain;

/// <summary>
/// Fachlicher Fehler, den die Oberfläche übersetzt anzeigt. Message bleibt deutsch für Logs und API.
/// </summary>
public class Validierungsfehler : InvalidOperationException
{
    public Validierungsfehler(string text, params object[] argumente) : this(new Meldung(text, argumente))
    {
    }

    private Validierungsfehler(Meldung meldung) : base(meldung.ToString())
    {
        Meldung = meldung;
    }

    public Meldung Meldung { get; }
}

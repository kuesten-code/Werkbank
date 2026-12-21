namespace Kuestencode.Werkbank.Recepta.Services;

/// <summary>
/// Recepta speichert Acta-Projekte als Guid, Acta liefert aber eine int-ExternalId.
/// Die Abbildung muss mit Acta (StundensatzService) übereinstimmen, sonst findet Acta die Projektkosten nicht.
/// </summary>
public static class ActaProjectGuid
{
    public static Guid From(int externalId)
    {
        var bytes = new byte[16];
        BitConverter.GetBytes(externalId).CopyTo(bytes, 0);
        bytes[4] = 0xAC;
        bytes[5] = 0x7A;
        return new Guid(bytes);
    }
}

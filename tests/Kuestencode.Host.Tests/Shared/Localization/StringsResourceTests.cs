using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using FluentAssertions;
using Kuestencode.Shared.UI.Localization;
using Xunit;

namespace Kuestencode.Host.Tests.Shared.Localization;

/// <summary>
/// Wächter für die englische Oberfläche: Jeder L["..."]-Text im Quellcode braucht eine Übersetzung,
/// und Übersetzungen müssen dieselben Platzhalter verwenden, sonst wirft string.Format zur Laufzeit.
/// </summary>
public partial class StringsResourceTests
{
    private static readonly Dictionary<string, string> English = LoadEnglish();

    [Fact]
    public void JederTextImQuellcode_HatEineEnglischeUebersetzung()
    {
        var fehlend = SourceKeys().Where(k => !English.ContainsKey(k)).Order().ToList();

        fehlend.Should().BeEmpty("neue UI-Texte müssen in Strings.en.resx übersetzt werden");
    }

    [Fact]
    public void Uebersetzungen_VerwendenDieselbenPlatzhalter()
    {
        var abweichend = English
            .Where(e => !Placeholders(e.Key).SetEquals(Placeholders(e.Value)))
            .Select(e => e.Key)
            .ToList();

        abweichend.Should().BeEmpty();
    }

    [Fact]
    public void Uebersetzungen_SindNichtLeer()
    {
        English.Where(e => string.IsNullOrWhiteSpace(e.Value)).Should().BeEmpty();
    }

    private static Dictionary<string, string> LoadEnglish()
    {
        var resources = new ResourceManager(typeof(Strings));
        var set = resources.GetResourceSet(new CultureInfo("en"), createIfNotExists: true, tryParents: false)!;
        return set.Cast<DictionaryEntry>().ToDictionary(e => (string)e.Key, e => (string)e.Value!);
    }

    private static HashSet<string> Placeholders(string text) =>
        PlaceholderPattern().Matches(text).Select(m => m.Groups[1].Value).ToHashSet();

    private static IEnumerable<string> SourceKeys()
    {
        var src = Path.Combine(RepositoryRoot(), "src");
        var files = new[] { "*.razor", "*.cs", "*.cshtml" }
            .SelectMany(pattern => Directory.EnumerateFiles(src, pattern, SearchOption.AllDirectories))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                        && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));

        foreach (var file in files)
        {
            foreach (Match match in KeyPattern().Matches(File.ReadAllText(file)))
            {
                var raw = match.Groups[2].Value;
                yield return match.Groups[1].Value == "@" ? raw.Replace("\"\"", "\"") : Regex.Unescape(raw);
            }
        }
    }

    private static string RepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Kuestencode.Werkbank.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repository-Wurzel nicht gefunden.");
    }

    /// <summary>Locatio übergibt Texte aus Services als <c>Meldung</c>/<c>Validierungsfehler</c>, übersetzt erst in der Oberfläche.</summary>
    [GeneratedRegex(@"\b(?:[lL]\[|Texte\[|Meldung\(|Validierungsfehler\()\s*(@?)""((?:[^""\\]|\\.|"""")*)""")]
    private static partial Regex KeyPattern();

    [GeneratedRegex(@"(?<!\{)\{(\d+)(?:[,:][^}]*)?\}(?!\})")]
    private static partial Regex PlaceholderPattern();
}

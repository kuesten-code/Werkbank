using System.Collections;
using System.Globalization;
using System.Resources;
using System.Text.RegularExpressions;
using FluentAssertions;
using Kuestencode.Core.Enums;
using Kuestencode.Core.Localization;
using Xunit;

namespace Kuestencode.Core.Tests.Localization;

public partial class DocumentLocalizerTests
{
    private static readonly DocumentLocalizer German = DocumentLocalizer.German;
    private static readonly DocumentLocalizer English = DocumentLocalizer.English;

    [Fact]
    public void For_LiefertDieZurSpracheGehoerendeInstanz()
    {
        DocumentLocalizer.For(DocumentLanguage.German).Should().BeSameAs(German);
        DocumentLocalizer.For(DocumentLanguage.English).Should().BeSameAs(English);
        German.Language.Should().Be(DocumentLanguage.German);
        English.Language.Should().Be(DocumentLanguage.English);
    }

    [Fact]
    public void Indexer_DeutschLiefertDenSchluessel_EnglischDieUebersetzung()
    {
        German["Rechnung"].Should().Be("Rechnung");
        English["Rechnung"].Should().Be("Invoice");
    }

    [Fact]
    public void Indexer_UnbekannterSchluesselBleibtDeutsch()
    {
        English["Diesen Text gibt es nicht"].Should().Be("Diesen Text gibt es nicht");
    }

    [Fact]
    public void Indexer_MitArgumentenFormatiertInDerBelegkultur()
    {
        German["Rabatt ({0}%):", 2.5m].Should().Be("Rabatt (2,5%):");
        English["Rabatt ({0}%):", 2.5m].Should().Be("Discount (2.5%):");
    }

    [Fact]
    public void DatumUndBetrag_DeutschUndEnglischMitEuro()
    {
        var date = new DateTime(2026, 3, 5);

        German.Date(date).Should().Be("05.03.2026");
        German.Money(1234.5m).Should().Be("1.234,50 €");
        English.Date(date).Should().Be("05/03/2026");
        English.Money(1234.5m).Should().Be("€1,234.50");
    }

    [Fact]
    public void Choose_WaehltDieFassungDerSprache()
    {
        German.Choose("Deutsch", "English").Should().Be("Deutsch");
        English.Choose("Deutsch", "English").Should().Be("English");
        English.Choose("Deutsch", null).Should().BeNull();
    }

    [Fact]
    public void HtmlLanguage_IstDerZweibuchstabigeSprachcode()
    {
        German.HtmlLanguage.Should().Be("de");
        English.HtmlLanguage.Should().Be("en");
    }

    [Fact]
    public void JederBelegtextImQuellcode_HatEineEnglischeUebersetzung()
    {
        var englisch = LoadEnglish();
        var fehlend = SourceKeys().Where(k => !englisch.ContainsKey(k)).Distinct().Order().ToList();

        fehlend.Should().BeEmpty("neue Belegtexte müssen in DocumentLocalizer.en.resx übersetzt werden");
    }

    [Fact]
    public void Uebersetzungen_VerwendenDieselbenPlatzhalterUndSindNichtLeer()
    {
        var englisch = LoadEnglish();

        englisch.Where(e => !Placeholders(e.Key).SetEquals(Placeholders(e.Value))).Select(e => e.Key).Should().BeEmpty();
        englisch.Where(e => string.IsNullOrWhiteSpace(e.Value)).Should().BeEmpty();
    }

    private static Dictionary<string, string> LoadEnglish()
    {
        var resources = new ResourceManager(typeof(DocumentLocalizer));
        var set = resources.GetResourceSet(new CultureInfo("en"), createIfNotExists: true, tryParents: false)!;
        return set.Cast<DictionaryEntry>().ToDictionary(e => (string)e.Key, e => (string)e.Value!);
    }

    private static HashSet<string> Placeholders(string text) =>
        PlaceholderPattern().Matches(text).Select(m => m.Groups[1].Value).ToHashSet();

    private static IEnumerable<string> SourceKeys()
    {
        var src = Path.Combine(RepositoryRoot(), "src");
        var files = new[] { "*.razor", "*.cs" }
            .SelectMany(pattern => Directory.EnumerateFiles(src, pattern, SearchOption.AllDirectories))
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                        && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));

        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            if (!text.Contains("DocumentLocalizer") && !text.Contains("DocumentText"))
                continue;

            foreach (Match match in KeyPattern().Matches(text))
            {
                yield return Regex.Unescape(match.Groups[1].Value);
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

    // Belegtexte laufen über t[...], _t[...], DocumentText[...] oder DocumentLocalizer.For(...)[...]
    [GeneratedRegex(@"(?:(?<![\w.])(?:_?t|DocumentText)|DocumentLocalizer\.For\((?:[^()]|\([^()]*\))*\))\[""((?:[^""\\]|\\.)*)""")]
    private static partial Regex KeyPattern();

    [GeneratedRegex(@"(?<!\{)\{(\d+)(?:[,:][^}]*)?\}(?!\})")]
    private static partial Regex PlaceholderPattern();
}

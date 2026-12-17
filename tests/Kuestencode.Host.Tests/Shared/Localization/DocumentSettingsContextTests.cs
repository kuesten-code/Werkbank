using FluentAssertions;
using Kuestencode.Core.Localization;
using Kuestencode.Shared.UI.Components.Settings;
using Xunit;

namespace Kuestencode.Host.Tests.Shared.Localization;

public class DocumentSettingsContextTests
{
    public static TheoryData<string> NoticePlaceholders => new()
    {
        DocumentSettingsContext.Rechnung.NoticeFieldPlaceholder,
        DocumentSettingsContext.Angebot.NoticeFieldPlaceholder,
        DocumentSettingsContext.Taetigkeit.NoticeFieldPlaceholder,
        DocumentSettingsContext.Allgemein.NoticeFieldPlaceholder
    };

    // Der Editor zeigt den Beispieltext in der gewählten Belegsprache; der Schlüssel kommt dynamisch aus dem Kontext
    [Theory]
    [MemberData(nameof(NoticePlaceholders))]
    public void HinweisPlatzhalter_HatEineEnglischeFassung(string placeholder)
    {
        DocumentLocalizer.English[placeholder].Should().NotBe(placeholder);
    }
}

using System.Security.Claims;
using FluentAssertions;
using Kuestencode.Shared.UI.Localization;
using Kuestencode.Werkbank.Host.Data;
using Kuestencode.Werkbank.Host.Middleware;
using Kuestencode.Werkbank.Host.Models;
using Kuestencode.Werkbank.Host.Services.Localization;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Kuestencode.Host.Tests.Services.Localization;

public class UiLanguageServiceTests
{
    private readonly HostDbContext _db = new(new DbContextOptionsBuilder<HostDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly UiLanguageService _service;

    public UiLanguageServiceTests()
    {
        _service = new UiLanguageService(_db);
    }

    private static ClaimsPrincipal Member(Guid id) =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id.ToString())], "Bearer"));

    private static ClaimsPrincipal ImplicitAdmin() =>
        new(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, Guid.Empty.ToString())], AuthMiddleware.AuthDisabledType));

    private static readonly ClaimsPrincipal Anonymous = new(new ClaimsIdentity());

    private TeamMember AddMember(string? language)
    {
        var member = new TeamMember { Id = Guid.NewGuid(), DisplayName = "Eva", Email = $"{Guid.NewGuid()}@x.de", UiLanguage = language };
        _db.TeamMembers.Add(member);
        _db.SaveChanges();
        return member;
    }

    private void AddSettings(string language)
    {
        _db.WerkbankSettings.Add(new WerkbankSettings { Id = Guid.NewGuid(), UiLanguage = language });
        _db.SaveChanges();
    }

    [Fact]
    public async Task Resolve_PersoenlicheSpracheHatVorrang()
    {
        AddSettings("de-DE");
        var member = AddMember("en-DE");

        (await _service.ResolveAsync(Member(member.Id))).Should().Be(WerkbankCultures.English);
    }

    [Fact]
    public async Task Resolve_OhnePersoenlicheSprache_SpracheDerInstallation()
    {
        AddSettings("en-DE");
        var member = AddMember(null);

        (await _service.ResolveAsync(Member(member.Id))).Should().Be(WerkbankCultures.English);
        (await _service.ResolveAsync(Anonymous)).Should().Be(WerkbankCultures.English);
        (await _service.ResolveAsync(ImplicitAdmin())).Should().Be(WerkbankCultures.English);
    }

    [Fact]
    public async Task Resolve_VorDemSetup_KeineSprache()
    {
        (await _service.ResolveAsync(Anonymous)).Should().BeNull();
    }

    [Fact]
    public async Task Remember_AngemeldeterBenutzer_SpeichertAmBenutzer()
    {
        AddSettings("de-DE");
        var member = AddMember(null);

        await _service.RememberAsync(Member(member.Id), WerkbankCultures.English);

        member.UiLanguage.Should().Be("en-DE");
        (await _db.WerkbankSettings.SingleAsync()).UiLanguage.Should().Be("de-DE");
    }

    [Fact]
    public async Task Remember_OhneAnmeldung_SpeichertAlsSpracheDerInstallation()
    {
        AddSettings("de-DE");

        await _service.RememberAsync(ImplicitAdmin(), WerkbankCultures.English);

        (await _db.WerkbankSettings.SingleAsync()).UiLanguage.Should().Be("en-DE");
    }

    [Fact]
    public async Task Remember_Anonym_AendertNichts()
    {
        AddSettings("de-DE");

        await _service.RememberAsync(Anonymous, WerkbankCultures.English);

        (await _db.WerkbankSettings.SingleAsync()).UiLanguage.Should().Be("de-DE");
    }

    [Theory]
    [InlineData("en-DE", "de-DE", "en-DE")]
    [InlineData(null, "en-DE", "en-DE")]
    [InlineData("xx-XX", "de-DE", "de-DE")]
    public async Task ResolveFuerTeammitglied_PersoenlichSonstInstallation(string? personal, string installation, string expected)
    {
        AddSettings(installation);

        (await _service.ResolveAsync(new TeamMember { UiLanguage = personal }))!.Name.Should().Be(expected);
    }
}

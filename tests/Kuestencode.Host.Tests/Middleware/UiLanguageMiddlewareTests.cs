using System.Globalization;
using System.Net;
using System.Security.Claims;
using FluentAssertions;
using Kuestencode.Shared.UI.Extensions;
using Kuestencode.Shared.UI.Localization;
using Kuestencode.Werkbank.Host.Middleware;
using Kuestencode.Werkbank.Host.Services.Localization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace Kuestencode.Host.Tests.Middleware;

public class UiLanguageMiddlewareTests : IAsyncLifetime
{
    private readonly Mock<IUiLanguageService> _languages = new();
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddWerkbankLocalization();
        builder.Services.AddSingleton(_languages.Object);

        _app = builder.Build();
        _app.UseWerkbankLocalization();
        _app.UseUiLanguageRestore();
        _app.MapUiLanguageSwitch();
        _app.MapGet("/seite", (HttpContext c) => $"{CultureInfo.CurrentUICulture.Name}|{c.Request.Cookies[".AspNetCore.Culture"]}");
        _app.MapGet("/api/daten", () => CultureInfo.CurrentUICulture.Name);
        await _app.StartAsync();

        _client = _app.GetTestClient();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
    }

    [Fact]
    public async Task FehlendesCookie_WirdAusGespeicherterSpracheWiederhergestellt()
    {
        _languages.Setup(l => l.ResolveAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync(WerkbankCultures.English);

        var response = await _client.GetAsync("/seite");

        // Schon diese Seite und das weitergereichte Cookie (für Module) sind englisch
        (await response.Content.ReadAsStringAsync()).Should().Be("en-DE|c=en-DE|uic=en-DE");
        response.Headers.GetValues("Set-Cookie").Should().ContainSingle(c => c.StartsWith(".AspNetCore.Culture=c%3Den-DE%7Cuic%3Den-DE"));
    }

    [Fact]
    public async Task VorhandenesCookie_BleibtUnveraendert()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/seite");
        request.Headers.Add("Cookie", ".AspNetCore.Culture=c%3Dde-DE%7Cuic%3Dde-DE");

        var response = await _client.SendAsync(request);

        (await response.Content.ReadAsStringAsync()).Should().StartWith("de-DE|");
        response.Headers.Contains("Set-Cookie").Should().BeFalse();
        _languages.Verify(l => l.ResolveAsync(It.IsAny<ClaimsPrincipal>()), Times.Never);
    }

    [Theory]
    [InlineData("/api/daten")]
    [InlineData("/css/site.css")]
    public async Task ApiUndDateien_FragenKeineSpracheAb(string path)
    {
        await _client.GetAsync(path);

        _languages.Verify(l => l.ResolveAsync(It.IsAny<ClaimsPrincipal>()), Times.Never);
    }

    [Fact]
    public async Task VorDemSetup_OhneGespeicherteSprache_KeinCookie()
    {
        _languages.Setup(l => l.ResolveAsync(It.IsAny<ClaimsPrincipal>())).ReturnsAsync((CultureInfo?)null);

        var response = await _client.GetAsync("/seite");

        (await response.Content.ReadAsStringAsync()).Should().Be("de-DE|");
        response.Headers.Contains("Set-Cookie").Should().BeFalse();
    }

    [Fact]
    public async Task Umschalter_MerktSichDieWahlUndLeitetZurueck()
    {
        var response = await _client.GetAsync(CultureSwitch.BuildUrl("en-DE", "/faktura"));

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().Should().Be("/faktura");
        _languages.Verify(l => l.RememberAsync(It.IsAny<ClaimsPrincipal>(), WerkbankCultures.English), Times.Once);
    }

    [Fact]
    public async Task Umschalter_UnbekannteSprache_SpeichertNichts()
    {
        await _client.GetAsync(CultureSwitch.BuildUrl("fr-FR", "/"));

        _languages.Verify(l => l.RememberAsync(It.IsAny<ClaimsPrincipal>(), It.IsAny<CultureInfo>()), Times.Never);
    }
}

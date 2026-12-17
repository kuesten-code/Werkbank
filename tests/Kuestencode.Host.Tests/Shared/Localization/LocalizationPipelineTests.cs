using System.Globalization;
using System.Net;
using FluentAssertions;
using Kuestencode.Shared.UI.Extensions;
using Kuestencode.Shared.UI.Localization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace Kuestencode.Host.Tests.Shared.Localization;

public class LocalizationPipelineTests : IAsyncLifetime
{
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddWerkbankLocalization();

        _app = builder.Build();
        _app.UseWerkbankLocalization();
        _app.MapGet(CultureSwitch.Path, CultureSwitch.Set);
        _app.MapGet("/ui-culture", () => $"{CultureInfo.CurrentCulture.Name}|{CultureInfo.CurrentUICulture.Name}");
        await _app.StartAsync();

        _client = _app.GetTestClient();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
    }

    [Fact]
    public async Task OhneCookie_IstDieOberflaecheDeutsch()
    {
        (await _client.GetStringAsync("/ui-culture")).Should().Be("de-DE|de-DE");
    }

    [Fact]
    public async Task MitCultureCookie_IstDieOberflaecheEnglisch()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/ui-culture");
        request.Headers.Add("Cookie", $"{CookieRequestCultureProvider.DefaultCookieName}=c%3Den-DE%7Cuic%3Den-DE");

        var response = await _client.SendAsync(request);

        (await response.Content.ReadAsStringAsync()).Should().Be("en-DE|en-DE");
    }

    [Fact]
    public async Task Umschalter_SetztCookieUndLeitetZurueck()
    {
        var response = await _client.GetAsync("/culture/set?culture=en-DE&redirectUri=%2Fsaldo");

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.Should().Be("/saldo");
        response.Headers.GetValues("Set-Cookie").Should().ContainSingle()
            .Which.Should().StartWith($"{CookieRequestCultureProvider.DefaultCookieName}=c%3Den-DE%7Cuic%3Den-DE");
    }
}

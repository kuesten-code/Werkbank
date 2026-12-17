using FluentAssertions;
using Kuestencode.Shared.UI.Localization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Localization;
using Xunit;

namespace Kuestencode.Host.Tests.Shared.Localization;

public class CultureSwitchTests
{
    [Theory]
    [InlineData("/", true)]
    [InlineData("/faktura/invoices?tab=draft", true)]
    [InlineData("//evil.example", false)]
    [InlineData("/\\evil.example", false)]
    [InlineData("https://evil.example/", false)]
    [InlineData("faktura", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsLocalUrl_LaesstNurPfadeDieserAnwendungZu(string? url, bool erwartet)
    {
        CultureSwitch.IsLocalUrl(url).Should().Be(erwartet);
    }

    [Fact]
    public void Set_UnterstuetzteKultur_SetztCookieUndLeitetZurueck()
    {
        var context = new DefaultHttpContext();

        var result = CultureSwitch.Set(context, "en-DE", "/faktura/invoices");

        result.Should().BeOfType<RedirectHttpResult>().Which.Url.Should().Be("/faktura/invoices");
        var cookie = context.Response.Headers.SetCookie.ToString();
        cookie.Should().StartWith($"{CookieRequestCultureProvider.DefaultCookieName}=c%3Den-DE%7Cuic%3Den-DE");
        cookie.Should().Contain("path=/").And.Contain("httponly").And.Contain("samesite=lax");
    }

    [Fact]
    public void Set_UnbekannteKultur_SetztKeinCookie()
    {
        var context = new DefaultHttpContext();

        var result = CultureSwitch.Set(context, "fr-FR", "/rapport");

        result.Should().BeOfType<RedirectHttpResult>().Which.Url.Should().Be("/rapport");
        context.Response.Headers.SetCookie.Should().BeEmpty();
    }

    [Theory]
    [InlineData("https://evil.example/")]
    [InlineData("//evil.example")]
    [InlineData(null)]
    public void Set_FremdesWeiterleitungsziel_LeitetZurStartseite(string? redirectUri)
    {
        var result = CultureSwitch.Set(new DefaultHttpContext(), "de-DE", redirectUri);

        result.Should().BeOfType<RedirectHttpResult>().Which.Url.Should().Be("/");
    }

    [Fact]
    public void BuildUrl_KodiertParameter()
    {
        CultureSwitch.BuildUrl("en-DE", "/faktura/invoices?tab=draft&x=1")
            .Should().Be("/culture/set?culture=en-DE&redirectUri=%2Ffaktura%2Finvoices%3Ftab%3Ddraft%26x%3D1");
    }

    [Fact]
    public void Set_AusDemSetup_LeitetZumWillkommensschrittZurueck()
    {
        var url = CultureSwitch.BuildUrl("en-DE", Kuestencode.Werkbank.Host.Pages.Setup.Steps.LanguageSetup.ContinueUrl);
        var redirect = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(new Uri("http://x" + url).Query)["redirectUri"].ToString();

        var result = CultureSwitch.Set(new DefaultHttpContext(), "en-DE", redirect);

        result.Should().BeOfType<RedirectHttpResult>().Which.Url.Should().Be("/setup?languageChosen=true");
    }
}

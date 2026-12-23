using System.Text.Encodings.Web;
using FluentAssertions;
using Kuestencode.Shared.UI;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Kuestencode.Host.Tests.Shared;

public class DarkModeTests
{
    [Theory]
    [InlineData("darkMode=true", true)]
    [InlineData("darkMode=false", false)]
    [InlineData("darkMode=unsinn", false)]
    [InlineData("", false)]
    public void IsEnabled_LiestCookie(string cookieHeader, bool erwartet)
    {
        var context = new DefaultHttpContext();
        context.Request.Headers.Cookie = cookieHeader;

        DarkMode.IsEnabled(context.Request).Should().Be(erwartet);
    }

    [Fact]
    public void InitialStyle_Dunkel_SetztHintergrundDesDunklenThemes()
    {
        Render(isDarkMode: true).Should()
            .StartWith("<style>:root{")
            .And.Contain($"--mud-palette-background:{KuestenCodeTheme.Theme.PaletteDark.Background};");
    }

    [Fact]
    public void InitialStyle_Hell_IstLeer()
    {
        Render(isDarkMode: false).Should().BeEmpty();
    }

    private static string Render(bool isDarkMode)
    {
        using var writer = new StringWriter();
        DarkMode.InitialStyle(isDarkMode).WriteTo(writer, HtmlEncoder.Default);
        return writer.ToString();
    }
}

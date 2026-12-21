using FluentAssertions;
using Kuestencode.Shared.UI.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MudBlazor.Services;
using Xunit;

namespace Kuestencode.Host.Tests.Shared.Components;

public class PdfPreviewTests
{
    private static ServiceProvider CreateServices() => new ServiceCollection()
        .AddLogging()
        .AddLocalization()
        .AddMudServices()
        .BuildServiceProvider();

    private static async Task<HtmlRenderer> RenderAsync(IServiceProvider services, Func<byte[]?> generatePdf, int debounceMs)
    {
        var renderer = new HtmlRenderer(services, services.GetRequiredService<ILoggerFactory>());
        await renderer.Dispatcher.InvokeAsync(() => renderer.RenderComponentAsync<PdfPreview>(
            ParameterView.FromDictionary(new Dictionary<string, object?>
            {
                [nameof(PdfPreview.GeneratePdf)] = generatePdf,
                [nameof(PdfPreview.DebounceMs)] = debounceMs
            })));
        return renderer;
    }

    [Fact]
    public async Task Neuberechnung_NachWartezeit_ErzeugtVorschauErneut()
    {
        await using var services = CreateServices();
        var calls = 0;
        Func<byte[]?> generatePdf = () => { calls++; return [1]; };
        await using var renderer = await RenderAsync(services, generatePdf, debounceMs: 50);

        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (Volatile.Read(ref calls) < 2 && DateTime.UtcNow < deadline)
            await Task.Delay(20);

        calls.Should().Be(2);
    }

    [Fact]
    public async Task Dispose_VorAblaufDerWartezeit_ErzeugtKeineWeitereVorschau()
    {
        await using var services = CreateServices();
        var calls = 0;
        Func<byte[]?> generatePdf = () => { calls++; return [1]; };
        var renderer = await RenderAsync(services, generatePdf, debounceMs: 100);

        await renderer.DisposeAsync();
        await Task.Delay(300);

        calls.Should().Be(1);
    }

    [Fact]
    public async Task Neuberechnung_NachAbbauDerDienste_BeendetDenProzessNicht()
    {
        // Nachgestellt aus der CI: Die Test-Factory baut ihren ServiceProvider ab, während die vorgerenderte
        // PDF-Einstellungsseite noch eine Neuberechnung offen hat. Früher riss das den Testhost mit.
        var services = CreateServices();
        var calls = 0;
        Func<byte[]?> generatePdf = () => { calls++; return [1]; };
        await using var renderer = await RenderAsync(services, generatePdf, debounceMs: 50);

        await services.DisposeAsync();
        await Task.Delay(300);

        calls.Should().Be(1, "das Neurendern scheitert am abgebauten ServiceProvider, bevor neu generiert wird");
    }
}

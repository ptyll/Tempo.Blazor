using FluentAssertions;

namespace Tempo.Blazor.Tests.Layout;

/// <summary>
/// Phase 8: every demo host can put <c>dir=rtl</c> on <c>&lt;html&gt;</c> when the persisted culture
/// is right-to-left. WASM and InteractiveAuto cannot bind it from the renderer before first paint,
/// so they boot it from storage the same way they boot the indigo theme. Server can bind it from
/// <c>CurrentUICulture.TextInfo.IsRightToLeft</c>.
/// </summary>
public sealed class DemoHostsRtlDirTests
{
    public static TheoryData<string> HostFiles => new()
    {
        Path.Combine("src", "Tempo.Blazor.Demo", "wwwroot", "index.html"),
        Path.Combine("src", "Tempo.Blazor.Demo.Server", "Pages", "_Host.cshtml"),
        Path.Combine("src", "Tempo.Blazor.Demo.InteractiveAuto", "Tempo.Blazor.Demo.InteractiveAuto", "Components", "App.razor"),
    };

    [Theory]
    [MemberData(nameof(HostFiles))]
    public void DemoHosts_ApplyDocumentDirection_FromThePersistedCulture(string relativePath)
    {
        var html = File.ReadAllText(Path.Combine(FindRepoRoot(), relativePath));

        if (relativePath.EndsWith("_Host.cshtml", StringComparison.Ordinal))
        {
            html.Should().Contain("TextInfo.IsRightToLeft",
                "the Server host binds dir from the culture the cookie middleware already applied");
            html.Should().Contain("dir=",
                "a static lang without dir leaves every AI visualization in LTR");
            return;
        }

        html.Should().Contain("tm-demo-culture",
            $"{relativePath} must read the persisted culture before first paint so dir=rtl is not a flash");
        html.Should().Contain("setAttribute('dir'",
            $"{relativePath} must set html dir from storage, the same IIFE pattern as the indigo theme");
    }

    [Fact]
    public void DemoInterop_SetsDocumentDirection_WhenTheCultureCookieIsWritten()
    {
        var js = File.ReadAllText(Path.Combine(
            FindRepoRoot(), "src", "Tempo.Blazor.Demo.SharedUI", "wwwroot", "js", "demo-interop.js"));

        js.Should().Contain("setCultureCookie", "the helper the switcher already calls");
        js.Should().Contain("document.documentElement",
            "a Server round-trip is too late for the first paint; the click itself must flip dir");
        js.Should().Contain(".dir",
            "the document direction is html.dir, not a class on the switcher");
    }

    [Fact]
    public void ArXa_IsRightToLeft_OnThisRuntime()
    {
        var culture = System.Globalization.CultureInfo.GetCultureInfo("ar-XA");

        culture.TextInfo.IsRightToLeft.Should().BeTrue(
            "the fixture is ar-XA because qps-Ploc-RTL is not RTL in this runtime");
        culture.Name.Should().Be("ar-XA");
        culture.TwoLetterISOLanguageName.Should().Be("ar",
            "the switcher must compare Name: TwoLetterISOLanguageName would collapse ar-XA into ar");
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "TempoBlazor.slnx")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("repo root not found");
    }
}

using System.Text.RegularExpressions;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Tempo.Blazor.Components.Spreadsheet;
using Tempo.Blazor.Components.Spreadsheet.Models;
using Tempo.Blazor.Tests.Localization;
using Tempo.Blazor.Tests.Theme;

namespace Tempo.Blazor.Tests.Components.Spreadsheet;

/// <summary>
/// CSP guard (plan 146c7e1b, phase 46): the Spreadsheet package and the shared demo UI must never
/// reach JavaScript through <c>InvokeVoidAsync("eval", …)</c> / <c>InvokeAsync&lt;T&gt;("eval", …)</c>
/// and must not string-compile code in their shipped scripts. A host with a Content-Security-Policy
/// without <c>unsafe-eval</c> (the demo's <c>?csp=1</c> variant) would otherwise lose the XLSX Open /
/// Download actions, the culture cookie and the Notion E2E seed. Named ES-module exports replace them.
/// </summary>
public sealed class SpreadsheetNoEvalInteropTests : LocalizationTestBase
{
    private const string SpreadsheetModulePath = "./_content/Tempo.Blazor.Spreadsheet/js/spreadsheet-interop.js";
    private const string DemoModulePath = "./_content/Tempo.Blazor.Demo.SharedUI/js/demo-interop.js";

    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(5);

    private static readonly Regex Eval = new(
        "\"eval\"|\\beval\\s*\\(|new\\s+Function\\s*\\(|set(?:Timeout|Interval)\\s*\\(\\s*['\"`]",
        RegexOptions.Compiled,
        RegexTimeout);

    private static readonly Regex Comments = new(
        @"//[^\n]*|/\*.*?\*/",
        RegexOptions.Compiled | RegexOptions.Singleline,
        RegexTimeout);

    [Theory]
    [InlineData("Tempo.Blazor.Spreadsheet")]
    [InlineData("Tempo.Blazor.Demo.SharedUI")]
    public void Package_never_calls_eval_or_builds_a_function_from_a_string(string project)
    {
        var root = Path.Combine(ThemeCss.RepositoryRoot().FullName, "src", project);
        Directory.Exists(root).Should().BeTrue();

        var sep = Path.DirectorySeparatorChar;
        var scanned = Directory.EnumerateFiles(root, "*.*", SearchOption.AllDirectories)
            .Where(p => !p.Contains($"{sep}obj{sep}") && !p.Contains($"{sep}bin{sep}") && !p.Contains($"{sep}__tests__{sep}"))
            .Where(p => p.EndsWith(".razor") || p.EndsWith(".cs") || p.EndsWith(".js") || p.EndsWith(".mjs"))
            .ToList();
        scanned.Should().NotBeEmpty("the scan must really cover the project");

        var offenders = scanned
            .Where(p => Eval.IsMatch(Comments.Replace(File.ReadAllText(p), string.Empty)))
            .Select(p => Path.GetRelativePath(root, p))
            .ToList();

        offenders.Should().BeEmpty("a CSP without unsafe-eval must keep the XLSX Open / Download and the demo shell working");
    }

    [Fact]
    public void Open_clicks_the_file_input_through_the_package_module()
    {
        var module = JSInterop.SetupModule(SpreadsheetModulePath);
        module.Mode = JSRuntimeMode.Loose;
        var cut = Render<TmSpreadsheet>(p => p
            .Add(x => x.ShowHeader, true)
            .Add(x => x.OnOpen, EventCallback.Factory.Create<SpreadsheetOpenEventArgs>(this, _ => { })));

        cut.Find("[data-testid$='tm-spreadsheet-header-open']").Click();

        cut.WaitForAssertion(() =>
        {
            var call = module.Invocations.Single(i => i.Identifier == "clickElementById");
            ((string)call.Arguments[0]!).Should().StartWith("tm-spreadsheet-file-input-");
        });
        JSInterop.Invocations.Should().NotContain(i => i.Identifier == "eval");
    }

    [Fact]
    public void Download_hands_the_bytes_to_the_package_module_instead_of_an_eval_string()
    {
        var module = JSInterop.SetupModule(SpreadsheetModulePath);
        module.Mode = JSRuntimeMode.Loose;
        SpreadsheetDownloadEventArgs? received = null;
        var cut = Render<TmSpreadsheet>(p => p.Add(x => x.ShowHeader, true).Add(x => x.OnDownload,
            EventCallback.Factory.Create<SpreadsheetDownloadEventArgs>(this, e => received = e)));

        cut.Find("[data-testid$='tm-spreadsheet-header-download']").Click();

        cut.WaitForAssertion(() =>
        {
            var call = module.Invocations.Single(i => i.Identifier == "downloadBase64");
            ((string)call.Arguments[0]!).Should().EndWith(".xlsx");
            ((string)call.Arguments[1]!).Should().NotBeNullOrEmpty();
            received.Should().NotBeNull();
        });
        JSInterop.Invocations.Should().NotContain(i => i.Identifier == "eval");
    }

    [Fact]
    public void The_module_is_prefetched_after_the_first_render_so_a_click_needs_no_import()
    {
        JSInterop.SetupModule(SpreadsheetModulePath).Mode = JSRuntimeMode.Loose;

        Render<TmSpreadsheet>();

        // No click: the import is already asked for (the file chooser needs the user activation of the
        // click, which a slow first import would otherwise eat).
        JSInterop.Invocations.Count(i => i.Identifier == "import" && (string?)i.Arguments[0] == SpreadsheetModulePath)
            .Should().Be(1);
    }

    [Fact]
    public void A_failed_import_neither_throws_nor_is_cached_and_the_next_click_retries()
    {
        var failing = new FailingImportRuntime();
        Services.AddSingleton<IJSRuntime>(failing);
        var downloaded = false;
        var cut = Render<TmSpreadsheet>(p => p
            .Add(x => x.ShowHeader, true)
            .Add(x => x.OnOpen, EventCallback.Factory.Create<SpreadsheetOpenEventArgs>(this, _ => { }))
            .Add(x => x.OnDownload, EventCallback.Factory.Create<SpreadsheetDownloadEventArgs>(this, _ => downloaded = true)));
        var imports = () => failing.Imports;
        var afterRender = imports();

        cut.Find("[data-testid$='tm-spreadsheet-header-open']").Click();
        cut.WaitForAssertion(() => imports().Should().Be(afterRender + 1));
        cut.Find("[data-testid$='tm-spreadsheet-header-download']").Click();
        cut.WaitForAssertion(() => imports().Should().Be(afterRender + 2));

        downloaded.Should().BeFalse("a download that never reached the browser is not reported as downloaded");
        cut.Find("[data-testid$='tm-spreadsheet-header-open']").Click();
        cut.WaitForAssertion(() => imports().Should().Be(afterRender + 3));
    }

    [Fact]
    public async Task After_DisposeAsync_a_click_imports_nothing()
    {
        var module = JSInterop.SetupModule(SpreadsheetModulePath);
        module.Mode = JSRuntimeMode.Loose;
        var cut = Render<TmSpreadsheet>(p => p
            .Add(x => x.ShowHeader, true)
            .Add(x => x.OnOpen, EventCallback.Factory.Create<SpreadsheetOpenEventArgs>(this, _ => { })));
        var imports = () => JSInterop.Invocations.Count(i => i.Identifier == "import" && (string?)i.Arguments[0] == SpreadsheetModulePath);
        var before = imports();

        await cut.Instance.DisposeAsync();
        cut.Find("[data-testid$='tm-spreadsheet-header-open']").Click();

        await Task.Delay(50);
        imports().Should().Be(before);
        module.Invocations.Should().NotContain(i => i.Identifier == "clickElementById");
    }

    [Fact]
    public void DisposeAsync_is_public_and_virtual_so_a_subclass_can_extend_it()
    {
        var method = typeof(TmSpreadsheet).GetMethod(nameof(IAsyncDisposable.DisposeAsync));
        method.Should().NotBeNull();
        method!.IsPublic.Should().BeTrue();
        method.IsVirtual.Should().BeTrue();
        typeof(TmSpreadsheet).Should().BeAssignableTo<IAsyncDisposable>();
    }

    [Fact]
    public void Demo_module_path_constant_matches_the_shipped_file()
    {
        // The demo helpers (language cookie, focus, Notion seed, XLSX download) live in ONE module.
        var file = Path.Combine(ThemeCss.RepositoryRoot().FullName, "src", "Tempo.Blazor.Demo.SharedUI", "wwwroot", "js", "demo-interop.js");
        File.Exists(file).Should().BeTrue();
        var text = File.ReadAllText(file);
        foreach (var export in new[] { "setCultureCookie", "focusById", "readFocusedSelection", "installNotionSeedMethods", "downloadBase64" })
        {
            text.Should().Contain($"export function {export}");
        }
        DemoModulePath.Should().EndWith("demo-interop.js");
    }

    /// <summary>An IJSRuntime whose module import always fails (the module is blocked or missing).</summary>
    private sealed class FailingImportRuntime : IJSRuntime
    {
        private int _imports;

        public int Imports => Volatile.Read(ref _imports);

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            if (identifier == "import")
            {
                Interlocked.Increment(ref _imports);
                throw new JSException("the module could not be loaded");
            }

            return default;
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
            => InvokeAsync<TValue>(identifier, args);
    }
}

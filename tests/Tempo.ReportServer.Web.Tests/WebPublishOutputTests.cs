using System.Diagnostics;
using System.Text;
using System.Xml.Linq;

namespace Tempo.ReportServer.Web.Tests;

/// <summary>Runs the publish guard alone: it reads and writes the same bin/obj folders the rest of the run uses.</summary>
[CollectionDefinition(WebPublishOutputTests.NonParallelCollection, DisableParallelization = true)]
public sealed class WebPublishOutputCollection;

/// <summary>
/// Guards decision <c>REPORTSERVER-WEB-NO-API-CONTENT</c>: <c>Tempo.ReportServer.Web</c> references the
/// <c>Tempo.ReportServer.Api</c> web exe for its code only, so none of the Api's Content/None items
/// (<c>appsettings.json</c>, <c>appsettings.Development.json</c>) may reach Web's build or publish output.
/// Before the fix <c>dotnet publish</c> failed with NETSDK1152 (two <c>appsettings.json</c> with the same
/// relative path) and the container smoke workflow could not build its image.
/// </summary>
[Collection(NonParallelCollection)]
public sealed class WebPublishOutputTests
{
    // The publish test shares src/*/obj and bin with the rest of the run: keep it off the parallel pool.
    internal const string NonParallelCollection = "WebPublishOutput";

    private const string WebProjectRelativePath = "src/Tempo.ReportServer.Web/Tempo.ReportServer.Web.csproj";

    [Fact]
    public void WebProject_DeclaresTheTargetsThatDropApiContent_AndDoesNotSilenceDuplicates()
    {
        var csproj = File.ReadAllText(Path.Combine(FindRepositoryRoot(), WebProjectRelativePath));
        var document = XDocument.Parse(csproj);

        var targets = document.Descendants("Target")
            .ToDictionary(t => (string)t.Attribute("Name")!, t => (string?)t.Attribute("AfterTargets") ?? "");

        targets.Should().ContainKey("ExcludeReportServerApiContent");
        targets["ExcludeReportServerApiContent"].Should().Contain("GetCopyToOutputDirectoryItems");
        targets.Should().ContainKey("ExcludeReportServerApiPublishContent");
        targets["ExcludeReportServerApiPublishContent"].Should().Contain("GetCopyToPublishDirectoryItems");

        // Silencing the duplicate check would let a random appsettings.json win instead of failing loudly.
        document.Descendants("ErrorOnDuplicatePublishOutputFiles").Should().BeEmpty();
    }

    [Fact]
    // Category label only: no CI lane or the release-gate filter selects on it (ReleaseGateFilterTests pins that filter).
    [Trait("Category", "Publish")]
    public async Task Publish_Succeeds_AndCarriesOnlyTheWebAppsettings()
    {
        var root = FindRepositoryRoot();
        var webProject = Path.Combine(root, WebProjectRelativePath);
        var webDir = Path.GetDirectoryName(webProject)!;
        var configuration = CurrentBuildConfiguration();
        var output = Path.Combine(Path.GetTempPath(), "tempo-web-publish-" + Guid.NewGuid().ToString("N"));

        try
        {
            var (exitCode, log) = await RunDotnetAsync(
                root,
                "publish", webProject, "--no-build", "--no-restore", "-c", configuration, "-o", output,
                "-p:UseAppHost=false", "-nodeReuse:false", "-v:minimal", "-nologo");

            exitCode.Should().Be(0, "the Web publish must not collide with the Api content:\n" + log);
            log.Should().NotContain("NETSDK1152");

            File.Exists(Path.Combine(output, "appsettings.json")).Should().BeTrue();
            File.ReadAllBytes(Path.Combine(output, "appsettings.json"))
                .Should().Equal(File.ReadAllBytes(Path.Combine(webDir, "appsettings.json")),
                    "the published appsettings.json must be the Web host's own, not the Api's");
            File.Exists(Path.Combine(output, "appsettings.Development.json")).Should().BeFalse(
                "the Api's Development settings must not leak into the Web publish output");

            // The build output of Web is fed by the same reference protocol.
            var buildOutput = Path.Combine(webDir, "bin", configuration, "net10.0");
            File.ReadAllBytes(Path.Combine(buildOutput, "appsettings.json"))
                .Should().Equal(File.ReadAllBytes(Path.Combine(webDir, "appsettings.json")),
                    "the Web build output carries the Web host's own appsettings.json");
            foreach (var leaked in new[] { "appsettings.Development.json", "Tempo.ReportServer.Api.runtimeconfig.json", "Tempo.ReportServer.Api.deps.json" })
            {
                File.Exists(Path.Combine(buildOutput, leaked)).Should().BeFalse(
                    leaked + " of the Api exe must not leak into the Web build output");
            }
        }
        finally
        {
            if (Directory.Exists(output))
            {
                Directory.Delete(output, recursive: true);
            }
        }
    }

    private static string CurrentBuildConfiguration()
    {
        // .../tests/Tempo.ReportServer.Web.Tests/bin/<Configuration>/<tfm>/
        var tfmDir = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        return tfmDir.Parent?.Name is { Length: > 0 } name && (name == "Debug" || name == "Release") ? name : "Release";
    }

    private static string FindRepositoryRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "TempoBlazor.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("TempoBlazor.slnx was not found above " + AppContext.BaseDirectory);
    }

    private static async Task<(int ExitCode, string Log)> RunDotnetAsync(string workingDirectory, params string[] arguments)
    {
        var startInfo = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        var log = new StringBuilder();
        using var process = new Process { StartInfo = startInfo };
        process.OutputDataReceived += (_, e) => { if (e.Data is not null) { lock (log) { log.AppendLine(e.Data); } } };
        process.ErrorDataReceived += (_, e) => { if (e.Data is not null) { lock (log) { log.AppendLine(e.Data); } } };
        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(10));
        try
        {
            await process.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
            lock (log)
            {
                throw new TimeoutException("dotnet publish exceeded 10 minutes:\n" + log);
            }
        }

        // Flush the async output readers.
        process.WaitForExit();
        lock (log) { return (process.ExitCode, log.ToString()); }
    }
}

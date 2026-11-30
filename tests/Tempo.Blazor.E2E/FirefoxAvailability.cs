using Microsoft.Playwright;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Tempo.Blazor.E2E;

/// <summary>
/// The Firefox legs of the E2E suite own a dedicated Playwright + Firefox pair (<c>PlaywrightTestBase</c> runs Chromium only). Playwright's
/// Firefox is an optional download (<c>playwright install firefox</c>): on a machine without it the launch used to throw and the leg FAILED
/// the run for an environment reason (redesign plan 146c7e1b, phase 32). A missing browser is a SKIP with its reason; a browser that is there but
/// fails to start is still a failure.
/// </summary>
internal static class FirefoxAvailability
{
    /// <summary>Whether Playwright's own Firefox build is installed for this driver (the executable Playwright would launch exists).</summary>
    public static bool IsInstalled(IPlaywright playwright)
    {
        var executable = playwright.Firefox.ExecutablePath;
        return !string.IsNullOrEmpty(executable) && File.Exists(executable);
    }

    /// <summary>Set to <c>true</c>/<c>1</c>/<c>yes</c> (the full lane does) to make a missing Firefox FAIL the leg instead of skipping it.</summary>
    public const string RequireEnvironmentVariable = "TM_E2E_REQUIRE_FIREFOX";

    private static bool Required
        => Environment.GetEnvironmentVariable(RequireEnvironmentVariable)?.Trim().ToLowerInvariant() is "1" or "true" or "yes";

    /// <summary>
    /// Launches Firefox. When it is not installed the leg is marked inconclusive (skipped) with the install command - or, under
    /// <see cref="RequireEnvironmentVariable"/>, FAILS with the same hint, so a full lane cannot go green with the Firefox legs silently skipped.
    /// </summary>
    public static async Task<IBrowser> LaunchOrSkipAsync(IPlaywright playwright, BrowserTypeLaunchOptions options)
    {
        if (!IsInstalled(playwright))
        {
            // The installer script sits next to the test assembly (the Playwright build target copies it to the output folder).
            var script = Path.Combine(AppContext.BaseDirectory, "playwright.ps1");
            var message = $"Playwright Firefox is not installed on this machine (run `pwsh {script} install firefox`).";
            if (Required)
            {
                Assert.Fail($"{message} {RequireEnvironmentVariable} is set, so the Firefox leg fails instead of being skipped.");
            }

            Assert.Inconclusive($"{message} The Firefox leg is skipped, not failed (set {RequireEnvironmentVariable}=true to fail it).");
        }

        return await playwright.Firefox.LaunchAsync(options);
    }
}

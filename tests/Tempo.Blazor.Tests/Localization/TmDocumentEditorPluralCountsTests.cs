using System.Text.Json;
using System.Text.RegularExpressions;
using Bunit;
using FluentAssertions;
using Tempo.Blazor.Components.DocumentEditor;
using Tempo.Blazor.Components.DocumentEditor.Clipboard;
using Tempo.Blazor.Tests.Localization;
using Xunit;

namespace Tempo.Blazor.Tests.Localization;

/// <summary>
/// Redesign 146c7e1b, phase 20 (G11): no count of the document editor is printed without its plural family - "1 revisions accepted",
/// "1 operations pending" and "item(s)" are gone, in every shipped language.
/// </summary>
public sealed class TmDocumentEditorPluralCountsTests : LocalizationTestBase
{
    private static readonly string[] CountKeys =
    [
        "TmDocumentEditor_AllRevisionsAccepted",
        "TmDocumentEditor_AllRevisionsRejected",
        "TmDocumentEditor_PendingActions",
        "TmDocumentEditor_PasteReportSummary",
        "TmDocumentComments_MentionCount",
        // the families that already existed - kept in the guard so they cannot regress to a neutral key
        "TmDocumentEditor_WordCount",
        "TmDocumentEditor_PageCount",
        "TmDocumentEditor_CommentCount",
        "TmDocumentEditor_CommentCountVisible",
        "TmDocumentEditor_ReviewBadge",
        "TmDocumentEditor_ReviewSummaryRevisions",
        "TmDocumentEditor_ReviewSummaryComments",
        "TmDocumentEditor_ReviewSummaryOpenComments",
        "TmDocumentEditor_DiffFoundChanges",
    ];

    [Theory]
    [InlineData("TmResources.json", new[] { "One", "Other" })]
    [InlineData("TmResources.cs.json", new[] { "One", "Few", "Many", "Other" })]
    [InlineData("TmResources.sk.json", new[] { "One", "Few", "Many", "Other" })]
    [InlineData("TmResources.fr.json", new[] { "One", "Many", "Other" })]
    public void EveryCount_HasTheFormsOfItsLanguage_AndNoPlainKey(string file, string[] forms)
    {
        var table = Load(file);

        foreach (var key in CountKeys)
        {
            table.Should().NotContainKey(key, "a plain key next to the family would be the form that prints \"1 items\"");
            foreach (var form in forms)
            {
                table.Should().ContainKey($"{key}_{form}");
                table[$"{key}_{form}"].Should().Contain("{0", "every form of a family shows the count");
            }
        }
    }

    [Fact]
    public void English_HasNoCountNounFixedToThePlural_InAPlainKey()
    {
        var table = Load("TmResources.json");
        var fixedPlural = new Regex(@"\{0\}\s+(?:[A-Za-z-]+\s+)?(items|revisions|operations|mentions|comments|pages|words|results|matches|changes|blocks|replies)\b|\(s\)", RegexOptions.IgnoreCase);

        var offenders = table
            .Where(pair => pair.Key.StartsWith("TmDocumentEditor_", StringComparison.Ordinal) || pair.Key.StartsWith("TmDocumentComments_", StringComparison.Ordinal))
            .Where(pair => !Regex.IsMatch(pair.Key, "_(One|Few|Many|Other)$"))
            .Where(pair => fixedPlural.IsMatch(pair.Value))
            .Select(pair => $"{pair.Key} = {pair.Value}")
            .ToList();

        offenders.Should().BeEmpty("a count next to a plural noun needs a _One / _Other family (Loc.Plural)");
    }

    [Fact]
    public void BlockPreview_HadNoCallSite_SoItsFamilyIsGone()
    {
        foreach (var file in new[] { "TmResources.json", "TmResources.cs.json", "TmResources.sk.json", "TmResources.fr.json" })
        {
            Load(file).Keys.Should().NotContain(key => key.StartsWith("TmDocumentEditor_BlockPreview_") || key == "TmDocumentEditor_BlockPreview", file);
        }
    }

    // The Slovak past participle agrees with the count: "{0} revízia bola prijatá" / "{0} revízie boli prijaté" / "{0} revízií bolo prijatých".
    [Theory]
    [InlineData("TmDocumentEditor_AllRevisionsAccepted_One", "{0} revízia bola prijatá")]
    [InlineData("TmDocumentEditor_AllRevisionsAccepted_Few", "{0} revízie boli prijaté")]
    [InlineData("TmDocumentEditor_AllRevisionsAccepted_Many", "{0} revízie boli prijaté")]
    [InlineData("TmDocumentEditor_AllRevisionsAccepted_Other", "{0} revízií bolo prijatých")]
    [InlineData("TmDocumentEditor_AllRevisionsRejected_One", "{0} revízia bola odmietnutá")]
    [InlineData("TmDocumentEditor_AllRevisionsRejected_Few", "{0} revízie boli odmietnuté")]
    [InlineData("TmDocumentEditor_AllRevisionsRejected_Many", "{0} revízie boli odmietnuté")]
    [InlineData("TmDocumentEditor_AllRevisionsRejected_Other", "{0} revízií bolo odmietnutých")]
    public void Slovak_ReviewResultStrings_AgreeWithTheCount(string key, string expected)
    {
        Load("TmResources.sk.json")[key].Should().Be(expected);
    }

    [Theory]
    [InlineData(1, "1 operation pending")]
    [InlineData(2, "2 operations pending")]
    public void StatusBar_PendingCount_UsesTheEnglishPlural(int count, string expected)
    {
        var cut = Render<TmDocumentEditorStatusBar>(p => p.Add(x => x.PendingCount, count));

        cut.Find("[data-testid='document-pending-status']").TextContent.Trim().Should().Be(expected);
    }

    [Theory]
    [InlineData(1, "1 operace probíhá")]
    [InlineData(3, "3 operace probíhají")]
    [InlineData(5, "5 operací probíhá")]
    public void StatusBar_PendingCount_UsesTheCzechPlural(int count, string expected)
    {
        UseCzechLocalization();

        var cut = Render<TmDocumentEditorStatusBar>(p => p.Add(x => x.PendingCount, count));

        cut.Find("[data-testid='document-pending-status']").TextContent.Trim().Should().Be(expected);
    }

    [Theory]
    [InlineData(1, "Paste adjusted 1 item.")]
    [InlineData(3, "Paste adjusted 3 items.")]
    public void PasteReport_Summary_UsesTheEnglishPlural(int count, string expected)
    {
        var warnings = Enumerable.Range(0, count)
            .Select(i => new DocumentClipboardWarning { Code = $"w{i}", Message = "m" })
            .ToList();

        var cut = Render<TmDocumentPasteReport>(p => p.Add(x => x.Warnings, warnings));

        cut.Find(".tm-document-paste-report__summary span").TextContent.Should().Be(expected);
    }

    [Theory]
    [InlineData(1, "Při vložení byla upravena 1 položka.")]
    [InlineData(2, "Při vložení byly upraveny 2 položky.")]
    [InlineData(5, "Při vložení bylo upraveno 5 položek.")]
    public void PasteReport_Summary_UsesTheCzechPlural(int count, string expected)
    {
        UseCzechLocalization();
        var warnings = Enumerable.Range(0, count)
            .Select(i => new DocumentClipboardWarning { Code = $"w{i}", Message = "m" })
            .ToList();

        var cut = Render<TmDocumentPasteReport>(p => p.Add(x => x.Warnings, warnings));

        cut.Find(".tm-document-paste-report__summary span").TextContent.Should().Be(expected);
    }

    private static Dictionary<string, string> Load(string file)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "TempoBlazor.slnx")))
        {
            dir = dir.Parent;
        }

        var path = Path.Combine(dir!.FullName, "src", "Tempo.Blazor", "Resources", file);
        using var document = JsonDocument.Parse(File.ReadAllText(path));
        return document.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString() ?? string.Empty, StringComparer.Ordinal);
    }
}

using FluentAssertions;
using Tempo.Blazor.Demo.Api.Data;
using Tempo.Blazor.NotionEditor.Enums;
using Tempo.Blazor.NotionEditor.Models;

namespace Tempo.Blazor.Demo.Api.Tests;

/// <summary>
/// Plan 146c7e1b phase 37 — the seeded demo database names its Select / MultiSelect / Status
/// colours with the palette the field editor offers (<c>gray</c>, <c>red</c>, …), never a hex: a
/// hex matched no colour dot (no checked radio on the first open) and no
/// <c>--tm-notion-option-*</c> token (every chip fell back to the theme primary).
/// </summary>
public sealed class NotionDatabaseSeedPaletteTests
{
    private static readonly string[] Palette =
        ["gray", "red", "orange", "yellow", "green", "blue", "purple", "pink", "brown"];

    [Theory]
    [InlineData("default")]
    [InlineData("one")]
    [InlineData("empty")]
    public async Task SeededOptionColours_AreAllPaletteNames(string seed)
    {
        var store = new MockNotionDatabaseStore();
        store.SeedE2E(seed);

        var fields = (await store.GetFieldsAsync(MockNotionDatabaseStore.DbId.ToString())).ToList();
        var colours = new List<string>();
        foreach (var field in fields)
        {
            switch (field.Config)
            {
                case SelectFieldConfig select:
                    colours.AddRange(select.Options.Select(option => option.Color));
                    break;
                case StatusFieldConfig status:
                    colours.AddRange(status.Groups.Select(group => group.Color));
                    colours.AddRange(status.Groups.SelectMany(group => group.Options).Select(option => option.Color));
                    break;
            }
        }

        colours.Should().NotBeEmpty("the seeded database has Select, MultiSelect and Status options");
        colours.Should().OnlyContain(colour => Palette.Contains(colour),
            "a seeded colour is a palette name — a hex shows no checked dot in the field editor");
        fields.Count(field => field.Type is DatabaseFieldType.Select or DatabaseFieldType.MultiSelect
            or DatabaseFieldType.Status).Should().BeGreaterThanOrEqualTo(3);
    }
}

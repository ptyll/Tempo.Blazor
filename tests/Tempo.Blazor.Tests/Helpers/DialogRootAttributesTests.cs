using FluentAssertions;
using Tempo.Blazor.Helpers;

namespace Tempo.Blazor.Tests.Helpers;

/// <summary>
/// Pins the <c>DialogAttributes</c> filter (plan bcf58df8 Fáze 2, decision
/// <c>BF-2.17-UPSTREAM-API</c>): reserved keys drop case-insensitively, <c>class</c> is
/// peeled for append, <c>id</c>/<c>data-testid</c> pass through.
/// </summary>
public class DialogRootAttributesTests
{
    [Fact]
    public void NullSource_YieldsNullAndNoClass()
    {
        var filtered = DialogRootAttributes.Filter(null, out var extraClass, out var dropped);

        filtered.Should().BeNull();
        extraClass.Should().BeNull();
        dropped.Should().BeNull();
    }

    [Fact]
    public void ReservedKeys_AreDropped_CaseInsensitively()
    {
        var source = new Dictionary<string, object>
        {
            ["ROLE"] = "alertdialog",
            ["aria-modal"] = "false",
            ["TabIndex"] = "0",
            ["ARIA-LABELLEDBY"] = "host-title",
            ["aria-describedby"] = "lead",
            ["aria-busy"] = "true",
            ["data-restore-target"] = "opener",
            ["data-restore-focus"] = "false",
            ["data-initial-focus"] = "ok",
            ["data-initial-focus-selector"] = "[data-ok]",
            ["data-tm-focus-trap-active"] = "true",
            ["data-x"] = "scope-hook",
        };

        var filtered = DialogRootAttributes.Filter(source, out var extraClass, out var dropped);

        extraClass.Should().BeNull();
        filtered.Should().ContainSingle()
            .Which.Should().Be(new KeyValuePair<string, object>("data-x", "scope-hook"));
        dropped.Should().Equal(
            "ROLE",
            "aria-modal",
            "TabIndex",
            "ARIA-LABELLEDBY",
            "aria-describedby",
            "aria-busy",
            "data-restore-target",
            "data-restore-focus",
            "data-initial-focus",
            "data-initial-focus-selector",
            "data-tm-focus-trap-active");
    }

    [Fact]
    public void Class_IsPeeled_IdAndDataTestIdPassThrough()
    {
        var source = new Dictionary<string, object>
        {
            ["class"] = "host-extra",
            ["id"] = "host-dialog",
            ["data-testid"] = "host-root",
        };

        var filtered = DialogRootAttributes.Filter(source, out var extraClass, out var dropped);

        extraClass.Should().Be("host-extra");
        dropped.Should().BeNull();
        filtered.Should().ContainKeys("id", "data-testid");
        filtered!["id"].Should().Be("host-dialog");
        filtered["data-testid"].Should().Be("host-root");
        filtered.Should().NotContainKey("class");
    }

    [Fact]
    public void OnlyReserved_YieldsNull()
    {
        var source = new Dictionary<string, object> { ["role"] = "dialog" };

        DialogRootAttributes.Filter(source, out var extraClass, out var dropped).Should().BeNull();
        extraClass.Should().BeNull();
        dropped.Should().Equal("role");
    }

    [Fact]
    public void AppendClass_JoinsWhenHostClassIsPresent()
    {
        DialogRootAttributes.AppendClass("tm-dialog", "host-extra").Should().Be("tm-dialog host-extra");
        DialogRootAttributes.AppendClass("tm-dialog", null).Should().Be("tm-dialog");
        DialogRootAttributes.AppendClass("tm-dialog", "  ").Should().Be("tm-dialog");
    }
}

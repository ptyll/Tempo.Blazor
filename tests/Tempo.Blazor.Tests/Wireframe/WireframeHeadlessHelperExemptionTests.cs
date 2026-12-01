using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Tempo.Blazor.Components.Toolbar;
using Tempo.Blazor.Components.Wireframe;
using Xunit;

namespace Tempo.Blazor.Tests.Wireframe;

/// <summary>
/// Decision WIREFRAME-HEADLESS-HELPERS-EXEMPT (plan 146c7e1b, phase 47): the wireframe vocabulary (built-in schemas, UI roles, the tempo
/// stencil pack) catalogues what a designer PLACES on a sketch. A headless helper - a component with no appearance and no role of its own, only
/// accessibility plumbing a host's own control delegates to - is deliberately NOT in it. The exemption is this explicit list, each entry with
/// its reason, so a new public toolbar component cannot silently fall out of the vocabulary: it either gets a schema (and a stencil) or joins
/// this list on purpose.
/// </summary>
public sealed class WireframeHeadlessHelperExemptionTests
{
    /// <summary>Public components that are intentionally absent from the wireframe vocabulary, with the reason.</summary>
    private static readonly IReadOnlyDictionary<Type, string> HeadlessHelpers = new Dictionary<Type, string>
    {
        [typeof(TmToolbarReasonProxy)] =
            "Renders nothing while its control is enabled and, while disabled, one focusable stop that mirrors the role of a control the host already owns "
            + "(a select, a picker): it has no appearance of its own and no meaning on a sketch.",
    };

    private static readonly string[] ToolbarNamespaces = ["Tempo.Blazor.Components.Toolbar"];

    [Fact]
    public void EveryExemptHelper_IsAPublicTmComponent_WithAReason()
    {
        foreach (var (type, reason) in HeadlessHelpers)
        {
            type.IsPublic.Should().BeTrue(type.Name);
            type.Name.Should().StartWith("Tm");
            typeof(IComponent).IsAssignableFrom(type).Should().BeTrue(type.Name);
            reason.Should().NotBeNullOrWhiteSpace(type.Name);
        }
    }

    [Fact]
    public void TheExemptHelpers_AreNotInTheSchemas_TheRoleVocabularyOrTheStencilPack()
    {
        var schemas = new BuiltInComponentSchemas().GetSchemas().Select(s => s.Type).ToHashSet(StringComparer.Ordinal);
        var stencils = new BuiltInStencilPackProvider().GetDefinitions().Select(d => d.Type).ToHashSet(StringComparer.Ordinal);
        var vocabulary = new UiRoleVocabulary([new BuiltInUiRoleVocabularySource()]);

        foreach (var name in HeadlessHelpers.Keys.Select(t => t.Name))
        {
            schemas.Should().NotContain(name, "an exempt helper must not be half-catalogued");
            stencils.Should().NotContain(name);
            // A component type name resolves through a role's synonyms, never through its own slug: probe the name, its kebab slug and the usual spellings,
            // and scan every role so a half-added role or synonym is caught whatever it is spelled.
            var kebab = System.Text.RegularExpressions.Regex.Replace(name["Tm".Length..], "(?<!^)([A-Z])", "-$1").ToLowerInvariant();
            foreach (var probe in new[] { name, kebab, kebab.Replace("-", " "), kebab.Replace("-", string.Empty), name.ToLowerInvariant() })
            {
                vocabulary.Find(probe).Should().BeNull($"{name} has no role of its own (probe '{probe}')");
            }

            vocabulary.GetAll()
                .Where(role => string.Equals(role.Slug, kebab, StringComparison.OrdinalIgnoreCase)
                               || role.Synonyms.Any(synonym => string.Equals(synonym, name, StringComparison.OrdinalIgnoreCase)
                                                               || string.Equals(synonym, kebab, StringComparison.OrdinalIgnoreCase)))
                .Should().BeEmpty($"no role may name {name}");
        }
    }

    [Fact]
    public void EveryPublicToolbarComponent_HasASchemaAndAStencil_OrIsAnExplicitlyExemptHelper()
    {
        var schemas = new BuiltInComponentSchemas().GetSchemas().Select(s => s.Type).ToHashSet(StringComparer.Ordinal);
        var stencils = new BuiltInStencilPackProvider().GetDefinitions().Select(d => d.Type).ToHashSet(StringComparer.Ordinal);

        var components = typeof(TmToolbar).Assembly.GetTypes()
            .Where(t => t.IsPublic && !t.IsAbstract && t.Name.StartsWith("Tm", StringComparison.Ordinal)
                        && typeof(IComponent).IsAssignableFrom(t)
                        && ToolbarNamespaces.Contains(t.Namespace))
            .ToList();

        components.Should().NotBeEmpty();
        foreach (var type in components.Where(t => !HeadlessHelpers.ContainsKey(t)))
        {
            schemas.Should().Contain(type.Name, $"{type.Name} is a placeable toolbar component: add a schema, or list it as a headless helper with a reason");
            stencils.Should().Contain(type.Name, $"{type.Name} needs a stencil next to its schema");
        }
    }
}

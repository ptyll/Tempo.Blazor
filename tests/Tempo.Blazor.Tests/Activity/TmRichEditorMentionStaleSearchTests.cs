using Bunit;
using FluentAssertions;
using Tempo.Blazor.Abstractions.Shared;
using Tempo.Blazor.Components.Activity;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Activity;

/// <summary>
/// A mention search that finishes after a newer one must not overwrite the newer list, and the superseded
/// request is cancelled through the token handed to the people provider.
/// </summary>
public class TmRichEditorMentionStaleSearchTests : LocalizationTestBase
{
    private sealed class GatedPeopleProvider : ITmPeopleProvider
    {
        public Dictionary<string, TaskCompletionSource<IReadOnlyList<TmUser>>> Gates { get; } = [];
        public Dictionary<string, CancellationToken> Tokens { get; } = [];

        TmPeopleProviderCapabilities ITmPeopleProvider.Capabilities => TmPeopleProviderCapabilities.Search;
        TmPeopleProviderCapabilities ITmCapabilityProvider<TmPeopleProviderCapabilities>.Capabilities => TmPeopleProviderCapabilities.Search;

        public Task<IReadOnlyList<TmUser>> SearchAsync(TmPeopleQuery query, CancellationToken cancellationToken = default)
        {
            var key = query.SearchText ?? "";
            var tcs = new TaskCompletionSource<IReadOnlyList<TmUser>>(TaskCreationOptions.RunContinuationsAsynchronously);
            Gates[key] = tcs;
            Tokens[key] = cancellationToken;
            return tcs.Task;
        }

        public Task<TmUser?> GetByIdAsync(string id, CancellationToken cancellationToken = default) => Task.FromResult<TmUser?>(null);

        public Task<IReadOnlyList<TmUser>> GetByIdsAsync(IReadOnlyList<string> ids, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<TmUser>>([]);
    }

    private static IReadOnlyList<TmUser> Users(params string[] names)
        => names.Select(n => new TmUser { Id = n, UserName = n, DisplayName = n }).ToList();

    [Fact]
    public async Task Full_LateAnswerOfAnOlderQuery_DoesNotOverwriteTheNewerList()
    {
        var provider = new GatedPeopleProvider();
        var cut = Render<TmRichEditorFull>(p => p.Add(c => c.SupportsMentions, true).Add(c => c.MentionProvider, provider));

        var older = cut.InvokeAsync(() => cut.Instance.TriggerMentionSearchForTest("al"));
        var newer = cut.InvokeAsync(() => cut.Instance.TriggerMentionSearchForTest("alice"));

        provider.Tokens["al"].IsCancellationRequested.Should().BeTrue("the newer query supersedes the older request");
        provider.Gates["alice"].SetResult(Users("alice"));
        await newer;
        provider.Gates["al"].SetResult(Users("albert", "alan"));
        await older;

        cut.FindAll(".tm-rte-mention-dropdown [role='option']").Should().ContainSingle()
            .Which.TextContent.Should().Contain("alice");
    }

    [Fact]
    public async Task Simple_LateAnswerOfAnOlderQuery_DoesNotOverwriteTheNewerList()
    {
        var provider = new GatedPeopleProvider();
        var cut = Render<TmRichEditorSimple>(p => p.Add(c => c.SupportsMentions, true).Add(c => c.MentionProvider, provider));

        var older = cut.InvokeAsync(() => cut.Instance.TriggerMentionSearchForTest("al"));
        var newer = cut.InvokeAsync(() => cut.Instance.TriggerMentionSearchForTest("alice"));

        provider.Tokens["al"].IsCancellationRequested.Should().BeTrue();
        provider.Gates["alice"].SetResult(Users("alice"));
        await newer;
        provider.Gates["al"].SetResult(Users("albert", "alan"));
        await older;

        cut.FindAll("[role='option']").Should().ContainSingle()
            .Which.TextContent.Should().Contain("alice");
    }
}

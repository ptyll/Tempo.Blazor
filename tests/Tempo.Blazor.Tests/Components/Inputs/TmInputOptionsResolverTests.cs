using FluentAssertions;
using Tempo.Blazor.Components.Inputs;

namespace Tempo.Blazor.Tests.Components.Inputs;

/// <summary>
/// Resolve order for ImmediateByDefault: explicit → cascade → DI → fallback.
/// </summary>
public sealed class TmInputOptionsResolverTests
{
    [Theory]
    [InlineData(true, false, false, false, true)]
    [InlineData(false, true, true, true, false)]
    [InlineData(null, true, false, false, true)]
    [InlineData(null, false, true, true, false)]
    [InlineData(null, null, true, false, true)]
    [InlineData(null, null, false, true, false)]
    [InlineData(null, null, null, true, true)]
    [InlineData(null, null, null, false, false)]
    public void IsImmediate_FollowsExplicitThenCascadeThenDiThenFallback(
        bool? explicitValue, bool? cascaded, bool? di, bool fallback, bool expected)
    {
        TmInputOptionsResolver.IsImmediate(explicitValue, cascaded, di, fallback)
            .Should().Be(expected);
    }
}

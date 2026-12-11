namespace Tempo.Blazor.Services;

/// <summary>
/// Host-wide defaults for text inputs. Additive; <see langword="null"/> means "not set".
/// Configure through <c>services.Configure&lt;TmInputOptions&gt;</c> or wrap a tree in
/// <see cref="Components.Inputs.TmInputOptionsProvider"/>.
/// </summary>
public sealed class TmInputOptions
{
    /// <summary>
    /// When <see langword="true"/>, text inputs commit on every <c>input</c> event. When
    /// <see langword="false"/>, they commit on <c>change</c>/<c>blur</c>. <see langword="null"/>
    /// (the default) leaves each component's own fallback.
    /// </summary>
    public bool? ImmediateByDefault { get; set; }
}

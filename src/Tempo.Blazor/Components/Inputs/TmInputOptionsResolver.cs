namespace Tempo.Blazor.Components.Inputs;

/// <summary>
/// Single copy of the ImmediateByDefault resolve order: explicit parameter → cascade → DI →
/// component fallback. Internal; hosts never call this.
/// </summary>
internal static class TmInputOptionsResolver
{
    /// <summary>
    /// Resolves whether a text input commits on every <c>input</c> event.
    /// </summary>
    /// <param name="explicitValue">Component parameter when the host set it; otherwise null.</param>
    /// <param name="cascaded">Value from the nearest <see cref="TmInputOptionsProvider"/>.</param>
    /// <param name="di">Value from <c>IOptions&lt;TmInputOptions&gt;</c>, if registered.</param>
    /// <param name="fallback">Component default when nothing else is set (TextArea false, TextInput true).</param>
    internal static bool IsImmediate(bool? explicitValue, bool? cascaded, bool? di, bool fallback)
    {
        if (explicitValue.HasValue) return explicitValue.Value;
        if (cascaded.HasValue) return cascaded.Value;
        if (di.HasValue) return di.Value;
        return fallback;
    }
}

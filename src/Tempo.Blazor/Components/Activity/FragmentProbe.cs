using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.RenderTree;

namespace Tempo.Blazor.Components.Activity;

/// <summary>
/// Answers "does this host fragment render anything for this item?" by running it once into a scratch
/// <see cref="RenderTreeBuilder"/>. Used so an optional host slot that emits nothing (or only whitespace) does
/// not leave an empty, spaced container behind.
/// </summary>
#pragma warning disable BL0006 // RenderTree frames are inspected on purpose: this is a read-only probe
internal static class FragmentProbe
{
    public static bool RendersAnything<T>(RenderFragment<T>? fragment, T item)
    {
        if (fragment is null) return false;

        var scratch = new RenderTreeBuilder();
        fragment(item)(scratch);
        var frames = scratch.GetFrames();
        for (var i = 0; i < frames.Count; i++)
        {
            ref readonly var frame = ref frames.Array[i];
            switch (frame.FrameType)
            {
                case RenderTreeFrameType.Element:
                case RenderTreeFrameType.Component:
                case RenderTreeFrameType.Markup:
                    return true;
                case RenderTreeFrameType.Text when !string.IsNullOrWhiteSpace(frame.TextContent):
                    return true;
            }
        }
        return false;
    }
}
#pragma warning restore BL0006

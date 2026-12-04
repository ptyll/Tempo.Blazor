using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tempo.Blazor.DocumentEditor.Services;

namespace Tempo.Blazor.Configuration;

/// <summary>
/// Extension methods for registering Tempo.Blazor document editor services.
/// </summary>
public static class DocumentEditorServiceCollectionExtensions
{
    /// <summary>
    /// Registers services required by the document editor component group.
    /// </summary>
    public static IServiceCollection AddTempoBlazorDocumentEditor(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddTempoBlazor();
        // The editor, the diff viewer and the compare dialog resolve it from here; a host's earlier registration wins, and a host without any
        // registration (bUnit, a hand-built provider) still works because the components fall back to their own instance.
        services.TryAddSingleton<DocumentComparisonService>();
        return services;
    }
}

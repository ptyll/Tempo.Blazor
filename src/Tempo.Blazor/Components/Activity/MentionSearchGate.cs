using Tempo.Blazor.Abstractions.Shared;

namespace Tempo.Blazor.Components.Activity;

/// <summary>
/// Cancel-and-replace gate for the mention autocomplete's people search: every call supersedes the previous
/// one (its token is cancelled) and only the newest call's answer is ever returned — a slower, older answer
/// resolves to null so the caller leaves the newer list alone.
/// </summary>
internal sealed class MentionSearchGate : IDisposable
{
    private CancellationTokenSource? _cts;
    private int _generation;

    /// <summary>Searches <paramref name="provider"/>; null when a newer search superseded this one (or it was cancelled).</summary>
    public async Task<IReadOnlyList<TmUser>?> SearchAsync(ITmPeopleProvider provider, string? searchText, int take)
    {
        var cts = new CancellationTokenSource();
        var generation = Interlocked.Increment(ref _generation);
        var previous = Interlocked.Exchange(ref _cts, cts);
        previous?.Cancel(); // not disposed here: its request may still be reading the token

        try
        {
            var users = await provider.SearchAsync(new TmPeopleQuery { SearchText = searchText, Take = take }, cts.Token);
            return generation == Volatile.Read(ref _generation) ? users : null;
        }
        catch (OperationCanceledException) when (generation != Volatile.Read(ref _generation) || cts.IsCancellationRequested)
        {
            return null;
        }
    }

    public void Dispose()
    {
        Interlocked.Increment(ref _generation);
        var current = Interlocked.Exchange(ref _cts, null);
        try { current?.Cancel(); } catch (ObjectDisposedException) { }
        current?.Dispose();
    }
}

using System.Text.RegularExpressions;
using FluentAssertions;
using Tempo.Blazor.Tests.Theme;

namespace Tempo.Blazor.Tests.Navigation;

/// <summary>
/// Census of the JS-interop teardown paths (decision <c>DISPOSE-JS-CANCELLATION</c>). Closing a Blazor
/// Server circuit cancels the JS interop calls that are still in flight with a
/// <see cref="TaskCanceledException"/> — not with a <c>JSDisconnectedException</c> — and an uncaught one in
/// a <c>DisposeAsync</c> is logged on every closed circuit as "Unhandled exception in circuit"
/// (<c>CircuitHost[111]</c>). So a teardown method (<c>Dispose*</c>, <c>Detach*</c>, <c>Release*</c>,
/// <c>Teardown*</c>, <c>Unregister*</c>, <c>Cleanup*</c>, ...) of the library that swallows a
/// <c>JSDisconnectedException</c> must, in the same <c>try</c>, also swallow
/// <see cref="OperationCanceledException"/> (the base of <see cref="TaskCanceledException"/>). Three shapes are
/// checked: a <c>catch (JSDisconnectedException)</c>, a filter that names it (<c>when (e is JSDisconnectedException or ...)</c>,
/// the catch header may span lines) and a filter that calls a file-local <c>bool</c> predicate which names it
/// (<c>when (IsInteropFailure(e))</c>) — a predicate that lists <c>JSDisconnectedException</c> must list a cancellation type too.
/// </summary>
public sealed class DisposeCancellationCensusTests
{
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(5);

    // Zero or more modifiers, at least one type token, an optional explicit-interface qualifier ("IAsyncDisposable.")
    // and the method name. A '=' before the '(' (a declaration with an initializer) never matches.
    private static readonly Regex MethodSignature = new(
        @"^\s*(?:(?:public|private|protected|internal|static|async|override|virtual|sealed|new|unsafe|partial)\s+)*(?:[\w<>\[\],\.\?]+\s+)+(?:\w+\.)*(\w+)\s*(?:<[^>]*>)?\s*\(",
        RegexOptions.Compiled, RegexTimeout);

    private static readonly Regex NotASignature = new(
        @"^\s*(?:catch|if|else|while|foreach|for|using|lock|switch|return|await|throw|new|var|yield|try|finally|when|case)\b",
        RegexOptions.Compiled, RegexTimeout);

    private static readonly Regex TeardownName = new(
        "Dispose|Detach|Release|Teardown|Unregister|Cleanup|Destroy|Unbind|Untrack|Unsubscribe",
        RegexOptions.Compiled, RegexTimeout);

    private static readonly Regex Cancellation = new(
        @"TaskCanceledException|OperationCanceledException", RegexOptions.Compiled, RegexTimeout);

    // An unfiltered catch-all (a header that is "catch (Exception e)" without a when clause, or a bare catch).
    private static readonly Regex CatchAll = new(
        @"^\s*catch\s*(?:\(\s*Exception(?:\s+\w+)?\s*\)(?!\s*when)|\{|$)", RegexOptions.Compiled, RegexTimeout);

    // A file-local predicate "bool Name(Exception e) => ...;" or "bool Name(Exception e) { return ...; }" - group 1 is the
    // name, group 2 (expression body) or group 3 (block body) the expression.
    private static readonly Regex Predicate = new(
        @"bool\s+(\w+)\s*\(\s*Exception\s+\w+\s*\)\s*(?:=>\s*([^;]*);|\{\s*return\s+([^;]*);\s*\})",
        RegexOptions.Compiled | RegexOptions.Singleline, RegexTimeout);

    // The names of the predicates that exist to answer "is this a closing-circuit failure": each must list BOTH kinds.
    private static readonly Regex TeardownPredicateName = new(
        "Teardown|Benign|Gone|InteropFailure", RegexOptions.Compiled, RegexTimeout);

    // A catch that starts a line or follows a "}" / ";" on the same line (the one-line "try { ... } catch (...) { }").
    private static readonly Regex CatchStart = new(
        @"(?:^|[};])\s*(catch\b.*)$", RegexOptions.Compiled, RegexTimeout);

    [Fact]
    public void Every_teardown_swallow_of_JSDisconnectedException_also_swallows_a_cancelled_call()
    {
        var src = Path.Combine(ThemeCss.RepositoryRoot().FullName, "src");
        var offenders = new List<string>();

        var files = Directory.EnumerateFiles(src, "*", SearchOption.AllDirectories)
            .Where(p => p.EndsWith(".cs", StringComparison.Ordinal) || p.EndsWith(".razor", StringComparison.Ordinal))
            .Where(p => !IsBuildOutput(p))
            .Select(p => (Path: p, Lines: File.ReadAllLines(p)))
            .ToList();

        // A partial class spreads over several files of one directory, so the predicates are collected per directory.
        foreach (var directory in files.GroupBy(f => Path.GetDirectoryName(f.Path)))
        {
            var weak = WeakPredicates(directory.Select(f => f.Lines));
            foreach (var (path, lines) in directory)
            {
                foreach (var line in Scan(lines, weak).Concat(IncompletePredicates(lines)))
                {
                    offenders.Add($"{Path.GetRelativePath(src, path)}:{line}");
                }
            }
        }

        offenders.Should().BeEmpty(
            "a circuit that closes cancels the in-flight JS calls with a TaskCanceledException, so every teardown "
            + "that swallows JSDisconnectedException must also swallow OperationCanceledException "
            + "(catch (Exception e) when (e is JSDisconnectedException or OperationCanceledException)); a helper "
            + "predicate used in a teardown filter must list both. Offenders: "
            + string.Join(", ", offenders));
    }

    [Fact]
    public void The_scanner_flags_a_teardown_catch_without_the_cancellation_and_accepts_the_covered_forms()
    {
        // Positive controls: without them a scanner that matches nothing would keep the census green forever.
        Scan(Lines("""
            public async ValueTask DisposeAsync()
            {
                try { await _module.DisposeAsync(); }
                catch (JSDisconnectedException) { }
            }
            """)).Should().ContainSingle();

        Scan(Lines("""
            public async ValueTask DisposeAsync()
            {
                try { await _module.DisposeAsync(); }
                catch (Exception e) when (e is JSDisconnectedException or JSException)
                {
                }
            }
            """)).Should().ContainSingle("a filter without the cancellation is no cover");

        Scan(Lines("""
            private async Task DetachAsync()
            {
                try { await _module.InvokeVoidAsync("detach"); }
                catch (JSDisconnectedException) { }
                catch (JSException) { }
            }
            """)).Should().ContainSingle("a sibling catch of another type is no cover");

        Scan(Lines("""
            public async ValueTask DisposeAsync()
            {
                try { await _module.DisposeAsync(); }
                catch (Exception e) when (e is JSDisconnectedException or OperationCanceledException) { }
            }
            """)).Should().BeEmpty();

        Scan(Lines("""
            public async ValueTask DisposeAsync()
            {
                try { await _module.DisposeAsync(); }
                catch (JSDisconnectedException) { }
                catch (TaskCanceledException) { }
            }
            """)).Should().BeEmpty();

        // Not a teardown method: out of this census's scope.
        Scan(Lines("""
            protected override async Task OnAfterRenderAsync(bool firstRender)
            {
                try { await _module.InvokeVoidAsync("attach"); }
                catch (JSDisconnectedException) { }
            }
            """)).Should().BeEmpty();
    }

    [Fact]
    public void The_scanner_flags_a_teardown_filter_that_calls_a_predicate_without_the_cancellation()
    {
        // (a) the "IsInteropFailure" shape of the AI package.
        Scan(Lines("""
            public async ValueTask DisposeAsync()
            {
                try { await _module.DisposeAsync(); }
                catch (Exception exception) when (IsInteropFailure(exception))
                {
                }
            }

            private static bool IsInteropFailure(Exception exception)
                => exception is JSException or JSDisconnectedException or InvalidOperationException
                    or NotSupportedException;
            """)).Should().ContainSingle("the predicate names JSDisconnectedException but no cancellation type");

        // The same predicate with the cancellation is fine; so is a predicate used outside a teardown.
        Scan(Lines("""
            public async ValueTask DisposeAsync()
            {
                try { await _module.DisposeAsync(); }
                catch (Exception exception) when (IsInteropFailure(exception))
                {
                }
            }

            private static bool IsInteropFailure(Exception exception)
                => exception is JSException or JSDisconnectedException or OperationCanceledException;
            """)).Should().BeEmpty();

        Scan(Lines("""
            private async Task FocusAsync()
            {
                try { await _module.InvokeVoidAsync("focus"); }
                catch (Exception exception) when (IsInteropFailure(exception)) { }
            }

            private static bool IsInteropFailure(Exception exception)
                => exception is JSException or JSDisconnectedException;
            """)).Should().BeEmpty();
    }

    [Fact]
    public void The_scanner_reads_a_catch_header_that_spans_lines_and_an_explicit_interface_signature()
    {
        // (b) the filter starts on the line after "catch (...)", for the catch itself ...
        Scan(Lines("""
            public async ValueTask DisposeAsync()
            {
                try { await _module.DisposeAsync(); }
                catch (Exception exception)
                    when (exception is JSException or JSDisconnectedException)
                {
                }
            }
            """)).Should().ContainSingle();

        // ... and for the sibling cover check: a sibling whose filter (on the next line) names the cancellation covers it.
        Scan(Lines("""
            public async ValueTask DisposeAsync()
            {
                try { await _module.DisposeAsync(); }
                catch (JSDisconnectedException) { }
                catch (Exception exception)
                    when (exception is OperationCanceledException)
                {
                }
            }
            """)).Should().BeEmpty();

        // (c) an explicit interface implementation and a method without a modifier are teardown methods too.
        Scan(Lines("""
            async ValueTask IAsyncDisposable.DisposeAsync()
            {
                try { await _module.DisposeAsync(); }
                catch (JSDisconnectedException) { }
            }
            """)).Should().ContainSingle();

        Scan(Lines("""
            ValueTask DetachAsync()
            {
                try { await _module.DisposeAsync(); }
                catch (JSDisconnectedException) { }
            }
            """)).Should().ContainSingle();
    }

    [Fact]
    public void The_scanner_reads_the_one_line_try_catch_and_the_block_bodied_predicate()
    {
        // A one-line "try { ... } catch (...) { }" is a catch header too.
        Scan(Lines("""
            public async ValueTask DisposeAsync()
            {
                try { await _module.DisposeAsync(); } catch (JSDisconnectedException) { }
            }
            """)).Should().ContainSingle();

        Scan(Lines("""
            public async ValueTask DisposeAsync()
            {
                try { await _module.DisposeAsync(); } catch (Exception e) when (e is JSDisconnectedException or OperationCanceledException) { }
            }
            """)).Should().BeEmpty();

        // A one-line try whose sibling catch is on the next lines.
        Scan(Lines("""
            public async ValueTask DisposeAsync()
            {
                try { await _module.DisposeAsync(); } catch (JSDisconnectedException) { }
                catch (TaskCanceledException) { }
            }
            """)).Should().BeEmpty();

        // A block-bodied predicate is read like an expression-bodied one.
        Scan(Lines("""
            public async ValueTask DisposeAsync()
            {
                try { await _module.DisposeAsync(); }
                catch (Exception exception) when (IsInteropFailure(exception)) { }
            }

            private static bool IsInteropFailure(Exception exception)
            {
                return exception is JSException or JSDisconnectedException;
            }
            """)).Should().ContainSingle();
    }

    [Fact]
    public void The_scanner_flags_a_closing_circuit_predicate_that_lacks_either_kind_of_failure()
    {
        IncompletePredicates(Lines("""
            private static bool IsInteropTeardown(Exception ex)
                => ex is JSException or InvalidOperationException or TaskCanceledException;
            """)).Should().ContainSingle("it has a cancellation type but no JSDisconnectedException");

        IncompletePredicates(Lines("""
            private static bool IsBenign(Exception ex) => ex is JSException or JSDisconnectedException;
            """)).Should().ContainSingle("it has JSDisconnectedException but no cancellation type");

        IncompletePredicates(Lines("""
            private static bool IsInteropTeardown(Exception ex)
                => ex is JSException or JSDisconnectedException or OperationCanceledException;
            """)).Should().BeEmpty();

        // Another name is out of scope.
        IncompletePredicates(Lines("""
            private static bool IsRecoverable(Exception ex) => ex is JSException;
            """)).Should().BeEmpty();
    }

    private static string[] Lines(string text) => text.ReplaceLineEndings("\n").Split('\n');

    /// <summary>The names of the predicates (of these files) that name JSDisconnectedException but no cancellation type.</summary>
    private static HashSet<string> WeakPredicates(IEnumerable<string[]> files)
        => files.SelectMany(lines => Predicate.Matches(string.Join('\n', lines)).Select(m => (Name: m.Groups[1].Value, Body: Body(m))))
            .Where(p => p.Body.Contains("JSDisconnectedException", StringComparison.Ordinal) && !Cancellation.IsMatch(p.Body))
            .Select(p => p.Name)
            .ToHashSet(StringComparer.Ordinal);

    private static string Body(Match m) => m.Groups[2].Success ? m.Groups[2].Value : m.Groups[3].Value;

    /// <summary>The 1-based lines of the closing-circuit predicates (by name) that lack JSDisconnectedException or a cancellation type.</summary>
    private static IEnumerable<string> IncompletePredicates(string[] lines)
    {
        var text = string.Join('\n', lines);
        foreach (Match m in Predicate.Matches(text))
        {
            var name = m.Groups[1].Value;
            var body = Body(m);
            if (TeardownPredicateName.IsMatch(name)
                && (!body.Contains("JSDisconnectedException", StringComparison.Ordinal) || !Cancellation.IsMatch(body)))
            {
                yield return $"{text[..m.Index].Count(c => c == '\n') + 1} (predicate {name} lists JSDisconnectedException and a cancellation type)";
            }
        }
    }

    /// <summary>
    /// The 1-based lines of the swallows of <c>JSDisconnectedException</c> (directly or through a file-local predicate)
    /// inside teardown methods that do not also cover a cancelled call.
    /// </summary>
    private static IEnumerable<string> Scan(string[] lines) => Scan(lines, WeakPredicates([lines]));

    private static IEnumerable<string> Scan(string[] lines, HashSet<string> predicates)
    {
        // The full header of every catch: the line plus the lines that continue it (an open paren or a "when" on the next line).
        var headers = new Dictionary<int, string>();
        for (var i = 0; i < lines.Length; i++)
        {
            var start = CatchStart.Match(lines[i].TrimStart());
            if (!start.Success)
            {
                continue;
            }

            var header = start.Groups[1].Value;
            var k = i;
            while (k + 1 < lines.Length
                   && (header.Count(c => c == '(') > header.Count(c => c == ')')
                       || lines[k + 1].TrimStart().StartsWith("when", StringComparison.Ordinal)))
            {
                k++;
                header += " " + lines[k].Trim();
            }

            headers[i] = header;
        }

        foreach (var (i, header) in headers)
        {
            var namesDisconnected = header.Contains("JSDisconnectedException", StringComparison.Ordinal);
            var usesWeakPredicate = predicates.Any(p => Regex.IsMatch(header, @"\bwhen\s*\(\s*" + Regex.Escape(p) + @"\s*\(", RegexOptions.None, RegexTimeout));
            if ((!namesDisconnected && !usesWeakPredicate) || Cancellation.IsMatch(header) && !usesWeakPredicate)
            {
                continue;
            }

            if (Cancellation.IsMatch(header) && namesDisconnected)
            {
                continue;
            }

            var indent = lines[i].Length - lines[i].TrimStart().Length;
            var covered = false;
            foreach (var (j, other) in headers)
            {
                if (j == i || !SameTry(lines, headers, i, j, indent))
                {
                    continue;
                }

                if (Cancellation.IsMatch(other) || CatchAll.IsMatch(other))
                {
                    covered = true;
                    break;
                }
            }

            if (covered)
            {
                continue;
            }

            var name = EnclosingMethod(lines, i, indent);
            if (TeardownName.IsMatch(name))
            {
                yield return $"{i + 1} ({name})";
            }
        }
    }

    /// <summary>Whether the catch at <paramref name="j"/> belongs to the same try as the catch at <paramref name="i"/>.</summary>
    private static bool SameTry(string[] lines, Dictionary<int, string> headers, int i, int j, int indent)
    {
        if (lines[j].Length - lines[j].TrimStart().Length != indent)
        {
            return false;
        }

        var from = Math.Min(i, j);
        var to = Math.Max(i, j);

        // A later one-line "try { ... } catch" opens its own chain: it is nobody's continuation.
        if (lines[to].TrimStart().StartsWith("try", StringComparison.Ordinal))
        {
            return false;
        }

        for (var k = from + 1; k < to; k++)
        {
            if (string.IsNullOrWhiteSpace(lines[k]))
            {
                continue;
            }

            var ti = lines[k].Length - lines[k].TrimStart().Length;
            var ts = lines[k].TrimStart();
            if (ti < indent)
            {
                return false;
            }

            // A "try" / "finally" at the catches' own indent starts or ends the chain.
            if (ti == indent && (ts.StartsWith("try", StringComparison.Ordinal) || ts.StartsWith("finally", StringComparison.Ordinal)))
            {
                return false;
            }
        }

        return true;
    }

    private static string EnclosingMethod(string[] lines, int from, int indent)
    {
        for (var k = from; k >= 0; k--)
        {
            var ti = lines[k].Length - lines[k].TrimStart().Length;
            if (string.IsNullOrWhiteSpace(lines[k]) || ti >= indent || NotASignature.IsMatch(lines[k]))
            {
                continue;
            }

            var m = MethodSignature.Match(lines[k]);
            if (m.Success)
            {
                return m.Groups[1].Value;
            }
        }

        return "?";
    }

    private static bool IsBuildOutput(string path)
        => path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
           || path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
           || path.Contains($"{Path.DirectorySeparatorChar}node_modules{Path.DirectorySeparatorChar}", StringComparison.Ordinal);
}

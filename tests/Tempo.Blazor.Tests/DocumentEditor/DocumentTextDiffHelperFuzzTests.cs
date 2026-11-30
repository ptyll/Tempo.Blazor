using System.Text.RegularExpressions;
using FluentAssertions;
using Tempo.Blazor.DocumentEditor.Models;
using Tempo.Blazor.DocumentEditor.Services;
using Xunit.Abstractions;

namespace Tempo.Blazor.Tests.DocumentEditor;

/// <summary>
/// Phase 33 (decision <c>DE-DIFF-GAP-FOLLOWS-NEW-READING</c>): a seeded fuzz over random sentences with punctuation, looking for a REAL input on which the diff lays a side out with a
/// missing or a surplus space. The rule itself (one shared unchanged segment carries one gap flag, and that flag follows the NEW reading) is pinned by
/// <c>Diff_AfterADeletion_KeepsTheGapOfTheNewReading</c>; this sweep checks that no sentence of ordinary prose breaks the two readings it promises.
/// </summary>
public sealed class DocumentTextDiffHelperFuzzTests(ITestOutputHelper output)
{
    private static readonly string[] Words =
    [
        "Hello", "world", "there", "contract", "is", "valid", "ne", "Příliš", "žluťoučký", "kůň", "úpěl", "5", "1000", "Kč", "days", "ago", "the", "a", "I", "x", "Smlouva", "dnes",
    ];

    private static readonly string[] Trailing = ["", "", "", "", ".", ",", ";", ":", "!", "?", "...", "."];

    private static string Sentence(Random random)
    {
        var count = random.Next(1, 9);
        var parts = new List<string>(count);
        for (var i = 0; i < count; i++)
        {
            var word = Words[random.Next(Words.Length)];
            var piece = word + Trailing[random.Next(Trailing.Length)];
            if (random.Next(8) == 0)
            {
                piece = "(" + piece + ")";
            }
            else if (random.Next(10) == 0)
            {
                piece = "\"" + piece + "\"";
            }

            parts.Add(piece);
        }

        return string.Join(' ', parts);
    }

    private static string Mutate(string text, Random random)
    {
        var words = text.Split(' ').ToList();
        for (var edits = random.Next(1, 4); edits > 0; edits--)
        {
            var at = words.Count == 0 ? 0 : random.Next(words.Count);
            switch (random.Next(3))
            {
                case 0 when words.Count > 1:
                    words.RemoveAt(at);
                    break;
                case 1:
                    words.Insert(at, Words[random.Next(Words.Length)] + Trailing[random.Next(Trailing.Length)]);
                    break;
                default:
                    if (words.Count > 0)
                    {
                        words[at] = Words[random.Next(Words.Length)] + Trailing[random.Next(Trailing.Length)];
                    }

                    break;
            }
        }

        return string.Join(' ', words);
    }

    // The tokens of the engine (DiffAlgorithm.TokenizeWords): a letter word, a number, or one non-space character.
    private static readonly Regex TokenRegex = new(@"\p{L}[\p{L}\p{M}\p{N}]*|\p{N}+|[^\s]", RegexOptions.CultureInvariant);

    [Fact]
    public void TheTokenPattern_IsTheEnginesOwn()
    {
        // The engine's tokenizer is internal; its pattern is read by reflection so the oracle below can never drift from the tokens the hunks were computed on.
        var field = typeof(Tempo.Blazor.Diff.TextDiff).Assembly.GetType("Tempo.Blazor.Diff.DiffAlgorithm")!
            .GetField("WordTokenRegex", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        field.Should().NotBeNull();
        ((Regex)field!.GetValue(null)!).ToString().Should().Be(TokenRegex.ToString());
    }

    private static string Layout(DocumentTextDiffResult diff, DocumentTextDiffSegmentKind side)
    {
        var builder = new System.Text.StringBuilder();
        var first = true;
        foreach (var segment in diff.Segments.Where(segment => segment.Kind is DocumentTextDiffSegmentKind.Unchanged || segment.Kind == side))
        {
            if (!first && !segment.AttachedToPrevious)
            {
                builder.Append(' ');
            }

            first = false;
            builder.Append(segment.Text);
        }

        return builder.ToString();
    }

    [Fact]
    public void RandomProse_InsideASegment_TheTextKeepsTheSourceWhitespace()
    {
        // Phase 33 (DE-DIFF-JOIN-FOLLOWS-SOURCE-WHITESPACE): laying one side out gives that side's own text back - no fused "kůň!contract" inside a segment, no guessed space.
        // The NEW reading is exact. The OLD reading may carry ONE documented surplus: the shared unchanged run reads as the new text and keeps a gap either side had, so an
        // old opening bracket / quote can come out as "( x" - it is never fused (never a space FEWER), never another difference.
        var random = new Random(33_2027);
        var failures = new List<string>();
        var shared = 0;
        for (var i = 0; i < 20_000; i++)
        {
            var oldText = Sentence(random);
            var newText = Mutate(oldText, random);
            var diff = DocumentTextDiffHelper.Diff(oldText, newText);
            foreach (var (original, side, name) in new[] { (newText, DocumentTextDiffSegmentKind.Added, "NEW"), (oldText, DocumentTextDiffSegmentKind.Removed, "OLD") })
            {
                var laid = Layout(diff, side);
                if (laid == original)
                {
                    continue;
                }

                if (side == DocumentTextDiffSegmentKind.Removed && laid.Replace(" ", string.Empty) == original.Replace(" ", string.Empty) && laid.Count(c => c == ' ') > original.Count(c => c == ' '))
                {
                    shared++;
                    continue;
                }

                failures.Add($"{name} [{oldText}] -> [{newText}] laid out as [{laid}]");
            }
        }

        foreach (var failure in failures.Take(15))
        {
            output.WriteLine(failure);
        }

        output.WriteLine($"{failures.Count} readings differ from their source, {shared} carry only the documented surplus gap (same characters, one space more, never fewer), out of 40000");
        failures.Should().BeEmpty();
        shared.Should().BeLessThan(1_000, "the documented trade-off stays rare");
    }

    /// <summary>
    /// The gap rule BETWEEN segments, measured against the text itself: walking one side's visible segments, the first token of every segment after the first one had
    /// whitespace before it in the original or it did not, and <c>AttachedToPrevious</c> must say the same. Returns the boundaries laid out WITHOUT the gap the text had
    /// (fused) and WITH a gap the text did not have (surplus), so the two defects are told apart.
    /// </summary>
    private static (List<string> Fused, List<string> Surplus) Boundaries(string original, DocumentTextDiffResult diff, DocumentTextDiffSegmentKind side)
    {
        var tokens = TokenRegex.Matches(original);
        var fused = new List<string>();
        var surplus = new List<string>();
        var tokenIndex = 0;
        var first = true;
        foreach (var segment in diff.Segments.Where(segment => segment.Kind is DocumentTextDiffSegmentKind.Unchanged || segment.Kind == side))
        {
            if (!first && tokenIndex < tokens.Count)
            {
                var token = tokens[tokenIndex];
                var hadGap = token.Index > 0 && char.IsWhiteSpace(original[token.Index - 1]);
                var gap = !segment.AttachedToPrevious;
                if (hadGap && !gap)
                {
                    fused.Add($"{segment.Kind} \"{segment.Text}\" fused to the text before it");
                }
                else if (!hadGap && gap)
                {
                    surplus.Add($"{segment.Kind} \"{segment.Text}\" detached from the text before it");
                }
            }

            first = false;
            tokenIndex += TokenRegex.Matches(segment.Text).Count;
        }

        return (fused, surplus);
    }

    [Fact]
    public void RandomProse_TheGapBetweenSegments_NeverFusesAWord_OnEitherReading()
    {
        var random = new Random(33_2026);
        var failures = new List<string>();
        var surplusOnShared = 0;
        var surplusOnOwnSide = new List<string>();
        const int Iterations = 20_000;

        for (var i = 0; i < Iterations; i++)
        {
            var oldText = Sentence(random);
            var newText = Mutate(oldText, random);
            var diff = DocumentTextDiffHelper.Diff(oldText, newText);

            foreach (var (original, side, name) in new[] { (newText, DocumentTextDiffSegmentKind.Added, "NEW"), (oldText, DocumentTextDiffSegmentKind.Removed, "OLD") })
            {
                var (fused, surplus) = Boundaries(original, diff, side);
                failures.AddRange(fused.Select(f => $"{name} [{oldText}] -> [{newText}]: {f}"));
                foreach (var item in surplus)
                {
                    if (item.StartsWith("Unchanged", StringComparison.Ordinal))
                    {
                        surplusOnShared++;
                    }
                    else
                    {
                        surplusOnOwnSide.Add($"{name} [{oldText}] -> [{newText}]: {item}");
                    }
                }
            }
        }

        foreach (var failure in failures.Take(25).Concat(surplusOnOwnSide.Take(25)))
        {
            output.WriteLine(failure);
        }

        output.WriteLine($"{failures.Count} fused boundaries, {surplusOnShared} surplus gaps on a shared unchanged run (the documented trade-off), {surplusOnOwnSide.Count} surplus gaps on a segment of the reading's own side, out of {Iterations * 2} readings");
        failures.Should().BeEmpty("a word of either reading is never fused to its neighbour");
        surplusOnOwnSide.Should().BeEmpty("a changed segment's gap is decided by ITS OWN side, so it can never be surplus");
        surplusOnShared.Should().BeLessThan(Iterations / 20, "the documented shared-run trade-off stays rare: pinned well above the measured count, so growth shows");
    }
}

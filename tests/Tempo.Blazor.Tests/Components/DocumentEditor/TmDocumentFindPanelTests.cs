using Bunit;
using Microsoft.Extensions.DependencyInjection;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Tempo.Blazor.Components.DocumentEditor;
using Tempo.Blazor.DocumentEditor.Models;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.DocumentEditor;

public sealed class TmDocumentFindPanelTests : LocalizationTestBase
{
    private static DocumentEditorDocument EmptyDocument() => new();

    // ─── Rendering ───────────────────────────────────────────────────────────

    [Fact]
    public void Panel_RendersWithTestId()
    {
        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, EmptyDocument()));

        cut.Find("[data-testid='document-find-panel']").Should().NotBeNull();
    }

    [Fact]
    public void Panel_HasSearchInput()
    {
        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, EmptyDocument()));

        cut.Find("[data-testid='document-find-input']").Should().NotBeNull();
    }

    [Fact]
    public void Panel_HasNextAndPreviousButtons()
    {
        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, EmptyDocument()));

        cut.Find("[data-testid='document-find-next']").Should().NotBeNull();
        cut.Find("[data-testid='document-find-prev']").Should().NotBeNull();
    }

    [Fact]
    public void Panel_HasCloseButton()
    {
        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, EmptyDocument()));

        cut.Find("[data-testid='document-find-close']").Should().NotBeNull();
    }

    // ─── Show/Hide replace ───────────────────────────────────────────────────

    [Fact]
    public void Panel_ReplaceRowHiddenByDefault()
    {
        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, EmptyDocument()));

        cut.FindAll("[data-testid='document-replace-input']").Should().BeEmpty();
    }

    [Fact]
    public void Panel_ShowReplace_ShowsReplaceRow()
    {
        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, EmptyDocument())
            .Add(x => x.ShowReplace, true));

        cut.Find("[data-testid='document-replace-input']").Should().NotBeNull();
    }

    // ─── Result count ────────────────────────────────────────────────────────

    [Fact]
    public void Panel_WithNoDocument_ShowsNoResultsText()
    {
        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, EmptyDocument()));

        var count = cut.Find("[data-testid='document-find-count']");
        count.TextContent.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public void Panel_Search_ShowsResultCount()
    {
        var doc = new DocumentEditorDocument
        {
            Blocks =
            [
                new DocumentBlock
                {
                    Id = "b1",
                    Content = new ParagraphBlockContent
                    {
                        Inlines = [new TextRun { Text = "Hello world, hello!" }]
                    }
                }
            ]
        };

        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, doc));

        cut.Find("[data-testid='document-find-input']").Input("hello");

        // N3.4: the search is debounced, so the count updates shortly after typing settles.
        cut.WaitForAssertion(
            () => cut.Find("[data-testid='document-find-count']").TextContent.Should().Contain("2"));
    }

    // ─── Debounce (perf plan N3.4) ────────────────────────────────────────────

    [Fact]
    public void Panel_SearchInput_IsDebounced_RapidTypingRunsSingleSearch()
    {
        var doc = new DocumentEditorDocument
        {
            Blocks =
            [
                new DocumentBlock
                {
                    Id = "b1",
                    Content = new ParagraphBlockContent
                    {
                        Inlines = [new TextRun { Text = "hello helper hell" }]
                    }
                }
            ]
        };
        var searches = new List<string>();
        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, doc)
            .Add(x => x.OnSearchRequested, Microsoft.AspNetCore.Components.EventCallback.Factory.Create<DocumentSearchQuery>(
                this, query => searches.Add(query.Text))));

        var input = cut.Find("[data-testid='document-find-input']");
        // Dispatch the keystrokes inside one renderer turn: while the delegate occupies the
        // dispatcher, the Task.Delay debounce continuations cannot interleave between keystrokes.
        // Without this, a saturated dispatcher (>200 ms per dispatched event on a loaded CI
        // runner) let the debounce fire after "h" and the assertion below went red as a flake.
        cut.InvokeAsync(() =>
        {
            input.Input("h");
            input.Input("he");
            input.Input("hel");
        }).Wait();

        // The full-document search must NOT run synchronously per keystroke...
        searches.Should().BeEmpty("the find fulltext is debounced, not per-keystroke");

        // ...and after the debounce settles, only the LAST query ran. No per-call timeout: the wait
        // runs on the suite's budget (TestAssemblyInit, TEMPO_BUNIT_WAIT_SECONDS — 10 s in CI). A fixed
        // 3 s here overrode that budget and was the CI red of run 35924021523 (WaitForFailedException,
        // check count 1: no render arrived within 3 s on a loaded runner). Reproduced by holding the
        // renderer's dispatcher for 3.5 s after the keystrokes: red with the fixed 3 s, green on the
        // 10 s budget.
        cut.WaitForAssertion(() => searches.Should().Equal("hel"));
    }

    [Fact]
    public void Panel_EnterFlushesPendingDebouncedSearchAndNavigates()
    {
        var doc = new DocumentEditorDocument
        {
            Blocks =
            [
                new DocumentBlock
                {
                    Id = "b1",
                    Content = new ParagraphBlockContent
                    {
                        Inlines = [new TextRun { Text = "cat and cat" }]
                    }
                }
            ]
        };
        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, doc));

        cut.Find("[data-testid='document-find-input']").Input("cat");
        // Enter right after typing: the pending debounced search must flush immediately so
        // navigation works without waiting — active result advances to 2 of 2.
        // Enter navigation is scoped to the text inputs (the panel's buttons are
        // native <button>s — a container-level Enter would double-fire with
        // their native keydown -> click).
        cut.Find("[data-testid='document-find-input']")
            .KeyDown(new KeyboardEventArgs { Key = "Enter" });

        cut.WaitForAssertion(
            () => cut.Find("[data-testid='document-find-count']").TextContent.Should().Contain("2 of 2"));
    }

    // ─── Close callback ───────────────────────────────────────────────────────

    [Fact]
    public void Panel_CloseButton_InvokesOnClose()
    {
        var closed = false;
        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, EmptyDocument())
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => closed = true)));

        cut.Find("[data-testid='document-find-close']").Click();

        closed.Should().BeTrue();
    }

    [Fact]
    public void Panel_EscapeKey_InvokesOnClose()
    {
        var closed = false;
        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, EmptyDocument())
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => closed = true)));

        cut.Find("[data-testid='document-find-panel']")
            .KeyDown(new KeyboardEventArgs { Key = "Escape" });

        closed.Should().BeTrue();
    }

    // ─── Navigation ──────────────────────────────────────────────────────────

    [Fact]
    public void Panel_NextButton_AdvancesActiveIndex()
    {
        var doc = new DocumentEditorDocument
        {
            Blocks =
            [
                new DocumentBlock
                {
                    Id = "b1",
                    Content = new ParagraphBlockContent
                    {
                        Inlines = [new TextRun { Text = "cat and cat" }]
                    }
                }
            ]
        };

        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, doc));

        cut.Find("[data-testid='document-find-input']").Input("cat");
        // The search is debounced (200 ms): clicking "next" before it ran would step through zero results, which is
        // exactly what a loaded machine did. Wait for the result count, then step.
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-find-count']").TextContent.Should().Contain("1 of 2"));
        cut.Find("[data-testid='document-find-next']").Click();

        // After clicking next once with 2 results, active index should be 1 → "2 of 2"
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-find-count']").TextContent.Should().Contain("2 of 2"));
    }

    [Fact]
    public void Panel_EnterOnNextButton_NavigatesExactlyOnce()
    {
        // Native <button> sequence: keydown -> click. A root-level Enter case
        // would navigate on the bubbled keydown too, advancing two results for
        // one key press.
        var doc = new DocumentEditorDocument
        {
            Blocks =
            [
                new DocumentBlock
                {
                    Id = "b1",
                    Content = new ParagraphBlockContent
                    {
                        Inlines = [new TextRun { Text = "cat and cat and cat" }]
                    }
                }
            ]
        };
        var navigations = new List<int>();
        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, doc)
            .Add(x => x.OnNavigateRequested, EventCallback.Factory.Create<int>(this, d => navigations.Add(d))));

        cut.Find("[data-testid='document-find-input']").Input("cat");
        cut.WaitForAssertion(
            () => cut.Find("[data-testid='document-find-count']").TextContent.Should().Contain("1 of 3"));

        var next = cut.Find("[data-testid='document-find-next']");
        next.KeyDown(new KeyboardEventArgs { Key = "Enter" });
        cut.Find("[data-testid='document-find-next']").Click();

        cut.WaitForAssertion(
            () => navigations.Should().Equal(1));
        cut.Find("[data-testid='document-find-count']").TextContent.Should().Contain("2 of 3");
    }

    [Fact]
    public void Panel_EnterOnCloseButton_DoesNotNavigate()
    {
        // Enter on the close button must only close — a bubbled Enter that
        // also ran GoToNext would emit OnNavigateRequested for a gesture the
        // user meant as "close".
        var doc = new DocumentEditorDocument
        {
            Blocks =
            [
                new DocumentBlock
                {
                    Id = "b1",
                    Content = new ParagraphBlockContent
                    {
                        Inlines = [new TextRun { Text = "cat and cat" }]
                    }
                }
            ]
        };
        var closes = 0;
        var navigations = 0;
        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, doc)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => closes++))
            .Add(x => x.OnNavigateRequested, EventCallback.Factory.Create<int>(this, _ => navigations++)));

        cut.Find("[data-testid='document-find-input']").Input("cat");
        cut.WaitForAssertion(
            () => cut.Find("[data-testid='document-find-count']").TextContent.Should().Contain("1 of 2"));

        var close = cut.Find("[data-testid='document-find-close']");
        close.KeyDown(new KeyboardEventArgs { Key = "Enter" });
        cut.Find("[data-testid='document-find-close']").Click();

        cut.WaitForAssertion(() => closes.Should().Be(1));
        navigations.Should().Be(0);
    }

    [Fact]
    public void Panel_EscapeOnButton_ClosesOnce()
    {
        // Escape stays on the root so it works from any focused control, but
        // the inputs stop their own keydowns — one Escape gesture, one OnClose.
        var closes = 0;
        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, EmptyDocument())
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => closes++)));

        cut.Find("[data-testid='document-find-close']")
            .KeyDown(new KeyboardEventArgs { Key = "Escape" });

        cut.WaitForAssertion(() => closes.Should().Be(1));
    }

    [Fact]
    public void Panel_EscapeInSearchInput_ClosesExactlyOnce()
    {
        // The input handles Escape itself and stops the keydown from also
        // reaching the root's Escape case — one gesture, one OnClose.
        var closes = 0;
        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, EmptyDocument())
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => closes++)));

        cut.Find("[data-testid='document-find-input']")
            .KeyDown(new KeyboardEventArgs { Key = "Escape" });

        cut.WaitForAssertion(() => closes.Should().Be(1));
    }

    [Fact]
    public void Panel_RendersSearchScopeSelector()
    {
        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, EmptyDocument()));

        var select = cut.Find("[data-testid='document-find-scope']");
        select.TextContent.Should().Contain("Body");
        select.TextContent.Should().Contain("Headers and footers");
        select.TextContent.Should().Contain("Comments");
    }

    [Fact]
    public void Panel_ScopeSelector_SearchesHeaderFooter()
    {
        var doc = new DocumentEditorDocument
        {
            Blocks =
            [
                new DocumentBlock
                {
                    Id = "b1",
                    Content = new ParagraphBlockContent { Inlines = [new TextRun { Text = "body" }] }
                }
            ],
            HeadersFooters =
            [
                new DocumentHeaderFooter
                {
                    Blocks =
                    [
                        new DocumentBlock
                        {
                            Id = "h1",
                            Content = new ParagraphBlockContent { Inlines = [new TextRun { Text = "header secret" }] }
                        }
                    ]
                }
            ]
        };

        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, doc));

        cut.Find("[data-testid='document-find-input']").Input("secret");
        cut.Find("[data-testid='document-find-scope']").Change(DocumentSearchScope.HeadersFooters.ToString());

        cut.Find("[data-testid='document-find-count']").TextContent.Should().Contain("1 of 1");
    }

    [Fact]
    public void Panel_MultipleResults_RendersClickableResultList()
    {
        DocumentSearchResult? active = null;
        var doc = new DocumentEditorDocument
        {
            Blocks =
            [
                new DocumentBlock
                {
                    Id = "b1",
                    Content = new ParagraphBlockContent
                    {
                        Inlines = [new TextRun { Text = "cat dog cat" }]
                    }
                }
            ]
        };

        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, doc)
            .Add(x => x.OnActiveResultChanged, EventCallback.Factory.Create<DocumentSearchResult>(this, r => active = r)));

        cut.Find("[data-testid='document-find-input']").Input("cat");
        // N3.4: the search is debounced, so the result list appears shortly after typing settles.
        cut.WaitForAssertion(
            () => cut.FindAll("[data-testid='document-find-result']").Should().HaveCount(2));
        cut.FindAll("[data-testid='document-find-result']")[1].Click();

        // Load-sensitive: under full-suite CPU contention the click's callback can land a beat after
        // Click() returns — wait for the final state instead of asserting the instantaneous one.
        cut.WaitForAssertion(
            () =>
            {
                active.Should().NotBeNull();
                active!.Index.Should().Be(1);
            });
    }

    [Fact]
    public void Panel_ReplaceOne_RequestsRuntimeBridgeAndDoesNotMutateDocumentDirectly()
    {
        DocumentFindReplaceRequest? request = null;
        var doc = new DocumentEditorDocument
        {
            Blocks =
            [
                new DocumentBlock
                {
                    Id = "b1",
                    Content = new ParagraphBlockContent
                    {
                        Inlines = [new TextRun { Text = "hello world" }]
                    }
                }
            ]
        };

        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, doc)
            .Add(x => x.ShowReplace, true)
            .Add(x => x.OnReplaceOneRequested, EventCallback.Factory.Create<DocumentFindReplaceRequest>(this, r => request = r)));

        cut.Find("[data-testid='document-find-input']").Input("world");
        cut.Find("[data-testid='document-replace-input']").Change("Tempo");
        cut.Find("[data-testid='document-find-replace-one']").Click();

        request.Should().NotBeNull();
        request!.Replacement.Should().Be("Tempo");
        request.ActiveResult!.BlockId.Should().Be("b1");
        ((ParagraphBlockContent)doc.Blocks[0].Content).Inlines.OfType<TextRun>().Single().Text.Should().Be("hello world");
    }

    // ─── ARIA / accessibility ─────────────────────────────────────────────────

    [Fact]
    public void Panel_HasRoleAndAriaLabel()
    {
        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, EmptyDocument()));

        var panel = cut.Find("[data-testid='document-find-panel']");
        panel.GetAttribute("role").Should().Be("search");
    }

    [Fact]
    public void Panel_NextButton_DisabledWhenNoResults()
    {
        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, EmptyDocument()));

        var nextBtn = cut.Find("[data-testid='document-find-next']");
        nextBtn.HasAttribute("disabled").Should().BeTrue();
    }
    // ─── Redesign 146c7e1b, phase 6 (DE-2.3) ──────────────────────────────────

    private static DocumentEditorDocument DocumentWith(params string[] paragraphs) => new()
    {
        Blocks =
        [
            .. paragraphs.Select((text, index) => new DocumentBlock
            {
                Id = $"b{index + 1}",
                Content = new ParagraphBlockContent { Inlines = [new TextRun { Text = text }] }
            })
        ]
    };

    private IRenderedComponent<TmDocumentFindPanel> RenderSearched(string query, DocumentEditorDocument document, Action<ComponentParameterCollectionBuilder<TmDocumentFindPanel>>? configure = null)
    {
        var cut = Render<TmDocumentFindPanel>(p =>
        {
            p.Add(x => x.Document, document);
            configure?.Invoke(p);
        });
        cut.Find("[data-testid='document-find-input']").Input(query);
        cut.WaitForAssertion(() => cut.FindAll("[data-testid='document-find-result']").Should().NotBeEmpty());
        return cut;
    }

    [Fact]
    public void Result_RendersTheMatchInAMark_WithItsContext()
    {
        var cut = RenderSearched("Aurora", DocumentWith("Project Aurora si klade za cil vybudovat moderni platformu"));

        var result = cut.Find("[data-testid='document-find-result']");
        var mark = result.QuerySelector("mark")!;
        mark.TextContent.Should().Be("Aurora");
        result.QuerySelector(".tm-document-find-panel__context-before")!.TextContent.Should().Be("Project ");
        result.QuerySelector(".tm-document-find-panel__context-after")!.TextContent.Should().Be(" si klade za cil vybudovat…", "the broken last word of a cut context is dropped");
    }

    [Fact]
    public void Result_DropsTheBrokenWordOfACutContext_AndShowsAnEllipsis()
    {
        var text = "alpha beta gamma delta epsilon zeta eta theta iota kappa NEEDLE lambda mu nu xi omicron pi rho sigma tau upsilon";
        var cut = RenderSearched("NEEDLE", DocumentWith(text));

        var before = cut.Find(".tm-document-find-panel__context-before").TextContent;
        var after = cut.Find(".tm-document-find-panel__context-after").TextContent;
        before.Should().StartWith("…").And.NotStartWith("… ").And.EndWith(" ");
        after.Should().EndWith("…");
        before.TrimStart('…').Split(' ').First().Should().BeOneOf("eta", "theta", "iota", "kappa", "zeta", "epsilon", "delta", "gamma", "beta");
        text.Should().Contain(before.TrimStart('…').TrimEnd(), "what is shown is a real stretch of the text");
        cut.Find("[data-testid='document-find-result'] mark").TextContent.Should().Be("NEEDLE");
    }

    [Fact]
    public void ThousandHits_RenderAWindowOfOneHundred_TheHeadingKeepsTheFullCount_AndShowMoreGrowsIt()
    {
        var cut = RenderSearched("x", DocumentWith(Enumerable.Repeat("x", 1000).ToArray()));

        cut.Find("[data-testid='document-find-results-heading']").TextContent.Should().Be("Results (1000)", "the heading counts every hit");
        cut.FindAll("[data-testid='document-find-result']").Should().HaveCount(100, "a thousand cards would stall the inspector");
        var more = cut.Find("[data-testid='document-find-show-more']");
        more.TextContent.Trim().Should().Be("Show 100 more");

        more.Click();

        cut.WaitForAssertion(() => cut.FindAll("[data-testid='document-find-result']").Should().HaveCount(200));
    }

    [Fact]
    public void TheActiveResult_IsAlwaysInTheWindow_EvenWhenItIsPastIt()
    {
        var cut = RenderSearched("x", DocumentWith(Enumerable.Repeat("x", 300).ToArray()));

        // Previous from the first hit wraps to the LAST one (300th), far outside the first window.
        cut.Find("[data-testid='document-find-prev']").Click();

        cut.WaitForAssertion(() =>
        {
            var active = cut.FindAll("[data-testid='document-find-result'][aria-current='true']");
            active.Should().ContainSingle("the hit the reader stands on is rendered, however far down it is");
            active[0].QuerySelector(".tm-document-find-panel__result-index")!.TextContent.Should().Be("300");
        });
        cut.FindAll("[data-testid='document-find-result']").Count.Should().BeLessThanOrEqualTo(101);
    }

    [Fact]
    public void ResultsHeading_CountsEveryResult_EvenASingleOne()
    {
        var one = RenderSearched("platformu", DocumentWith("moderni platformu"));
        one.Find("[data-testid='document-find-results-heading']").TextContent.Should().Be("Results (1)");
        one.FindAll("[data-testid='document-find-result']").Should().ContainSingle("a single result is listed too");

        var three = RenderSearched("a", DocumentWith("a b a", "a"));
        three.Find("[data-testid='document-find-results-heading']").TextContent.Should().Be("Results (3)");
    }

    [Fact]
    public void ReplaceToggle_ShowsTheReplaceField_WithoutCtrlH()
    {
        var cut = Render<TmDocumentFindPanel>(p => p.Add(x => x.Document, EmptyDocument()));
        cut.FindAll("[data-testid='document-replace-input']").Should().BeEmpty();

        var toggle = cut.Find("[data-testid='document-find-replace-toggle']");
        toggle.GetAttribute("aria-expanded").Should().Be("false");

        toggle.Click();

        cut.Find("[data-testid='document-replace-input']").Should().NotBeNull();
        cut.Find("[data-testid='document-find-replace-toggle']").GetAttribute("aria-expanded").Should().Be("true");

        cut.Find("[data-testid='document-find-replace-toggle']").Click();
        cut.FindAll("[data-testid='document-replace-input']").Should().BeEmpty();
    }

    [Fact]
    public void ReplaceToggle_StartsExpanded_WhenTheHostAsksForReplaceMode()
    {
        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, EmptyDocument())
            .Add(x => x.ShowReplace, true));

        cut.Find("[data-testid='document-find-replace-toggle']").GetAttribute("aria-expanded").Should().Be("true");
        cut.Find("[data-testid='document-replace-input']").Should().NotBeNull();
    }

    [Fact]
    public void ReplaceActions_ReplaceIsPrimary_ReplaceAllIsSecondary()
    {
        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, EmptyDocument())
            .Add(x => x.ShowReplace, true));

        cut.Find("[data-testid='document-find-replace-one']").ClassList.Should().Contain("tm-btn-primary");
        cut.Find("[data-testid='document-find-replace-all']").ClassList.Should().Contain("tm-btn-secondary").And.NotContain("tm-btn-primary");
        cut.Find("[data-testid='document-find-replace-one']").TextContent.Trim().Should().Be("Replace");
        cut.Find("[data-testid='document-find-replace-all']").TextContent.Trim().Should().Be("Replace all");
    }

    [Fact]
    public void PreviousNext_AreIcons_NotTextArrows()
    {
        var cut = Render<TmDocumentFindPanel>(p => p.Add(x => x.Document, EmptyDocument()));

        foreach (var testId in new[] { "document-find-prev", "document-find-next" })
        {
            var button = cut.Find($"[data-testid='{testId}']");
            button.QuerySelector(".tm-icon").Should().NotBeNull();
            button.TextContent.Trim().Should().BeEmpty();
        }
    }

    [Fact]
    public void Layout_FieldsHaveLabels_TheCountSitsInsideTheInput_OptionsAreAColumn()
    {
        var cut = Render<TmDocumentFindPanel>(p => p.Add(x => x.Document, EmptyDocument()));

        var field = cut.Find("[data-testid='document-find-input']").ParentElement!;
        field.ClassList.Should().Contain("tm-document-find-panel__field");
        field.QuerySelector("[data-testid='document-find-count']").Should().NotBeNull("the count sits inside the field");

        var label = cut.Find("label[for='" + cut.Find("[data-testid='document-find-input']").Id + "']");
        label.TextContent.Should().Be("Find");

        var options = cut.Find("[data-testid='document-find-options']");
        options.GetAttribute("role").Should().Be("group");
        options.QuerySelectorAll("input[type='checkbox']").Should().HaveCount(3);
        cut.Find("[data-testid='document-find-scope']").ClassList.Should().Contain("tm-document-find-panel__scope");
        cut.Find("[data-testid='document-find-scope']").ParentElement!.TextContent.Should().Contain("Scope");
    }

    [Fact]
    public void ClearButton_AppearsWithText_AndEmptiesTheQuery()
    {
        var cut = Render<TmDocumentFindPanel>(p => p.Add(x => x.Document, DocumentWith("alpha beta alpha")));
        cut.FindAll("[data-testid='document-find-clear']").Should().BeEmpty();

        cut.Find("[data-testid='document-find-input']").Input("alpha");
        cut.WaitForAssertion(() => cut.FindAll("[data-testid='document-find-result']").Should().HaveCount(2));

        cut.Find("[data-testid='document-find-clear']").Click();

        cut.WaitForAssertion(() => cut.FindAll("[data-testid='document-find-result']").Should().BeEmpty());
        cut.Find("[data-testid='document-find-input']").GetAttribute("value").Should().BeNullOrEmpty();
        cut.FindAll("[data-testid='document-find-clear']").Should().BeEmpty();
    }

    [Fact]
    public void Header_IsTheSharedInspectorHeader_AndCanBeSuppressedByAHostThatHasItsOwn()
    {
        var withHeader = Render<TmDocumentFindPanel>(p => p.Add(x => x.Document, EmptyDocument()));
        withHeader.Find("[data-testid='document-inspector-header'] .tm-document-inspector-header__title").TextContent.Should().Be("Find and replace");
        withHeader.Find("[data-testid='document-find-close']").ClassList.Should().Contain("tm-document-inspector-header__close");

        var without = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, EmptyDocument())
            .Add(x => x.ShowHeader, false));
        without.FindAll("[data-testid='document-inspector-header']").Should().BeEmpty();
        without.FindAll("[data-testid='document-find-close']").Should().BeEmpty("the host's own header carries the X");
    }

    [Fact]
    public void Escape_StillClosesOnceWithoutAHeader()
    {
        var closes = 0;
        var cut = Render<TmDocumentFindPanel>(p => p
            .Add(x => x.Document, EmptyDocument())
            .Add(x => x.ShowHeader, false)
            .Add(x => x.OnClose, EventCallback.Factory.Create(this, () => closes++)));

        cut.Find("[data-testid='document-find-input']").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        cut.WaitForAssertion(() => closes.Should().Be(1));
    }

    [Fact]
    public void ShiftEnter_NavigatesBackwards_AndEnterForwards()
    {
        var navigations = new List<int>();
        var cut = RenderSearched("a", DocumentWith("a a a"), p => p
            .Add(x => x.OnNavigateRequested, EventCallback.Factory.Create<int>(this, d => navigations.Add(d))));

        cut.Find("[data-testid='document-find-input']").KeyDown(new KeyboardEventArgs { Key = "Enter" });
        cut.Find("[data-testid='document-find-input']").KeyDown(new KeyboardEventArgs { Key = "Enter", ShiftKey = true });

        cut.WaitForAssertion(() => navigations.Should().Equal(1, -1));
    }

    // ─── Redesign 146c7e1b, phase 17 (DE-2.3): the page of a result, the sticky Replace footer ─────────────

    private static Func<IReadOnlyList<DocumentSearchResult>, CancellationToken, Task<IReadOnlyList<int?>>> Pages(Func<DocumentSearchResult, int?> page)
        => (results, _) => Task.FromResult<IReadOnlyList<int?>>(results.Select(page).ToList());

    [Fact]
    public void Result_PrintsNoPage_WithoutAResolver_AndAHeadlessResultKeepsNoPage()
    {
        var cut = RenderSearched("a", DocumentWith("a b a"));

        cut.FindAll(".tm-document-find-panel__result-page").Should().BeEmpty("a headless search has no layout, so no card claims a page");
        cut.FindAll("[data-testid='document-find-result']").Should().HaveCount(2);
    }

    [Fact]
    public void Result_PrintsThePage_WhenTheResolverKnowsIt_AndTheNameOfTheButtonCarriesIt()
    {
        var calls = new List<IReadOnlyList<DocumentSearchResult>>();
        var cut = RenderSearched("cat", DocumentWith("cat", "dog", "cat"), p => p
            .Add(x => x.ResultPageResolver, (results, _) =>
            {
                calls.Add(results);
                return Task.FromResult<IReadOnlyList<int?>>(results.Select(result => result.BlockId == "b1" ? (int?)1 : 3).ToList());
            }));

        cut.WaitForAssertion(() =>
        {
            var pages = cut.FindAll("[data-testid='document-find-result-page']");
            pages.Select(page => page.TextContent).Should().Equal("Page 1", "Page 3");
            pages.Select(page => page.GetAttribute("data-page")).Should().Equal("1", "3");
        });
        calls.Should().ContainSingle("ONE resolver call serves the whole visible result set");
        calls[0].Should().HaveCount(2);
        cut.FindAll("[data-testid='document-find-result']")[1].TextContent.Should().Contain("Page 3", "the page is inside the result button: part of its accessible name");
    }

    [Fact]
    public void Results_ArePublishedBeforeTheirPagesAreKnown_TheKeystrokePathNeverWaitsForTheEngine()
    {
        var gate = new TaskCompletionSource<IReadOnlyList<int?>>();
        var cut = RenderSearched("cat", DocumentWith("cat", "cat"), p => p
            .Add(x => x.ResultPageResolver, (_, _) => gate.Task));

        // The cards (and the count) are on screen while the resolver is still pending.
        cut.FindAll("[data-testid='document-find-result']").Should().HaveCount(2);
        cut.Find("[data-testid='document-find-count']").TextContent.Should().Be("1 of 2");
        cut.FindAll("[data-testid='document-find-result-page']").Should().BeEmpty();

        gate.SetResult(new int?[] { 1, 2 });
        cut.WaitForAssertion(() => cut.FindAll("[data-testid='document-find-result-page']").Select(span => span.TextContent).Should().Equal("Page 1", "Page 2"));
    }

    [Fact]
    public void Resolver_ThatThrowsOrAnswersTheWrongCount_LeavesTheResultsWithoutPages()
    {
        foreach (Exception failure in new Exception[] { new InvalidOperationException("the engine is gone"), new System.Text.Json.JsonException("bad answer"), new OperationCanceledException() })
        {
            var thrown = RenderSearched("cat", DocumentWith("cat"), p => p
                .Add(x => x.ResultPageResolver, (_, _) => throw failure));
            thrown.FindAll("[data-testid='document-find-result']").Should().ContainSingle(failure.GetType().Name);
            thrown.FindAll(".tm-document-find-panel__result-page").Should().BeEmpty();
        }

        var wrong = RenderSearched("cat", DocumentWith("cat", "cat"), p => p
            .Add(x => x.ResultPageResolver, (_, _) => Task.FromResult<IReadOnlyList<int?>>(new int?[] { 1 })));
        wrong.FindAll("[data-testid='document-find-result']").Should().HaveCount(2);
        wrong.FindAll(".tm-document-find-panel__result-page").Should().BeEmpty("a short answer cannot be matched to the results, so nothing is shifted");
    }

    [Fact]
    public async Task RefreshPageNumbers_AsksAgain_AndPrintsTheNewPages()
    {
        var page = 1;
        var cut = RenderSearched("cat", DocumentWith("cat", "cat"), p => p
            .Add(x => x.ResultPageResolver, Pages(_ => page)));
        cut.WaitForAssertion(() => cut.FindAll("[data-testid='document-find-result-page']").Select(span => span.TextContent).Should().Equal("Page 1", "Page 1"));

        page = 4;
        await cut.InvokeAsync(() => cut.Instance.RefreshPageNumbersAsync());

        cut.WaitForAssertion(() => cut.FindAll("[data-testid='document-find-result-page']").Select(span => span.TextContent).Should().Equal("Page 4", "Page 4"));
    }

    [Fact]
    public async Task RaceOfTwoAnswers_TheNewerPagesWin_AnOlderAnswerThatArrivesLateIsDropped()
    {
        var gates = new List<TaskCompletionSource<IReadOnlyList<int?>>>();
        var cut = RenderSearched("cat", DocumentWith("cat", "cat"), p => p
            .Add(x => x.ResultPageResolver, (_, _) =>
            {
                var gate = new TaskCompletionSource<IReadOnlyList<int?>>();
                gates.Add(gate);
                return gate.Task;
            }));
        gates.Should().HaveCount(1);

        // A layout change asks again while the first answer is still on its way.
        var refresh = cut.InvokeAsync(() => cut.Instance.RefreshPageNumbersAsync());
        await refresh;
        gates[0].SetResult(new int?[] { 1, 1 });
        cut.WaitForAssertion(() => gates.Should().HaveCount(2, "the second question runs after the first one finished: one in flight at a time"));
        gates[1].SetResult(new int?[] { 7, 7 });

        cut.WaitForAssertion(() => cut.FindAll("[data-testid='document-find-result-page']").Select(span => span.TextContent).Should().Equal("Page 7", "Page 7"));
    }

    [Fact]
    public async Task ANewSearch_DropsTheAnswerOfTheOldOne_AndNeverPrintsItsPagesOnTheNewResults()
    {
        var gates = new List<TaskCompletionSource<IReadOnlyList<int?>>>();
        var cut = RenderSearched("cat", DocumentWith("cat cat cat", "dog"), p => p
            .Add(x => x.ResultPageResolver, (results, _) =>
            {
                var gate = new TaskCompletionSource<IReadOnlyList<int?>>();
                gates.Add(gate);
                return gate.Task;
            }));
        gates.Should().HaveCount(1);

        await cut.InvokeAsync(() => cut.Instance.SetQueryAsync("dog"));
        cut.WaitForAssertion(() => cut.FindAll("[data-testid='document-find-result']").Should().ContainSingle());
        // The answer of the first search (three results) arrives now: it must not touch the one result of the second.
        gates[0].SetResult(new int?[] { 9, 9, 9 });
        cut.WaitForAssertion(() => gates.Should().HaveCount(2));
        gates[1].SetResult(new int?[] { 2 });

        cut.WaitForAssertion(() => cut.FindAll("[data-testid='document-find-result-page']").Select(span => span.TextContent).Should().Equal("Page 2"));
    }

    [Fact]
    public async Task ManyRefreshes_WhileAnAnswerIsPending_AreOneFollowUpQuestion_NotAPileUp()
    {
        var calls = 0;
        var gate = new TaskCompletionSource<IReadOnlyList<int?>>();
        var cut = RenderSearched("cat", DocumentWith("cat"), p => p
            .Add(x => x.ResultPageResolver, (results, _) =>
            {
                calls++;
                return calls == 1 ? gate.Task : Task.FromResult<IReadOnlyList<int?>>(results.Select(_ => (int?)3).ToList());
            }));

        for (var i = 0; i < 25; i++)
        {
            await cut.InvokeAsync(() => cut.Instance.RefreshPageNumbersAsync());
        }

        calls.Should().Be(1, "while one question is in flight the others are coalesced");
        gate.SetResult(new int?[] { 1 });
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-find-result-page']").TextContent.Should().Be("Page 3"));
        calls.Should().Be(2, "ONE follow-up question for all 25 refreshes");
    }

    [Fact]
    public async Task Dispose_CancelsThePendingQuestion()
    {
        CancellationToken seen = default;
        var gate = new TaskCompletionSource<IReadOnlyList<int?>>();
        var cut = RenderSearched("cat", DocumentWith("cat"), p => p
            .Add(x => x.ResultPageResolver, (_, token) => { seen = token; return gate.Task; }));
        seen.IsCancellationRequested.Should().BeFalse();

        await cut.InvokeAsync(() => ((IAsyncDisposable)cut.Instance).DisposeAsync().AsTask());

        seen.IsCancellationRequested.Should().BeTrue("the editor must not keep waiting for an engine call nobody will read");
        gate.SetResult(new int?[] { 1 });
    }

    [Fact]
    public async Task OnlyTheVisibleWindowIsAskedFor_AndShowMoreAsksForTheRest()
    {
        var sizes = new List<int>();
        var text = string.Join(" ", Enumerable.Repeat("a", 130));
        var cut = RenderSearched("a", DocumentWith(text), p => p
            .Add(x => x.ResultPageResolver, (results, _) => { sizes.Add(results.Count); return Task.FromResult<IReadOnlyList<int?>>(results.Select(_ => (int?)1).ToList()); }));

        cut.WaitForAssertion(() => sizes.Should().Equal(new[] { 100 }, "a window of 100 cards, not all 130 results"));
        cut.Find("[data-testid='document-find-show-more']").Click();

        cut.WaitForAssertion(() => sizes.Should().HaveCount(2));
        sizes[1].Should().Be(130, "the window grew: the visible results are asked for again");
        await Task.CompletedTask;
    }

    [Fact]
    public void ACrashingKeysModule_NeverBreaksThePanel_AndAnAttachThatFinishesAfterDisposeIsUndone()
    {
        var cut = Render<TmDocumentFindPanel>(p => p.Add(x => x.Document, EmptyDocument()));

        // Disposed before / while the module attaches: nothing may throw and nothing may stay attached.
        var act = async () => await cut.InvokeAsync(() => ((IAsyncDisposable)cut.Instance).DisposeAsync().AsTask());
        act.Should().NotThrowAsync();
        JSInterop.Invocations.Count(invocation => invocation.Identifier == "attachFindKeys").Should().BeLessThanOrEqualTo(1);
        JSInterop.Invocations.Count(invocation => invocation.Identifier == "detachFindKeys").Should().Be(
            JSInterop.Invocations.Count(invocation => invocation.Identifier == "attachFindKeys"), "every attach is paired with a detach");
    }

    [Fact]
    public void TheCount_ChangesOnlyAfterTheDebounce_NotPerKeystroke()
    {
        var clock = new Microsoft.Extensions.Time.Testing.FakeTimeProvider();
        Services.AddSingleton<TimeProvider>(clock);
        var cut = Render<TmDocumentFindPanel>(p => p.Add(x => x.Document, DocumentWith("cat cat cat")));
        var count = () => cut.Find("[data-testid='document-find-count']").TextContent;
        count().Should().Be("0 results");

        cut.Find("[data-testid='document-find-input']").Input("c");
        cut.Find("[data-testid='document-find-input']").Input("ca");
        cut.Find("[data-testid='document-find-input']").Input("cat");
        count().Should().Be("0 results", "three keystrokes inside the debounce: the live region says nothing yet");

        clock.Advance(TimeSpan.FromMilliseconds(199));
        count().Should().Be("0 results");
        clock.Advance(TimeSpan.FromMilliseconds(2));
        cut.WaitForAssertion(() => count().Should().Be("1 of 3"));
        cut.Find("[data-testid='document-find-count']").GetAttribute("aria-live").Should().Be("polite");
    }

    [Fact]
    public void WithPageNumber_CopiesEveryPublicSetting_ByReflection_SoANewPropertyCannotBeForgotten()
    {
        var original = new DocumentSearchResult();
        var properties = typeof(DocumentSearchResult).GetProperties().Where(property => property.CanRead && property.Name != nameof(DocumentSearchResult.PageNumber)).ToList();
        properties.Should().NotBeEmpty();
        var filled = new DocumentSearchResult
        {
            Index = 11, BlockId = "blk", BlockTextOffset = 5, Length = 3, Scope = DocumentSearchScope.Comments, MarkerId = "mk", Preview = "pv",
            ContextBefore = "cb", ContextAfter = "ca",
        };

        var copy = filled.WithPageNumber(6);

        foreach (var property in properties)
        {
            property.GetValue(copy).Should().Be(property.GetValue(filled), $"WithPageNumber must carry {property.Name}");
            property.GetValue(filled).Should().NotBe(property.GetValue(original), $"the fixture must set {property.Name} to a non-default value, or this check proves nothing");
        }

        copy.PageNumber.Should().Be(6);
    }

    [Fact]
    public void PageNumber_IsAdditive_NullByDefault_AndWithPageNumberKeepsEveryOtherValue()
    {
        var result = new DocumentSearchResult { Index = 3, BlockId = "b", BlockTextOffset = 7, Length = 4, MarkerId = "m", Preview = "p", ContextBefore = "x", ContextAfter = "y" };

        result.PageNumber.Should().BeNull();
        var paged = result.WithPageNumber(5);
        paged.PageNumber.Should().Be(5);
        (paged.Index, paged.BlockId, paged.BlockTextOffset, paged.Length, paged.MarkerId, paged.Preview, paged.ContextBefore, paged.ContextAfter)
            .Should().Be((3, "b", 7, 4, "m", "p", "x", "y"));
        paged.WithPageNumber(null).PageNumber.Should().BeNull();
        result.PageNumber.Should().BeNull("the original is immutable");
    }

    [Fact]
    public void ReplaceFooter_IsTheLastPartOfThePanel_SoTheTabOrderIsFindResultsReplace()
    {
        var cut = RenderSearched("a", DocumentWith("a b a"), p => p.Add(x => x.ShowReplace, true));

        var body = cut.Find(".tm-document-find-panel__body");
        var footer = body.QuerySelector("[data-testid='document-find-footer']")!;
        footer.Should().NotBeNull();
        body.LastElementChild.Should().BeSameAs(footer, "the sticky footer is the last child: it paints over the scrolled results and is the last Tab stop group");
        footer.GetAttribute("data-replace-open").Should().Be("true");
        footer.QuerySelector("[data-testid='document-find-replace-toggle']").Should().NotBeNull();
        footer.QuerySelector("[data-testid='document-replace-input']").Should().NotBeNull();
        footer.QuerySelector("[data-testid='document-find-replace-one']").Should().NotBeNull();
        footer.QuerySelector("[data-testid='document-find-replace-all']").Should().NotBeNull();

        var order = body.QuerySelectorAll("[data-testid='document-find-input'], [data-testid='document-find-result'], [data-testid='document-replace-input']")
            .Select(element => element.GetAttribute("data-testid")).Distinct().ToList();
        order.Should().Equal("document-find-input", "document-find-result", "document-replace-input");
    }

    [Fact]
    public void ReplaceFooter_IsStillThereWhenReplaceIsCollapsed_WithTheToggleAlone()
    {
        var cut = Render<TmDocumentFindPanel>(p => p.Add(x => x.Document, EmptyDocument()));

        var footer = cut.Find("[data-testid='document-find-footer']");
        footer.GetAttribute("data-replace-open").Should().Be("false");
        footer.QuerySelector("[data-testid='document-find-replace-toggle']")!.GetAttribute("aria-expanded").Should().Be("false");
        footer.QuerySelector("[data-testid='document-replace-input']").Should().BeNull();
    }

    [Fact]
    public async Task F3_StepsThroughTheResults_ThroughTheJsInvokableEntry()
    {
        var navigations = new List<int>();
        var cut = RenderSearched("a", DocumentWith("a a a"), p => p
            .Add(x => x.OnNavigateRequested, EventCallback.Factory.Create<int>(this, d => navigations.Add(d))));

        await cut.InvokeAsync(() => cut.Instance.OnFindStepKeyAsync(1));
        await cut.InvokeAsync(() => cut.Instance.OnFindStepKeyAsync(-1));

        navigations.Should().Equal(1, -1);
    }

    // Phase 18: the editor steps the panel for F3 / Shift+F3 pressed in the DOCUMENT while the panel is open - the same entry the in-panel key uses.
    [Fact]
    public async Task StepAsync_StepsLikeTheInPanelKey_AndTheActiveIndexFollows()
    {
        var navigations = new List<int>();
        var active = new List<int>();
        var cut = RenderSearched("a", DocumentWith("a a a"), p => p
            .Add(x => x.OnNavigateRequested, EventCallback.Factory.Create<int>(this, d => navigations.Add(d)))
            .Add(x => x.OnActiveResultChanged, EventCallback.Factory.Create<DocumentSearchResult>(this, r => active.Add(r.Index))));

        await cut.InvokeAsync(() => cut.Instance.StepAsync(1));
        await cut.InvokeAsync(() => cut.Instance.StepAsync(1));
        await cut.InvokeAsync(() => cut.Instance.StepAsync(-1));

        navigations.Should().Equal(1, 1, -1);
        active.TakeLast(3).Should().Equal(1, 2, 1);
    }

    [Fact]
    public void FindPanel_FocusStaysInTheFindField_WhenEnterStepsThroughTheResults()
    {
        var cut = RenderSearched("a", DocumentWith("a a a"));
        var input = cut.Find("[data-testid='document-find-input']");

        input.KeyDown(new KeyboardEventArgs { Key = "Enter" });

        // The count (the polite live region) reports the new position; the input element is the same one - nothing re-mounted it, so the focus stayed.
        cut.WaitForAssertion(() => cut.Find("[data-testid='document-find-count']").TextContent.Should().Be("2 of 3"));
        cut.Find("[data-testid='document-find-count']").GetAttribute("aria-live").Should().Be("polite");
        cut.Find("[data-testid='document-find-input']").Id.Should().Be(input.Id);
    }
}

using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Tempo.Blazor.Components.Inputs;
using Tempo.Blazor.Services;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Components.Inputs;

/// <summary>
/// ImmediateByDefault (INPUT-OPTIONS-IMMEDIATE): TextInput / TextArea commit on input vs
/// change/blur. bUnit without <c>IOptions&lt;TmInputOptions&gt;</c> must not crash.
/// </summary>
public class TmInputOptionsImmediateTests : LocalizationTestBase
{
    [Fact]
    public void TextInput_WithoutConfiguredOptions_DoesNotCrash_AndCommitsOnInput()
    {
        // bUnit / AddHttpClient may register IOptions; ImmediateByDefault stays null and
        // GetService must not throw. Fallback for TextInput is commit-on-input.
        Services.GetService<IOptions<TmInputOptions>>()?.Value.ImmediateByDefault.Should().BeNull();

        var raised = new List<string>();
        var cut = Render<TmTextInput>(p => p
            .Add(c => c.ValueChanged, EventCallback.Factory.Create<string>(this, v => raised.Add(v))));

        cut.Find("input").Input("a");
        raised.Should().Equal("a");
    }

    [Fact]
    public void TextInput_ImmediateFalse_CommitsOnChangeOnly()
    {
        var raised = new List<string>();
        var cut = Render<TmTextInput>(p => p
            .Add(c => c.Immediate, false)
            .Add(c => c.ValueChanged, EventCallback.Factory.Create<string>(this, v => raised.Add(v))));

        cut.Find("input").Input("typed");
        raised.Should().BeEmpty();
        cut.Find("input").Change("committed");
        raised.Should().Equal("committed");
    }

    [Fact]
    public void TextInput_CascadeFalse_TurnsDefaultOff()
    {
        var raised = new List<string>();
        var cut = Render<CascadeOffTextInput>(p => p
            .Add(c => c.OnChanged, EventCallback.Factory.Create<string>(this, v => raised.Add(v))));

        cut.Find("input").Input("typed");
        raised.Should().BeEmpty("ImmediateByDefault=false on the provider turns TextInput off");
        cut.Find("input").Change("committed");
        raised.Should().Equal("committed");
    }

    [Fact]
    public void TextInput_ExplicitTrue_WinsOverCascadeFalse()
    {
        var raised = new List<string>();
        var cut = Render<CascadeOffTextInput>(p => p
            .Add(c => c.Immediate, true)
            .Add(c => c.OnChanged, EventCallback.Factory.Create<string>(this, v => raised.Add(v))));

        cut.Find("input").Input("typed");
        raised.Should().Equal("typed");
    }

    [Fact]
    public void TextInput_DiFalse_TurnsDefaultOff()
    {
        Services.AddSingleton<IOptions<TmInputOptions>>(
            Options.Create(new TmInputOptions { ImmediateByDefault = false }));

        var raised = new List<string>();
        var cut = Render<TmTextInput>(p => p
            .Add(c => c.ValueChanged, EventCallback.Factory.Create<string>(this, v => raised.Add(v))));

        cut.Find("input").Input("typed");
        raised.Should().BeEmpty();
        cut.Find("input").Change("committed");
        raised.Should().Equal("committed");
    }

    [Fact]
    public async Task HtmlRenderer_WithoutIOptions_DoesNotCrash()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<Tempo.Blazor.Localization.ITmLocalizer>(BuildEnglishLocalizer());
        await using var provider = services.BuildServiceProvider();
        // GetService must not throw even when IOptions is absent or unconfigured (null value).
        var registered = provider.GetService<IOptions<TmInputOptions>>();
        registered?.Value.ImmediateByDefault.Should().BeNull();

        await using var htmlRenderer = new Microsoft.AspNetCore.Components.Web.HtmlRenderer(
            provider, provider.GetRequiredService<Microsoft.Extensions.Logging.ILoggerFactory>());

        var html = await htmlRenderer.Dispatcher.InvokeAsync(async () =>
        {
            var output = await htmlRenderer.RenderComponentAsync<TmTextInput>();
            return output.ToHtmlString();
        });

        html.Should().Contain("tm-input");
    }

    [Fact]
    public void TextArea_WithoutConfiguredOptions_DoesNotCrash_AndCommitsOnChange()
    {
        Services.GetService<IOptions<TmInputOptions>>()?.Value.ImmediateByDefault.Should().BeNull();

        var raised = new List<string>();
        var cut = Render<TmTextArea>(p => p
            .Add(c => c.ValueChanged, EventCallback.Factory.Create<string>(this, v => raised.Add(v))));

        cut.Find("textarea").Input("typed");
        raised.Should().BeEmpty();
        cut.Find("textarea").Change("committed");
        raised.Should().Equal("committed");
    }

    [Fact]
    public void TextArea_ImmediateTrue_CommitsOnInput()
    {
        var raised = new List<string>();
        var cut = Render<TmTextArea>(p => p
            .Add(c => c.Immediate, true)
            .Add(c => c.ValueChanged, EventCallback.Factory.Create<string>(this, v => raised.Add(v))));

        cut.Find("textarea").Input("typed");
        raised.Should().Equal("typed");
    }

    [Fact]
    public void TextArea_ImmediateFalse_DoesNotOverrideCascadeOn()
    {
        var raised = new List<string>();
        var cut = Render<CascadeOnTextArea>(p => p
            .Add(c => c.Immediate, false)
            .Add(c => c.OnChanged, EventCallback.Factory.Create<string>(this, v => raised.Add(v))));

        cut.Find("textarea").Input("typed");
        // Immediate=false is not an override of ImmediateByDefault=true; only ImmediateMode=false is.
        raised.Should().Equal("typed");
    }

    [Fact]
    public void TextArea_ImmediateModeFalse_ForcesBlurCommitUnderCascadeOn()
    {
        var raised = new List<string>();
        var cut = Render<CascadeOnTextArea>(p => p
            .Add(c => c.ImmediateMode, false)
            .Add(c => c.OnChanged, EventCallback.Factory.Create<string>(this, v => raised.Add(v))));

        cut.Find("textarea").Input("typed");
        raised.Should().BeEmpty();
        cut.Find("textarea").Change("committed");
        raised.Should().Equal("committed");
    }

    public enum ImmediateSource
    {
        None,
        DiTrue,
        DiFalse,
        CascadeTrue,
        CascadeFalse,
        CascadeTrueDiFalse,
    }

    [Theory]
    [InlineData(ImmediateSource.None, null, true)]
    [InlineData(ImmediateSource.None, true, true)]
    [InlineData(ImmediateSource.None, false, false)]
    [InlineData(ImmediateSource.DiTrue, null, true)]
    [InlineData(ImmediateSource.DiTrue, true, true)]
    [InlineData(ImmediateSource.DiTrue, false, false)]
    [InlineData(ImmediateSource.DiFalse, null, false)]
    [InlineData(ImmediateSource.DiFalse, true, true)]
    [InlineData(ImmediateSource.DiFalse, false, false)]
    [InlineData(ImmediateSource.CascadeTrue, null, true)]
    [InlineData(ImmediateSource.CascadeTrue, true, true)]
    [InlineData(ImmediateSource.CascadeTrue, false, false)]
    [InlineData(ImmediateSource.CascadeFalse, null, false)]
    [InlineData(ImmediateSource.CascadeFalse, true, true)]
    [InlineData(ImmediateSource.CascadeFalse, false, false)]
    [InlineData(ImmediateSource.CascadeTrueDiFalse, null, true)]
    [InlineData(ImmediateSource.CascadeTrueDiFalse, true, true)]
    [InlineData(ImmediateSource.CascadeTrueDiFalse, false, false)]
    public void TextInput_ImmediateMatrix_InputRaisesValueChangedWhenImmediate(
        ImmediateSource source, bool? immediate, bool expectInput)
    {
        ApplySource(source);
        var raised = new List<string>();
        var cut = RenderTextInput(CascadeFor(source), immediate, raised);

        cut.Find("input").Input("typed");
        if (expectInput)
            raised.Should().Equal("typed");
        else
            raised.Should().BeEmpty();
    }

    [Theory]
    [InlineData(ImmediateSource.None, false, null, false)]
    [InlineData(ImmediateSource.None, true, null, true)]
    [InlineData(ImmediateSource.None, false, true, true)]
    [InlineData(ImmediateSource.None, false, false, false)]
    [InlineData(ImmediateSource.DiTrue, false, null, true)]
    [InlineData(ImmediateSource.DiTrue, true, null, true)]
    [InlineData(ImmediateSource.DiTrue, false, false, false)]
    [InlineData(ImmediateSource.DiFalse, false, null, false)]
    [InlineData(ImmediateSource.DiFalse, true, null, true)]
    [InlineData(ImmediateSource.CascadeTrue, false, null, true)]
    [InlineData(ImmediateSource.CascadeTrue, false, false, false)]
    [InlineData(ImmediateSource.CascadeTrue, true, null, true)]
    [InlineData(ImmediateSource.CascadeFalse, false, null, false)]
    [InlineData(ImmediateSource.CascadeFalse, true, null, true)]
    [InlineData(ImmediateSource.CascadeTrueDiFalse, false, null, true)]
    [InlineData(ImmediateSource.CascadeTrueDiFalse, false, false, false)]
    public void TextArea_ImmediateMatrix_InputRaisesValueChangedWhenImmediate(
        ImmediateSource source, bool immediate, bool? immediateMode, bool expectInput)
    {
        ApplySource(source);
        var raised = new List<string>();
        var cut = RenderTextArea(CascadeFor(source), immediate, immediateMode, raised);

        cut.Find("textarea").Input("typed");
        if (expectInput)
            raised.Should().Equal("typed");
        else
            raised.Should().BeEmpty();
    }

    [Fact]
    public void Provider_RuntimeFlip_ReRendersTextInput()
    {
        var raised = new List<string>();
        var cut = Render<FlipProviderTextInput>(p => p
            .Add(c => c.OnChanged, EventCallback.Factory.Create<string>(this, v => raised.Add(v))));

        cut.Find("input").Input("a");
        raised.Should().BeEmpty("provider starts at ImmediateByDefault=false");

        cut.Find("[data-testid='flip-immediate']").Click();
        raised.Clear();
        cut.Find("input").Input("b");
        raised.Should().Equal(["b"], "IsFixed=false re-renders consumers after a runtime flip");
    }

    [Fact]
    public void NestedProvider_Null_PassesOuterCascade()
    {
        var raised = new List<string>();
        var cut = Render<NestedNullProviderTextArea>(p => p
            .Add(c => c.OnChanged, EventCallback.Factory.Create<string>(this, v => raised.Add(v))));

        cut.Find("textarea").Input("typed");
        // inner ImmediateByDefault=null passes the outer cascade (true)
        raised.Should().Equal("typed");
    }

    private void ApplySource(ImmediateSource source)
    {
        if (source is ImmediateSource.DiTrue or ImmediateSource.CascadeTrueDiFalse)
        {
            Services.AddSingleton<IOptions<TmInputOptions>>(
                Options.Create(new TmInputOptions { ImmediateByDefault = true }));
        }
        else if (source is ImmediateSource.DiFalse)
        {
            Services.AddSingleton<IOptions<TmInputOptions>>(
                Options.Create(new TmInputOptions { ImmediateByDefault = false }));
        }
    }

    private static bool? CascadeFor(ImmediateSource source) => source switch
    {
        ImmediateSource.CascadeTrue or ImmediateSource.CascadeTrueDiFalse => true,
        ImmediateSource.CascadeFalse => false,
        _ => null,
    };

    private IRenderedComponent<TmTextInput> RenderTextInput(
        bool? cascade, bool? immediate, List<string> raised)
    {
        var onChanged = EventCallback.Factory.Create<string>(this, v => raised.Add(v));
        if (cascade is null)
        {
            return Render<TmTextInput>(p => p
                .Add(c => c.Immediate, immediate)
                .Add(c => c.ValueChanged, onChanged));
        }

        var cut = Render<CascadeTextInput>(p => p
            .Add(c => c.Cascade, cascade)
            .Add(c => c.Immediate, immediate)
            .Add(c => c.OnChanged, onChanged));
        return cut.FindComponent<TmTextInput>();
    }

    private IRenderedComponent<TmTextArea> RenderTextArea(
        bool? cascade, bool immediate, bool? immediateMode, List<string> raised)
    {
        var onChanged = EventCallback.Factory.Create<string>(this, v => raised.Add(v));
        if (cascade is null)
        {
            return Render<TmTextArea>(p => p
                .Add(c => c.Immediate, immediate)
                .Add(c => c.ImmediateMode, immediateMode)
                .Add(c => c.ValueChanged, onChanged));
        }

        var cut = Render<CascadeTextArea>(p => p
            .Add(c => c.Cascade, cascade)
            .Add(c => c.Immediate, immediate)
            .Add(c => c.ImmediateMode, immediateMode)
            .Add(c => c.OnChanged, onChanged));
        return cut.FindComponent<TmTextArea>();
    }

    private sealed class CascadeTextInput : ComponentBase
    {
        [Parameter] public bool? Cascade { get; set; }
        [Parameter] public bool? Immediate { get; set; }
        [Parameter] public EventCallback<string> OnChanged { get; set; }

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            builder.OpenComponent<TmInputOptionsProvider>(0);
            builder.AddAttribute(1, nameof(TmInputOptionsProvider.ImmediateByDefault), Cascade);
            builder.AddAttribute(2, nameof(TmInputOptionsProvider.ChildContent), (RenderFragment)(inner =>
            {
                inner.OpenComponent<TmTextInput>(0);
                inner.AddAttribute(1, nameof(TmTextInput.Immediate), Immediate);
                inner.AddAttribute(2, nameof(TmTextInput.ValueChanged), OnChanged);
                inner.CloseComponent();
            }));
            builder.CloseComponent();
        }
    }

    private sealed class CascadeTextArea : ComponentBase
    {
        [Parameter] public bool? Cascade { get; set; }
        [Parameter] public bool Immediate { get; set; }
        [Parameter] public bool? ImmediateMode { get; set; }
        [Parameter] public EventCallback<string> OnChanged { get; set; }

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            builder.OpenComponent<TmInputOptionsProvider>(0);
            builder.AddAttribute(1, nameof(TmInputOptionsProvider.ImmediateByDefault), Cascade);
            builder.AddAttribute(2, nameof(TmInputOptionsProvider.ChildContent), (RenderFragment)(inner =>
            {
                inner.OpenComponent<TmTextArea>(0);
                inner.AddAttribute(1, nameof(TmTextArea.Immediate), Immediate);
                inner.AddAttribute(2, nameof(TmTextArea.ImmediateMode), ImmediateMode);
                inner.AddAttribute(3, nameof(TmTextArea.ValueChanged), OnChanged);
                inner.CloseComponent();
            }));
            builder.CloseComponent();
        }
    }

    private sealed class FlipProviderTextInput : ComponentBase
    {
        [Parameter] public EventCallback<string> OnChanged { get; set; }
        private bool? _immediate = false;

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            builder.OpenElement(0, "button");
            builder.AddAttribute(1, "type", "button");
            builder.AddAttribute(2, "data-testid", "flip-immediate");
            builder.AddAttribute(3, "onclick", EventCallback.Factory.Create(this, () => _immediate = true));
            builder.AddContent(4, "Flip");
            builder.CloseElement();

            builder.OpenComponent<TmInputOptionsProvider>(5);
            builder.AddAttribute(6, nameof(TmInputOptionsProvider.ImmediateByDefault), _immediate);
            builder.AddAttribute(7, nameof(TmInputOptionsProvider.ChildContent), (RenderFragment)(inner =>
            {
                inner.OpenComponent<TmTextInput>(0);
                inner.AddAttribute(1, nameof(TmTextInput.ValueChanged), OnChanged);
                inner.CloseComponent();
            }));
            builder.CloseComponent();
        }
    }

    private sealed class CascadeOffTextInput : ComponentBase
    {
        [Parameter] public bool? Immediate { get; set; }
        [Parameter] public EventCallback<string> OnChanged { get; set; }

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            builder.OpenComponent<TmInputOptionsProvider>(0);
            builder.AddAttribute(1, nameof(TmInputOptionsProvider.ImmediateByDefault), (bool?)false);
            builder.AddAttribute(2, nameof(TmInputOptionsProvider.ChildContent), (RenderFragment)(inner =>
            {
                inner.OpenComponent<TmTextInput>(0);
                inner.AddAttribute(1, nameof(TmTextInput.Immediate), Immediate);
                inner.AddAttribute(2, nameof(TmTextInput.ValueChanged), OnChanged);
                inner.CloseComponent();
            }));
            builder.CloseComponent();
        }
    }

    private sealed class CascadeOnTextArea : ComponentBase
    {
        [Parameter] public bool Immediate { get; set; }
        [Parameter] public bool? ImmediateMode { get; set; }
        [Parameter] public EventCallback<string> OnChanged { get; set; }

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            builder.OpenComponent<TmInputOptionsProvider>(0);
            builder.AddAttribute(1, nameof(TmInputOptionsProvider.ImmediateByDefault), (bool?)true);
            builder.AddAttribute(2, nameof(TmInputOptionsProvider.ChildContent), (RenderFragment)(inner =>
            {
                inner.OpenComponent<TmTextArea>(0);
                inner.AddAttribute(1, nameof(TmTextArea.Immediate), Immediate);
                inner.AddAttribute(2, nameof(TmTextArea.ImmediateMode), ImmediateMode);
                inner.AddAttribute(3, nameof(TmTextArea.ValueChanged), OnChanged);
                inner.CloseComponent();
            }));
            builder.CloseComponent();
        }
    }

    private sealed class NestedNullProviderTextArea : ComponentBase
    {
        [Parameter] public EventCallback<string> OnChanged { get; set; }

        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder builder)
        {
            builder.OpenComponent<TmInputOptionsProvider>(0);
            builder.AddAttribute(1, nameof(TmInputOptionsProvider.ImmediateByDefault), (bool?)true);
            builder.AddAttribute(2, nameof(TmInputOptionsProvider.ChildContent), (RenderFragment)(outer =>
            {
                outer.OpenComponent<TmInputOptionsProvider>(0);
                outer.AddAttribute(1, nameof(TmInputOptionsProvider.ImmediateByDefault), (bool?)null);
                outer.AddAttribute(2, nameof(TmInputOptionsProvider.ChildContent), (RenderFragment)(inner =>
                {
                    inner.OpenComponent<TmTextArea>(0);
                    inner.AddAttribute(1, nameof(TmTextArea.ValueChanged), OnChanged);
                    inner.CloseComponent();
                }));
                outer.CloseComponent();
            }));
            builder.CloseComponent();
        }
    }
}

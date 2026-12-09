using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Tempo.Blazor.Abstractions.Shared;
using Tempo.Blazor.Components.Files;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Files;

/// <summary>
/// TmAttachmentManager host contract (2.18): row identity and accessible names, provider failures that
/// never reach the renderer, a veto before delete, a host download hook, and dismissible failed uploads
/// whose permanent errors do not offer Resume.
/// </summary>
public class TmAttachmentManagerHardeningTests : LocalizationTestBase
{
    private static TmAttachment Attachment(string id, string fileName) => new()
    {
        Id = id,
        AssetId = id,
        EntityRef = TmEntityRef.Create("attachment-manager-entity", "e1"),
        FileName = fileName,
        ContentType = "application/pdf",
        SizeBytes = 1024,
        UploadedAt = DateTimeOffset.Now,
        CanDelete = true,
        CanDownload = true
    };

    private sealed class Provider(IReadOnlyList<TmAttachment> attachments) : ITmAttachmentProvider, ITmFileProvider
    {
        public Exception? LoadFailure { get; set; }
        public Exception? RemoveFailure { get; set; }
        public Exception? ResolveFailure { get; set; }
        public Exception? AddFailure { get; set; }
        public TmFileUploadResult? UploadResult { get; set; }
        public Exception? UploadFailure { get; set; }
        public int RemoveCalls { get; private set; }
        public int ResolveCalls { get; private set; }

        TmAttachmentProviderCapabilities ITmCapabilityProvider<TmAttachmentProviderCapabilities>.Capabilities
            => TmAttachmentProviderCapabilities.Read | TmAttachmentProviderCapabilities.Add | TmAttachmentProviderCapabilities.Remove;
        TmFileProviderCapabilities ITmCapabilityProvider<TmFileProviderCapabilities>.Capabilities
            => TmFileProviderCapabilities.Upload | TmFileProviderCapabilities.Resolve | TmFileProviderCapabilities.Delete;
        TmAttachmentProviderCapabilities ITmAttachmentProvider.Capabilities
            => TmAttachmentProviderCapabilities.Read | TmAttachmentProviderCapabilities.Add | TmAttachmentProviderCapabilities.Remove;
        TmFileProviderCapabilities ITmFileProvider.Capabilities
            => TmFileProviderCapabilities.Upload | TmFileProviderCapabilities.Resolve | TmFileProviderCapabilities.Delete;

        public Task<IReadOnlyList<TmAttachment>> GetForEntityAsync(TmEntityRef entityRef, CancellationToken cancellationToken = default)
            => LoadFailure is null ? Task.FromResult(attachments) : Task.FromException<IReadOnlyList<TmAttachment>>(LoadFailure);

        public Task<TmAttachment> AddAsync(TmAttachment attachment, CancellationToken cancellationToken = default)
            => AddFailure is null ? Task.FromResult(attachment) : Task.FromException<TmAttachment>(AddFailure);

        public Task RemoveAsync(TmEntityRef entityRef, string attachmentId, CancellationToken cancellationToken = default)
        {
            RemoveCalls++;
            return RemoveFailure is null ? Task.CompletedTask : Task.FromException(RemoveFailure);
        }

        public Task<TmFileUploadResult> UploadAsync(TmFileUploadRequest request, Stream content, CancellationToken cancellationToken = default)
        {
            if (UploadFailure is not null) return Task.FromException<TmFileUploadResult>(UploadFailure);
            return Task.FromResult(UploadResult ?? new TmFileUploadResult
            {
                Success = true, IsComplete = true, AssetId = "new", FileName = request.FileName,
                ContentType = request.ContentType, SizeBytes = request.SizeBytes
            });
        }

        public Task<TmFileResolveResult> ResolveAsync(TmFileResolveRequest request, CancellationToken cancellationToken = default)
        {
            ResolveCalls++;
            return ResolveFailure is null
                ? Task.FromResult(new TmFileResolveResult { Success = true, AssetId = request.AssetId, Url = "https://x/y" })
                : Task.FromException<TmFileResolveResult>(ResolveFailure);
        }

        public Task DeleteAsync(string assetId, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private IRenderedComponent<TmAttachmentManager> RenderManager(
        Provider provider, Action<ComponentParameterCollectionBuilder<TmAttachmentManager>>? extra = null)
        => Render<TmAttachmentManager>(p =>
        {
            p.Add(c => c.AttachmentProvider, provider);
            p.Add(c => c.FileProvider, provider);
            p.Add(c => c.EntityId, "e1");
            extra?.Invoke(p);
        });

    private static void Upload(IRenderedComponent<TmAttachmentManager> cut)
    {
        cut.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("x", "a.txt"));
        cut.WaitForAssertion(() => cut.Find("[data-testid='upload-item']").GetAttribute("data-state")
            .Should().BeOneOf("failed", "completed", "cancelled"));
    }

    // ── Identity and accessible names (#12) ──────────────────────

    [Fact]
    public void Row_CarriesTheAttachmentIdentity()
    {
        var cut = RenderManager(new Provider([Attachment("a-1", "one.pdf"), Attachment("a-2", "two.pdf")]));

        cut.FindAll(".tm-attachment-item").Select(r => r.GetAttribute("data-attachment-id"))
            .Should().Equal("a-1", "a-2");
    }

    [Fact]
    public void RowActions_NameTheFileInTheirAccessibleName()
    {
        var cut = RenderManager(new Provider([Attachment("a-1", "one.pdf"), Attachment("a-2", "two.pdf")]));

        cut.FindAll(".tm-attachment-delete").Select(b => b.GetAttribute("aria-label"))
            .Should().Equal("Delete one.pdf", "Delete two.pdf");
        cut.FindAll(".tm-attachment-download").Select(b => b.GetAttribute("aria-label"))
            .Should().Equal("Download one.pdf", "Download two.pdf");
    }

    // ── Provider failures never reach the renderer (#7) ──────────

    [Fact]
    public async Task LoadFailure_KeepsTheManagerAlive_ShowsALocalizedAlert_AndReports()
    {
        Exception? reported = null;
        var provider = new Provider([]) { LoadFailure = new HttpRequestException("secret technical text") };

        var cut = RenderManager(provider, p => p.Add(c => c.OnError,
            EventCallback.Factory.Create<Exception>(this, e => reported = e)));
        await cut.InvokeAsync(() => { });

        var alert = cut.Find("[data-testid='attachment-load-error']");
        alert.GetAttribute("role").Should().Be("alert");
        alert.TextContent.Should().Contain("could not be loaded").And.NotContain("secret technical text");
        reported.Should().BeOfType<HttpRequestException>();
    }

    [Fact]
    public async Task LoadFailure_AfterAGoodLoad_KeepsTheLastGoodList()
    {
        var provider = new Provider([Attachment("a-1", "one.pdf")]);
        var cut = RenderManager(provider);

        provider.LoadFailure = new InvalidOperationException("boom");
        cut.Render(p => p.Add(c => c.EntityId, "e2"));
        await cut.InvokeAsync(() => { });

        cut.FindAll(".tm-attachment-item").Should().HaveCount(1);
        cut.FindAll("[data-testid='attachment-load-error']").Should().HaveCount(1);
    }

    [Fact]
    public async Task LoadFailure_ClearsAfterASuccessfulReload()
    {
        var provider = new Provider([Attachment("a-1", "one.pdf")]) { LoadFailure = new InvalidOperationException("boom") };
        var cut = RenderManager(provider);
        await cut.InvokeAsync(() => { });
        cut.FindAll("[data-testid='attachment-load-error']").Should().HaveCount(1);

        provider.LoadFailure = null;
        cut.Render(p => p.Add(c => c.EntityId, "e2"));
        await cut.InvokeAsync(() => { });

        cut.FindAll("[data-testid='attachment-load-error']").Should().BeEmpty();
        cut.FindAll(".tm-attachment-item").Should().HaveCount(1);
    }

    [Fact]
    public async Task DeleteFailure_KeepsTheRow_DoesNotRaiseDeleted_AndShowsANamedAlert()
    {
        var deleted = new List<TmAttachment>();
        Exception? reported = null;
        var provider = new Provider([Attachment("a-1", "one.pdf")]) { RemoveFailure = new HttpRequestException("500") };
        var cut = RenderManager(provider, p => p
            .Add(c => c.OnDeleted, EventCallback.Factory.Create<TmAttachment>(this, a => deleted.Add(a)))
            .Add(c => c.OnError, EventCallback.Factory.Create<Exception>(this, e => reported = e)));

        await cut.Find(".tm-attachment-delete").ClickAsync(new());

        cut.FindAll(".tm-attachment-item").Should().HaveCount(1);
        deleted.Should().BeEmpty();
        cut.Find("[data-testid='attachment-action-error']").TextContent.Should().Contain("one.pdf").And.Contain("could not be deleted");
        reported.Should().BeOfType<HttpRequestException>();
    }

    [Fact]
    public async Task ActionError_ClearsOnTheNextSuccessfulAction()
    {
        var provider = new Provider([Attachment("a-1", "one.pdf")]) { RemoveFailure = new HttpRequestException("500") };
        var cut = RenderManager(provider);
        await cut.Find(".tm-attachment-delete").ClickAsync(new());
        cut.FindAll("[data-testid='attachment-action-error']").Should().HaveCount(1);

        provider.RemoveFailure = null;
        await cut.Find(".tm-attachment-delete").ClickAsync(new());

        cut.FindAll("[data-testid='attachment-action-error']").Should().BeEmpty();
        cut.FindAll(".tm-attachment-item").Should().BeEmpty();
    }

    [Fact]
    public async Task DownloadFailure_IsCaught_AndNamedInTheAlert()
    {
        var provider = new Provider([Attachment("a-1", "one.pdf")]) { ResolveFailure = new HttpRequestException("500") };
        var cut = RenderManager(provider);

        await cut.Find(".tm-attachment-download").ClickAsync(new());

        cut.Find("[data-testid='attachment-action-error']").TextContent.Should().Contain("one.pdf").And.Contain("could not be downloaded");
    }

    [Fact]
    public async Task UploadThrowing_ShowsALocalizedMessage_NotTheExceptionText_AndReports()
    {
        Exception? reported = null;
        var provider = new Provider([]) { UploadFailure = new HttpRequestException("secret technical text") };
        var cut = RenderManager(provider, p => p.Add(c => c.OnError,
            EventCallback.Factory.Create<Exception>(this, e => reported = e)));

        Upload(cut);

        var row = cut.Find("[data-testid='upload-item']");
        row.GetAttribute("data-state").Should().Be("failed");
        row.TextContent.Should().Contain("The upload failed").And.NotContain("secret technical text");
        reported.Should().BeOfType<HttpRequestException>();
    }

    [Fact]
    public async Task AddAsyncFailing_AfterTheUpload_MarksTheRowFailed_InsteadOfEscaping()
    {
        var provider = new Provider([]) { AddFailure = new InvalidOperationException("link failed") };
        var cut = RenderManager(provider);

        Upload(cut);

        cut.Find("[data-testid='upload-item']").GetAttribute("data-state").Should().Be("failed");
        cut.FindAll(".tm-attachment-item").Should().BeEmpty();
    }

    // ── Delete veto (#8) ─────────────────────────────────────────

    [Fact]
    public async Task ConfirmDelete_ReturningFalse_VetoesTheDelete()
    {
        var deleted = new List<TmAttachment>();
        var provider = new Provider([Attachment("a-1", "one.pdf")]);
        var cut = RenderManager(provider, p => p
            .Add(c => c.ConfirmDelete, a => Task.FromResult(false))
            .Add(c => c.OnDeleted, EventCallback.Factory.Create<TmAttachment>(this, a => deleted.Add(a))));

        await cut.Find(".tm-attachment-delete").ClickAsync(new());

        provider.RemoveCalls.Should().Be(0);
        cut.FindAll(".tm-attachment-item").Should().HaveCount(1);
        deleted.Should().BeEmpty();
    }

    [Fact]
    public async Task ConfirmDelete_ReceivesTheAttachment_AndTrueLetsTheDeleteThrough()
    {
        TmAttachment? asked = null;
        var provider = new Provider([Attachment("a-1", "one.pdf")]);
        var cut = RenderManager(provider, p => p.Add(c => c.ConfirmDelete, a => { asked = a; return Task.FromResult(true); }));

        await cut.Find(".tm-attachment-delete").ClickAsync(new());

        asked!.Id.Should().Be("a-1");
        provider.RemoveCalls.Should().Be(1);
        cut.FindAll(".tm-attachment-item").Should().BeEmpty();
    }

    [Fact]
    public async Task WithoutConfirmDelete_TheDeleteBehavesAsBefore()
    {
        var provider = new Provider([Attachment("a-1", "one.pdf")]);
        var cut = RenderManager(provider);

        await cut.Find(".tm-attachment-delete").ClickAsync(new());

        provider.RemoveCalls.Should().Be(1);
        cut.FindAll(".tm-attachment-item").Should().BeEmpty();
    }

    // ── Download hook (#9) ───────────────────────────────────────

    [Fact]
    public async Task OnDownload_ReceivesTheAttachment_AndReplacesTheResolveCall()
    {
        TmAttachment? downloaded = null;
        var provider = new Provider([Attachment("a-1", "one.pdf")]);
        var cut = RenderManager(provider, p => p.Add(c => c.OnDownload,
            EventCallback.Factory.Create<TmAttachment>(this, a => downloaded = a)));

        await cut.Find(".tm-attachment-download").ClickAsync(new());

        downloaded!.Id.Should().Be("a-1");
        provider.ResolveCalls.Should().Be(0, "the host owns the download when it supplies the hook");
    }

    [Fact]
    public async Task OnDownload_ThrowingHostHandler_IsCaught()
    {
        var provider = new Provider([Attachment("a-1", "one.pdf")]);
        var cut = RenderManager(provider, p => p.Add(c => c.OnDownload,
            EventCallback.Factory.Create<TmAttachment>(this, (Func<TmAttachment, Task>)(_ => throw new InvalidOperationException("host bug")))));

        await cut.Find(".tm-attachment-download").ClickAsync(new());

        cut.Find("[data-testid='attachment-action-error']").TextContent.Should().Contain("could not be downloaded");
    }

    // ── Failed uploads (#11) ─────────────────────────────────────

    [Fact]
    public async Task FailedUpload_IsDismissible()
    {
        var provider = new Provider([]) { UploadResult = new TmFileUploadResult { Success = false, ErrorMessage = "too large" } };
        var cut = RenderManager(provider);
        Upload(cut);

        cut.Find("[data-testid='upload-item']").GetAttribute("data-state").Should().Be("failed");
        cut.Find("[data-testid='upload-dismiss']").Click();

        cut.FindAll("[data-testid='upload-item']").Should().BeEmpty();
    }

    [Fact]
    public async Task FailedUpload_Retryable_OffersResume()
    {
        var provider = new Provider([]) { UploadResult = new TmFileUploadResult { Success = false, ErrorMessage = "timeout" } };
        var cut = RenderManager(provider);
        Upload(cut);

        cut.FindAll("[data-testid='upload-resume']").Should().HaveCount(1);
    }

    [Fact]
    public async Task FailedUpload_MarkedNotRetryable_HidesResume_ButKeepsTheMessage()
    {
        var provider = new Provider([]) { UploadResult = new TmFileUploadResult { Success = false, IsRetryable = false, ErrorMessage = "too large" } };
        var cut = RenderManager(provider);
        Upload(cut);

        cut.FindAll("[data-testid='upload-resume']").Should().BeEmpty();
        cut.Find("[data-testid='upload-item']").TextContent.Should().Contain("too large");
        cut.FindAll("[data-testid='upload-dismiss']").Should().HaveCount(1);
    }

    [Fact]
    public void UploadItem_CanResume_RespectsIsRetryable()
    {
        var item = new TmUploadItem { State = TmUploadState.Failed };
        item.CanResume.Should().BeTrue();
        item.IsRetryable = false;
        item.CanResume.Should().BeFalse();
        item.State = TmUploadState.Cancelled;
        item.CanResume.Should().BeFalse("a non-retryable item stays non-retryable");
    }
}

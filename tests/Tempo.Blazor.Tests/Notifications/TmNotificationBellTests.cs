using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NSubstitute;
using Tempo.Blazor.Abstractions.Shared;
using Tempo.Blazor.Components.Notifications;
using Tempo.Blazor.Services;
using Tempo.Blazor.Tests.Localization;

namespace Tempo.Blazor.Tests.Notifications;

public class TmNotificationBellTests : LocalizationTestBase
{
    private readonly InMemoryNotificationStore _store = new();
    private readonly FakeNavManager _nav = new();

    public TmNotificationBellTests()
    {
        Services.AddSingleton<ITmNotificationService>(_store);
        Services.AddSingleton<NavigationManager>(_nav);
    }

    [Fact]
    public void Bell_FormatsTheStampThroughTheSharedFormatter_NotAPrivateEnglishCopy()
    {
        // J9: the bell carried its own "5m ago". Czech must come from ITmRelativeTimeFormatter.
        UseCzechLocalization();
        var notification = MakeNotification("alice", "Test");
        notification.CreatedAt = DateTimeOffset.UtcNow.AddMinutes(-5);
        _store.PublishAsync(notification).Wait();

        var cut = Render<TmNotificationBell>();
        cut.Find("button").Click();

        cut.Markup.Should().Contain("před 5 min");
        cut.Markup.Should().NotContain("5m ago");
    }

    [Fact]
    public void Bell_ShowsBadge_WhenUnreadNotifications()
    {
        _store.PublishAsync(MakeNotification("alice", "Test")).Wait();
        var cut = Render<TmNotificationBell>();
        cut.FindAll(".tm-notification-bell__badge").Should().HaveCount(1);
    }

    [Fact]
    public void Bell_HidesBadge_WhenNoUnread()
    {
        var cut = Render<TmNotificationBell>();
        cut.FindAll(".tm-notification-bell__badge").Should().BeEmpty();
    }

    [Fact]
    public void Bell_OpenDropdown_DoesNotOverwriteGlobalUnreadCount_WithTheFiftyItemWindow()
    {
        // BF-2.17-UPSTREAM-API §11: LoadNotificationsAsync (Take = 50) must not replace
        // GetUnreadCountAsync. A host with 80 unread would otherwise badge "50" after open.
        for (var i = 0; i < 80; i++)
            _store.PublishAsync(MakeNotification("alice", $"Unread {i}")).Wait();

        var cut = Render<TmNotificationBell>(p => p.Add(c => c.CurrentUserId, "demo"));
        cut.Find(".tm-notification-bell__badge").TextContent.Trim().Should().Be("80",
            "OnInitialized queries GetUnreadCountAsync, not the list window");

        cut.Find(".tm-notification-bell__button").Click();

        cut.Find(".tm-notification-bell__badge").TextContent.Trim().Should().Be("80",
            "opening the panel reloads the 50-item window but must keep the global unread count");
        cut.FindAll(".tm-notification-bell__item").Should().HaveCount(50);
    }

    [Fact]
    public void Bell_MarkOneRead_RequeriesGetUnreadCount_NotTheWindow()
    {
        for (var i = 0; i < 80; i++)
            _store.PublishAsync(MakeNotification("alice", $"Unread {i}")).Wait();

        var cut = Render<TmNotificationBell>(p => p.Add(c => c.CurrentUserId, "demo"));
        cut.Find(".tm-notification-bell__button").Click();
        cut.Find(".tm-notification-bell__item").Click();

        cut.Find(".tm-notification-bell__badge").TextContent.Trim().Should().Be("79",
            "mark-read re-queries GetUnreadCountAsync (79), not the remaining unread in the 50-item window (49)");
    }

    [Fact]
    public void Bell_PublishWhileOpen_KeepsGlobalUnreadCount_NotTheFiftyItemWindow()
    {
        // HEAD LoadNotificationsAsync overwrote UnreadCount with the 50-item window, including
        // the OnChanged-while-open path (count refresh then list reload). Badge must stay 81.
        for (var i = 0; i < 80; i++)
            _store.PublishAsync(MakeNotification("alice", $"Unread {i}")).Wait();

        var cut = Render<TmNotificationBell>(p => p.Add(c => c.CurrentUserId, "demo"));
        cut.Find(".tm-notification-bell__badge").TextContent.Trim().Should().Be("80");

        cut.Find(".tm-notification-bell__button").Click();
        cut.Find(".tm-notification-bell__badge").TextContent.Trim().Should().Be("80");

        _store.PublishAsync(MakeNotification("alice", "Unread 80")).Wait();

        cut.WaitForAssertion(() =>
            cut.Find(".tm-notification-bell__badge").TextContent.Trim().Should().Be("81",
                "OnChanged while the panel is open re-queries GetUnreadCountAsync; the 50-item window must not win"));
    }

    [Fact]
    public void Bell_MarkAllRead_RequeriesGetUnreadCount()
    {
        // InMemoryNotificationStore marks every item read and raises OnChanged, so HEAD still
        // badges empty from the window. A host that does not raise OnChanged and whose list
        // window (50 unread) disagrees with GetUnreadCountAsync (30) is the real contract.
        var unreadCount = 80;
        var svc = Substitute.For<ITmNotificationService>();
        svc.GetUnreadCountAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(unreadCount));
        svc.GetNotificationsAsync(Arg.Any<TmNotificationQuery>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(UnreadWindow(50)));
        svc.MarkAllAsReadAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                unreadCount = 30;
                return Task.CompletedTask;
            });

        UseNotificationService(svc);
        var cut = Render<TmNotificationBell>(p => p.Add(c => c.CurrentUserId, "demo"));
        cut.Find(".tm-notification-bell__badge").TextContent.Trim().Should().Be("80");

        cut.Find(".tm-notification-bell__button").Click();
        cut.Find(".tm-notification-bell__mark-all").Click();

        cut.Find(".tm-notification-bell__badge").TextContent.Trim().Should().Be("30",
            "mark-all re-queries GetUnreadCountAsync (30) and must not take the 50-item window; OnChanged is not raised");
    }

    [Fact]
    public void Bell_StaleUnreadCountResponse_DoesNotOverwriteANewerOne()
    {
        var call = 0;
        TaskCompletionSource<int>? older = null;
        TaskCompletionSource<int>? newer = null;
        var svc = Substitute.For<ITmNotificationService>();
        svc.GetUnreadCountAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                var n = Interlocked.Increment(ref call);
                if (n == 1)
                    return Task.FromResult(80);
                if (n == 2)
                    return older!.Task;
                return newer!.Task;
            });
        svc.GetNotificationsAsync(Arg.Any<TmNotificationQuery>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<TmNotification>>(Array.Empty<TmNotification>()));

        UseNotificationService(svc);
        var cut = Render<TmNotificationBell>(p => p.Add(c => c.CurrentUserId, "demo"));
        cut.Find(".tm-notification-bell__badge").TextContent.Trim().Should().Be("80");

        older = new TaskCompletionSource<int>();
        newer = new TaskCompletionSource<int>();
        svc.OnChanged += Raise.Event<Action>();
        svc.OnChanged += Raise.Event<Action>();

        newer.SetResult(99);
        older.SetResult(1);

        cut.WaitForAssertion(() =>
            cut.Find(".tm-notification-bell__badge").TextContent.Trim().Should().Be("99",
                "an older GetUnreadCountAsync response must not overwrite a newer one"));
    }

    [Fact]
    public void Bell_Click_OpensPanel()
    {
        _store.PublishAsync(MakeNotification("alice", "Test")).Wait();
        var cut = Render<TmNotificationBell>();
        cut.Find(".tm-notification-bell__button").Click();
        cut.FindAll(".tm-notification-bell__dropdown").Should().HaveCount(1);
    }

    [Fact]
    public void Bell_MarkAllRead_ClearsBadge()
    {
        _store.PublishAsync(MakeNotification("alice", "Test")).Wait();
        var cut = Render<TmNotificationBell>();
        cut.Find(".tm-notification-bell__button").Click();
        cut.Find(".tm-notification-bell__mark-all").Click();
        cut.FindAll(".tm-notification-bell__badge").Should().BeEmpty();
    }

    [Fact]
    public void Bell_Notification_RendersMessage()
    {
        _store.PublishAsync(MakeNotification("alice", "Deploy complete")).Wait();
        var cut = Render<TmNotificationBell>();
        cut.Find(".tm-notification-bell__button").Click();
        cut.Find(".tm-notification-bell__message").TextContent.Should().Contain("Deploy complete");
    }

    [Fact]
    public void Bell_Empty_RendersEmptyState()
    {
        var cut = Render<TmNotificationBell>();
        cut.Find(".tm-notification-bell__button").Click();
        cut.Find(".tm-notification-bell__empty").Should().NotBeNull();
    }

    [Fact]
    public void Bell_Filter_ShowsOnlyUnread()
    {
        _store.PublishAsync(MakeNotification("alice", "Unread 1")).Wait();
        _store.MarkAllAsReadAsync("demo").Wait();
        _store.PublishAsync(MakeNotification("bob", "Unread 2")).Wait();
        var cut = Render<TmNotificationBell>(p => p.Add(c => c.CurrentUserId, "demo"));
        cut.Find(".tm-notification-bell__button").Click();
        cut.Find(".tm-notification-bell__filter").Click(); // switch to only unread
        cut.FindAll(".tm-notification-bell__item").Should().HaveCount(1);
        cut.Find(".tm-notification-bell__message").TextContent.Should().Contain("Unread 2");
    }

    // ── 2.9.1: entries are native buttons — a div @onclick was a keyboard trap ─────────────────

    [Fact]
    public void Bell_Item_IsANativeButton_WithoutEmulationResidue()
    {
        _store.PublishAsync(MakeNotification("alice", "Test")).Wait();
        var cut = Render<TmNotificationBell>();
        cut.Find(".tm-notification-bell__button").Click();

        var item = cut.Find(".tm-notification-bell__item");
        item.TagName.Should().Be("BUTTON",
            "a div with @onclick is a keyboard trap — the entry must be a native button (WCAG 2.1.1)");
        item.GetAttribute("type").Should().Be("button");
        item.GetAttribute("role").Should().BeNull("role=button on a <button> is emulation residue");
        item.GetAttribute("tabindex").Should().BeNull("tabindex=0 on a <button> is emulation residue");
        item.QuerySelector("button").Should().BeNull("the entry holds no nested interactive element — a button inside a button is invalid HTML");
        item.QuerySelector("a").Should().BeNull("the entry holds no nested link — a link inside a button is invalid HTML");
    }

    [Fact]
    public void Bell_UnreadItem_AnnouncesTheStateToScreenReaders()
    {
        // m6 (review): the unread dot is aria-hidden decoration, so two entries — one read, one
        // not — were indistinguishable to a screen reader. The unread entry carries a localized
        // sr-only text alternative; the read entry carries none.
        _store.PublishAsync(MakeNotification("alice", "Unread one")).Wait();
        var read = MakeNotification("bob", "Already read");
        read.ReadAt = DateTimeOffset.UtcNow; // IsRead is computed from ReadAt
        _store.PublishAsync(read).Wait();
        UseCzechLocalization();
        var cut = Render<TmNotificationBell>();
        cut.Find(".tm-notification-bell__button").Click();

        var items = cut.FindAll(".tm-notification-bell__item");
        items.Should().HaveCount(2);
        var unread = items.Single(i => i.ClassList.Contains("tm-notification-bell__item--unread"));
        var marker = unread.QuerySelector(".tm-sr-only");
        marker.Should().NotBeNull("the unread entry needs a text alternative for its dot");
        marker!.TextContent.Trim().Should().Be("Nepřečtené oznámení",
            "the state text comes from ITmLocalizer, like every user-visible string");

        items.Single(i => !i.ClassList.Contains("tm-notification-bell__item--unread"))
            .QuerySelector(".tm-sr-only")
            .Should().BeNull("a read entry announces no unread state");
    }

    [Fact]
    public void Bell_Item_NativeActivation_MarksReadAndNavigates_ExactlyOnce()
    {
        var notification = MakeNotification("alice", "Deploy complete");
        notification.ActionUrl = "/inbox/1";
        _store.PublishAsync(notification).Wait();
        var cut = Render<TmNotificationBell>();
        cut.Find(".tm-notification-bell__button").Click();
        var item = cut.Find(".tm-notification-bell__item");

        // A native <button> must not carry emulated key handlers
        // (docs/keyboard-activation-convention.md): the missing-handler exceptions ARE the proof
        // that Enter/Space cannot double-fire — the browser delivers the click itself.
        var enterDown = () => item.KeyDown("Enter");
        enterDown.Should().Throw<MissingEventHandlerException>();
        var spaceDown = () => item.KeyDown(" ");
        spaceDown.Should().Throw<MissingEventHandlerException>();
        var spaceUp = () => item.KeyUp(" ");
        spaceUp.Should().Throw<MissingEventHandlerException>();

        item.Click();
        _store.GetUnreadCountAsync("demo").Wait();
        _store.GetUnreadCountAsync("demo").Result.Should().Be(0, "the click marks the entry read");
        _nav.Uri.Should().Contain("/inbox/1", "the entry's action navigates");
    }

    private void UseNotificationService(ITmNotificationService service)
    {
        Services.RemoveAll<ITmNotificationService>();
        Services.AddSingleton(service);
    }

    private static IReadOnlyList<TmNotification> UnreadWindow(int count)
    {
        var items = new List<TmNotification>(count);
        for (var i = 0; i < count; i++)
            items.Add(MakeNotification("alice", $"Window {i}"));
        return items;
    }

    private static TmNotification MakeNotification(string sender, string message) => new()
    {
        Type = TmNotificationTypes.Mention,
        RecipientUserId = "demo",
        Actor = new TmUserRef { Id = sender, DisplayName = sender },
        Title = message,
        CreatedAt = DateTimeOffset.UtcNow
    };

    private sealed class FakeNavManager : NavigationManager
    {
        public FakeNavManager()
        {
            Initialize("https://localhost/", "https://localhost/");
        }

        protected override void NavigateToCore(string uri, bool forceLoad)
        {
            Uri = ToAbsoluteUri(uri).ToString();
        }
    }
}

using FluentAssertions;
using Moq;
using VocalEye.Desktop.App.Services;
using VocalEye.Desktop.App.ViewModels;
using VocalEye.Desktop.Core.Approvals;
using VocalEye.Desktop.Core.Artifacts;
using VocalEye.Desktop.Core.DTOs;
using VocalEye.Desktop.Core.Interfaces;
using VocalEye.Desktop.Core.Settings;
using VocalEye.Desktop.Core.Shell;

namespace VocalEye.Desktop.UnitTests;

public class ApprovalsAndFeedbackTests
{
    // ───────────────────────── tool icons and button labels ─────────────────────────

    [Theory]
    [InlineData("file_generator", "Create file")]
    [InlineData("code_builder", "Create project")]
    [InlineData("desktop_command", "Run it")]
    [InlineData("send_email", "Send email")]
    [InlineData("anything_else", "Approve")]
    public void Approve_buttons_use_the_tools_own_words(string tool, string label) =>
        ToolDisplay.ApproveLabel(tool).Should().Be(label);

    [Fact]
    public void Every_known_tool_has_its_own_icon_and_unknown_tools_get_a_default()
    {
        var glyphs = new[] { "file_generator", "code_builder", "desktop_command", "send_email", "get_current_time" }
            .Select(ToolDisplay.Glyph).ToList();
        glyphs.Should().OnlyHaveUniqueItems();
        ToolDisplay.Glyph("mystery").Should().Be("\uE713");
    }

    [Fact]
    public void Approval_cards_expose_icon_labels_and_a_decision_key_for_the_pill()
    {
        var card = new ApprovalCardViewModel(new PendingApprovalDto { ApprovalId = "1", ToolName = "send_email", ArgumentsJson = "{}" },
            Guid.NewGuid(), ToolRisk.Destructive);

        card.ToolGlyph.Should().Be("\uE715");
        card.ApproveLabel.Should().Be("Send email");
        card.ApproveAccessibleName.Should().Be("Send email: Send an email");
        card.DenyAccessibleName.Should().Be("Deny: Send an email");
        card.DecisionKey.Should().Be("Undecided");

        card.Decision = ApprovalDecision.Denied;
        card.DecisionKey.Should().Be("Denied");
    }

    // ───────────────────────── file type icons ─────────────────────────

    [Theory]
    [InlineData("file", @"C:\Docs\report.pdf", FileCategory.Pdf, "PDF")]
    [InlineData("file", @"C:\Docs\notes.DOCX", FileCategory.Word, "DOCX")]
    [InlineData("file", @"C:\Docs\readme.md", FileCategory.Text, "MD")]
    [InlineData("file", @"C:\proj\app.py", FileCategory.Code, "PY")]
    [InlineData("file", @"C:\img\logo.png", FileCategory.Image, "PNG")]
    [InlineData("file", @"C:\data\table.csv", FileCategory.Sheet, "CSV")]
    [InlineData("file", @"C:\slides\deck.pptx", FileCategory.Slides, "PPTX")]
    [InlineData("file", @"C:\misc\archive.zip", FileCategory.Other, "ZIP")]
    [InlineData("file", @"C:\misc\README", FileCategory.Other, "File")]
    [InlineData("folder", @"C:\Docs\VocalEye\projects\todo", FileCategory.Folder, "Folder")]
    [InlineData("url", "https://example.com", FileCategory.Link, "Link")]
    public void Results_get_an_icon_category_and_label_from_what_they_are(string kind, string path, FileCategory category, string label)
    {
        var info = FileTypeInfo.For(kind, path);
        info.Category.Should().Be(category);
        info.Label.Should().Be(label);
        info.Glyph.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void Artifact_rows_carry_their_icon_tint_and_label()
    {
        var pdf = new ArtifactViewModel(new ToolArtifactDto { Kind = "file", Value = @"C:\Docs\a.pdf" }, null, _ => { });
        pdf.CategoryKey.Should().Be("Pdf");
        pdf.TypeLabel.Should().Be("PDF");

        new ArtifactViewModel(new ToolArtifactDto { Kind = "url", Value = "https://example.com" }, null, _ => { })
            .CategoryKey.Should().Be("Link");
    }

    // ───────────────────────── in-app dialogs ─────────────────────────

    [Fact]
    public async Task Confirm_and_cancel_answer_the_waiting_caller_and_close_the_dialog()
    {
        var center = new DialogCenter();

        var yes = center.ConfirmAsync("Title", "Message");
        center.IsOpen.Should().BeTrue();
        center.Current!.Title.Should().Be("Title");
        center.Current.ConfirmCommand.Execute(null);
        (await yes).Should().BeTrue();
        center.IsOpen.Should().BeFalse();

        var no = center.ConfirmAsync("Title", "Message");
        center.Current!.CancelCommand.Execute(null);
        (await no).Should().BeFalse();
        center.IsOpen.Should().BeFalse();
    }

    [Fact]
    public async Task A_second_dialog_waits_its_turn_and_a_dialog_can_only_be_answered_once()
    {
        var center = new DialogCenter();
        var first = center.ConfirmAsync(new DialogRequest("First", "a"));
        var second = center.ConfirmAsync(new DialogRequest("Second", "b", ConfirmText: "Delete", IsDestructive: true));

        center.Current!.Title.Should().Be("First");
        var firstDialog = center.Current;
        firstDialog.ConfirmCommand.Execute(null);
        firstDialog.CancelCommand.Execute(null);           // too late: ignored
        (await first).Should().BeTrue();

        center.Current!.Title.Should().Be("Second");        // now it is shown
        center.Current.IsDestructive.Should().BeTrue();
        center.Current.ConfirmText.Should().Be("Delete");
        center.Current.CancelCommand.Execute(null);
        (await second).Should().BeFalse();
        center.IsOpen.Should().BeFalse();
    }

    [Fact]
    public async Task Deleting_a_chat_asks_with_a_destructive_Delete_button()
    {
        DialogRequest? seen = null;
        var dialogs = new Mock<IRichDialogService>();
        dialogs.Setup(d => d.ConfirmAsync(It.IsAny<DialogRequest>())).Callback<DialogRequest>(r => seen = r).ReturnsAsync(true);
        var chat = new Mock<IChatService>();
        var id = Guid.NewGuid();
        chat.Setup(c => c.GetConversationsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new ConversationSummaryDto { ConversationId = id, Title = "Trip plan", UpdatedAt = DateTimeOffset.Now }]);
        chat.Setup(c => c.GetMessagesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<ConversationMessageDto>());
        chat.Setup(c => c.GetPendingApprovalsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<PendingApprovalDto>());
        var vm = new ChatViewModel(chat.Object, dialogs.Object);
        await vm.InitializeAsync();

        await vm.DeleteConversationCommand.ExecuteAsync(vm.Conversations[0]);

        seen.Should().NotBeNull();
        seen!.IsDestructive.Should().BeTrue();
        seen.ConfirmText.Should().Be("Delete");
        seen.Message.Should().Contain("Trip plan");
        chat.Verify(c => c.DeleteConversationAsync(id, It.IsAny<CancellationToken>()), Times.Once);
    }

    // ───────────────────────── toasts ─────────────────────────

    [Fact]
    public void A_toast_appears_with_its_kind_and_can_be_dismissed()
    {
        var center = new ToastCenter(_ => new TaskCompletionSource().Task, TimeSpan.FromSeconds(1)); // never expires on its own here

        center.Show("Saved.", ToastKind.Success);

        var toast = center.Items.Should().ContainSingle().Which;
        toast.Message.Should().Be("Saved.");
        toast.KindKey.Should().Be("Success");
        toast.AccessibleName.Should().Be("Success: Saved.");

        toast.DismissCommand.Execute(null);
        center.Items.Should().BeEmpty();
    }

    [Fact]
    public void Only_three_toasts_show_at_once_and_the_oldest_goes_first()
    {
        var center = new ToastCenter(_ => new TaskCompletionSource().Task, TimeSpan.FromSeconds(1));
        foreach (var n in new[] { "one", "two", "three", "four" }) center.Show(n);

        center.Items.Select(t => t.Message).Should().Equal("two", "three", "four");
    }

    [Fact]
    public void Blank_messages_are_ignored()
    {
        var center = new ToastCenter(_ => new TaskCompletionSource().Task, TimeSpan.FromSeconds(1));
        center.Show("   ");
        center.Show("");
        center.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Toasts_dismiss_themselves_and_errors_stay_longer_than_confirmations()
    {
        var lifetimes = new List<TimeSpan>();
        var center = new ToastCenter(t => { lifetimes.Add(t); return Task.CompletedTask; }, TimeSpan.FromSeconds(4));

        center.Show("fine", ToastKind.Success);
        center.Show("broken", ToastKind.Error);

        await WaitUntil(() => center.Items.Count == 0);
        lifetimes.Should().Equal(TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(4) * 1.6);
    }

    [Fact]
    public async Task A_busy_clipboard_is_a_toast_not_an_error_banner()
    {
        var toasts = new Mock<IToastService>();
        var clipboard = new Mock<IClipboardService>();
        clipboard.Setup(c => c.TrySetText(It.IsAny<string>())).Returns(false);
        var chat = new Mock<IChatService>();
        var vm = new ChatViewModel(chat.Object, Mock.Of<IDialogService>(), null, null, null, null, null, null, clipboard.Object, toasts.Object);

        await vm.CopyMessageCommand.ExecuteAsync(new ChatMessageViewModel("assistant", "text"));

        toasts.Verify(t => t.Show(It.Is<string>(m => m.Contains("clipboard")), ToastKind.Warning), Times.Once);
        vm.ErrorMessage.Should().BeNull();
    }

    // ───────────────────────── previews in Settings → General ─────────────────────────

    [Fact]
    public async Task The_preview_buttons_show_one_toast_of_each_kind_and_a_dialog_that_reports_the_choice()
    {
        var store = new Mock<ISettingsStore>();
        store.Setup(s => s.LoadAsync(It.IsAny<CancellationToken>())).ReturnsAsync(new AppSettings());
        var toasts = new Mock<IToastService>();
        var dialogs = new Mock<IRichDialogService>();
        dialogs.Setup(d => d.ConfirmAsync(It.IsAny<DialogRequest>())).ReturnsAsync(true);
        var vm = new PreferencesViewModel(store.Object, Mock.Of<IThemeService>(), Mock.Of<IShellPreferencesApplier>(), null, toasts.Object, dialogs.Object);

        vm.PreviewToastsCommand.Execute(null);
        toasts.Verify(t => t.Show(It.IsAny<string>(), ToastKind.Success), Times.Once);
        toasts.Verify(t => t.Show(It.IsAny<string>(), ToastKind.Warning), Times.Once);
        toasts.Verify(t => t.Show(It.IsAny<string>(), ToastKind.Error), Times.Once);

        await vm.PreviewDialogCommand.ExecuteAsync(null);
        toasts.Verify(t => t.Show("You chose Delete.", ToastKind.Info), Times.Once);
    }

    private static async Task WaitUntil(Func<bool> condition, int timeoutMs = 3000)
    {
        var start = Environment.TickCount64;
        while (!condition())
        {
            if (Environment.TickCount64 - start > timeoutMs) throw new TimeoutException("Condition not met.");
            await Task.Delay(10);
        }
    }
}

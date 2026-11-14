using FluentAssertions;
using Moq;
using VocalEye.Desktop.App.Services;
using VocalEye.Desktop.App.ViewModels;
using VocalEye.Desktop.Core.DTOs;
using VocalEye.Desktop.Core.Interfaces;
using Xunit;

namespace VocalEye.Desktop.UnitTests;

public class ChatViewModelShellTests
{
    private readonly Mock<IChatService> _chat = new();
    private readonly Mock<INotificationService> _notifier = new();
    private readonly Mock<IAppActivity> _activity = new();
    private ChatCompletedDto _next = new();

    public ChatViewModelShellTests()
    {
        _chat.Setup(c => c.GetConversationsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<ConversationSummaryDto>());
        _chat.Setup(c => c.StreamMessageAsync(It.IsAny<ChatRequestDto>(), It.IsAny<Action<string>>(), It.IsAny<CancellationToken>()))
             .Returns<ChatRequestDto, Action<string>, CancellationToken>((r, _, _) => Task.FromResult(new ChatCompletedDto
             {
                 ConversationId = r.ConversationId!.Value, Reply = _next.Reply, PendingApprovals = _next.PendingApprovals
             }));
    }

    private ChatViewModel Vm() => new(_chat.Object, Mock.Of<IDialogService>(), null, null, null, null, _notifier.Object, _activity.Object);

    private static PendingApprovalDto Pending(string id, string tool) => new() { ApprovalId = id, ToolName = tool, ArgumentsJson = "{}" };

    private async Task SendAsync(ChatViewModel vm)
    {
        vm.DraftMessage = "do it";
        await vm.SendMessageCommand.ExecuteAsync(null);
    }

    [Fact]
    public async Task Approval_request_while_the_window_is_out_of_sight_raises_a_notification()
    {
        _activity.SetupGet(a => a.IsForeground).Returns(false);
        _next = new ChatCompletedDto { PendingApprovals = [Pending("c1", "send_email")] };
        var vm = Vm();

        await SendAsync(vm);

        _notifier.Verify(n => n.Notify("VocalEye needs your approval", "Send an email"), Times.Once);
    }

    [Fact]
    public async Task No_notification_when_the_user_is_already_looking_at_the_window()
    {
        _activity.SetupGet(a => a.IsForeground).Returns(true);
        _next = new ChatCompletedDto { PendingApprovals = [Pending("c1", "send_email")] };
        var vm = Vm();

        await SendAsync(vm);

        _notifier.Verify(n => n.Notify(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        vm.StatusAnnouncement.Should().Be("Approval needed: Send an email"); // screen readers still hear it
    }

    [Fact]
    public async Task Several_approvals_are_summarised_in_one_notification()
    {
        _activity.SetupGet(a => a.IsForeground).Returns(false);
        _next = new ChatCompletedDto { PendingApprovals = [Pending("c1", "file_generator"), Pending("c2", "send_email")] };
        var vm = Vm();

        await SendAsync(vm);

        _notifier.Verify(n => n.Notify("VocalEye needs 2 approvals", "Create a file, Send an email"), Times.Once);
        vm.StatusAnnouncement.Should().StartWith("2 approvals needed");
    }

    [Fact]
    public async Task A_plain_reply_is_announced_but_never_notified()
    {
        _activity.SetupGet(a => a.IsForeground).Returns(false);
        _next = new ChatCompletedDto { Reply = "Hello" };
        var vm = Vm();

        await SendAsync(vm);

        vm.StatusAnnouncement.Should().Be("VocalEye replied.");
        _notifier.Verify(n => n.Notify(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task The_announcement_is_cleared_before_each_new_one_so_screen_readers_repeat_it()
    {
        _activity.SetupGet(a => a.IsForeground).Returns(true);
        _next = new ChatCompletedDto { Reply = "Hello" };
        var vm = Vm();
        var seen = new List<string>();
        vm.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(ChatViewModel.StatusAnnouncement)) seen.Add(vm.StatusAnnouncement); };

        await SendAsync(vm);
        await SendAsync(vm);

        seen.Should().Equal("VocalEye replied.", "", "VocalEye replied.");
    }

    [Fact]
    public void Focus_composer_command_asks_the_view_to_focus_the_message_box()
    {
        var vm = Vm();
        var raised = false;
        vm.FocusComposerRequested += (_, _) => raised = true;
        vm.FocusComposerCommand.Execute(null);
        raised.Should().BeTrue();
    }

    [Fact]
    public async Task Without_a_notifier_or_activity_service_nothing_breaks()
    {
        _next = new ChatCompletedDto { PendingApprovals = [Pending("c1", "send_email")] };
        var vm = new ChatViewModel(_chat.Object, Mock.Of<IDialogService>());
        await SendAsync(vm);
        vm.PendingApprovals.Should().HaveCount(1);
    }
}

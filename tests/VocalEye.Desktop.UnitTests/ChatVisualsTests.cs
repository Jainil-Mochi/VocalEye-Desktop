using FluentAssertions;
using Moq;
using VocalEye.Desktop.App.Controls;
using VocalEye.Desktop.App.Services;
using VocalEye.Desktop.App.ViewModels;
using VocalEye.Desktop.Core.Approvals;
using VocalEye.Desktop.Core.DTOs;
using VocalEye.Desktop.Core.Interfaces;

namespace VocalEye.Desktop.UnitTests;

public class ChatVisualsTests
{
    // ───────────────────────── message flags (typing dots, caret, hover actions) ─────────────────────────

    [Fact]
    public void A_reply_goes_thinking_then_caret_then_actions()
    {
        var m = new ChatMessageViewModel("assistant", string.Empty) { IsStreaming = true };
        (m.ShowThinking, m.ShowCaret, m.ShowActions).Should().Be((true, false, false));   // dots while nothing has arrived

        m.AppendText("Hello");
        (m.ShowThinking, m.ShowCaret, m.ShowActions).Should().Be((false, true, false));   // text streaming: blinking caret

        m.IsStreaming = false;
        (m.ShowThinking, m.ShowCaret, m.ShowActions).Should().Be((false, false, true));   // done: Copy appears on hover
    }

    [Fact]
    public void User_messages_never_show_assistant_loaders_or_actions()
    {
        var m = new ChatMessageViewModel("user", "hi") { IsStreaming = true };
        (m.ShowThinking, m.ShowCaret, m.ShowActions).Should().Be((false, false, false));
    }

    [Fact]
    public void Tool_results_or_approval_cards_replace_the_thinking_dots()
    {
        var withResult = new ChatMessageViewModel("assistant", string.Empty) { IsStreaming = true };
        withResult.ToolResults.Add(new ToolResultViewModel(new ToolCallDto { Name = "file_generator", Success = true }, null, _ => { }));
        withResult.ShowThinking.Should().BeFalse();

        var withApproval = new ChatMessageViewModel("assistant", string.Empty) { IsStreaming = true };
        withApproval.Approvals.Add(new ApprovalCardViewModel(new PendingApprovalDto { ApprovalId = "1", ToolName = "send_email" }, Guid.NewGuid(), ToolRisk.Destructive));
        withApproval.ShowThinking.Should().BeFalse();
    }

    [Fact]
    public void Changing_text_or_streaming_raises_the_flag_notifications_the_view_binds_to()
    {
        var m = new ChatMessageViewModel("assistant", string.Empty) { IsStreaming = true };
        var raised = new HashSet<string?>();
        m.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        m.AppendText("x");
        m.IsStreaming = false;

        raised.Should().Contain([nameof(ChatMessageViewModel.ShowThinking), nameof(ChatMessageViewModel.ShowCaret), nameof(ChatMessageViewModel.ShowActions)]);
    }

    [Fact]
    public void Screen_readers_hear_who_spoke_and_the_start_of_the_text()
    {
        new ChatMessageViewModel("user", "Make a PDF").AccessibleName.Should().Be("You: Make a PDF");
        new ChatMessageViewModel("assistant", "Done.").AccessibleName.Should().Be("VocalEye: Done.");
        new ChatMessageViewModel("assistant", string.Empty) { IsStreaming = true }.AccessibleName.Should().Be("VocalEye: replying");

        var long160 = new string('a', 400);
        new ChatMessageViewModel("assistant", long160).AccessibleName.Should().HaveLength("VocalEye: ".Length + 161); // 160 chars + "…"
    }

    // ───────────────────────── code block labels ─────────────────────────

    [Theory]
    [InlineData("csharp", "C#")]
    [InlineData("CS", "C#")]
    [InlineData("js", "JavaScript")]
    [InlineData("python title=\"x\"", "Python")]
    [InlineData("powershell", "PowerShell")]
    [InlineData("json", "JSON")]
    [InlineData("go", "GO")]
    [InlineData("rust", "Rust")]
    [InlineData("", "Code")]
    [InlineData(null, "Code")]
    [InlineData("   ", "Code")]
    public void Code_block_headers_show_a_friendly_language_name(string? info, string expected) =>
        CodeFence.LabelFor(info).Should().Be(expected);

    // ───────────────────────── chat view model: send/stop, copy, skeletons ─────────────────────────

    private readonly Mock<IChatService> _chat = new();
    private readonly Mock<IClipboardService> _clipboard = new();

    public ChatVisualsTests()
    {
        _chat.Setup(c => c.GetConversationsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<ConversationSummaryDto>());
        _chat.Setup(c => c.GetMessagesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<ConversationMessageDto>());
        _chat.Setup(c => c.GetPendingApprovalsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<PendingApprovalDto>());
        _clipboard.Setup(c => c.TrySetText(It.IsAny<string>())).Returns(true);
    }

    private ChatViewModel Vm() => new(_chat.Object, Mock.Of<IDialogService>(), null, null, null, null, null, null, _clipboard.Object);

    [Fact]
    public async Task The_round_button_sends_when_idle_and_stops_while_a_reply_streams()
    {
        var started = new TaskCompletionSource();
        _chat.Setup(c => c.StreamMessageAsync(It.IsAny<ChatRequestDto>(), It.IsAny<Action<string>>(), It.IsAny<CancellationToken>()))
             .Returns<ChatRequestDto, Action<string>, CancellationToken>(async (_, _, ct) =>
             {
                 started.SetResult();
                 await Task.Delay(Timeout.Infinite, ct);
                 return new ChatCompletedDto();
             });
        var vm = Vm();

        vm.SendOrStopCommand.CanExecute(null).Should().BeFalse();    // nothing typed: faded out
        vm.DraftMessage = "hello";
        vm.SendOrStopCommand.CanExecute(null).Should().BeTrue();

        var run = vm.SendOrStopCommand.ExecuteAsync(null);           // Send
        await started.Task;
        vm.IsStreaming.Should().BeTrue();
        vm.SendOrStopCommand.CanExecute(null).Should().BeTrue();     // now it is Stop, and it stays pressable

        vm.SendOrStopCommand.Execute(null);                          // Stop
        await run;

        vm.IsStreaming.Should().BeFalse();
        vm.ErrorMessage.Should().BeNull();
    }

    [Fact]
    public async Task Copy_puts_the_reply_on_the_clipboard_and_shows_a_check_for_a_moment()
    {
        var vm = Vm();
        vm.CopyFeedbackDuration = TimeSpan.FromMilliseconds(20);
        var message = new ChatMessageViewModel("assistant", "Here is the answer.");
        var states = new List<bool>();
        message.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(ChatMessageViewModel.IsCopied)) states.Add(message.IsCopied); };

        await vm.CopyMessageCommand.ExecuteAsync(message);

        _clipboard.Verify(c => c.TrySetText("Here is the answer."), Times.Once);
        states.Should().Equal(true, false);
        vm.ErrorMessage.Should().BeNull();
    }

    [Fact]
    public async Task A_busy_clipboard_shows_a_message_instead_of_pretending_it_worked()
    {
        _clipboard.Setup(c => c.TrySetText(It.IsAny<string>())).Returns(false);
        var vm = Vm();
        var message = new ChatMessageViewModel("assistant", "text");

        await vm.CopyMessageCommand.ExecuteAsync(message);

        message.IsCopied.Should().BeFalse();
        vm.ErrorMessage.Should().Contain("clipboard");
    }

    [Fact]
    public async Task Placeholder_rows_show_while_the_list_loads_and_disappear_when_it_is_done()
    {
        var gate = new TaskCompletionSource<IReadOnlyList<ConversationSummaryDto>>();
        _chat.Setup(c => c.GetConversationsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).Returns(gate.Task);
        var vm = Vm();

        var init = vm.InitializeAsync();
        vm.IsBusy.Should().BeTrue();
        vm.ShowListSkeleton.Should().BeTrue();
        vm.ShowMessageSkeleton.Should().BeTrue();
        vm.ShowWelcome.Should().BeFalse();               // the welcome screen waits for the load

        gate.SetResult(Array.Empty<ConversationSummaryDto>());
        await init;

        vm.ShowListSkeleton.Should().BeFalse();
        vm.ShowMessageSkeleton.Should().BeFalse();
        vm.ShowWelcome.Should().BeTrue();
    }

    [Fact]
    public async Task Live_messages_animate_in_but_messages_loaded_from_history_do_not()
    {
        var id = Guid.NewGuid();
        _chat.Setup(c => c.GetConversationsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
             .ReturnsAsync([new ConversationSummaryDto { ConversationId = id, Title = "t", UpdatedAt = DateTimeOffset.UtcNow }]);
        _chat.Setup(c => c.GetMessagesAsync(id, It.IsAny<CancellationToken>()))
             .ReturnsAsync([new ConversationMessageDto { Sequence = 1, Role = "user", Text = "old question" }]);
        _chat.Setup(c => c.StreamMessageAsync(It.IsAny<ChatRequestDto>(), It.IsAny<Action<string>>(), It.IsAny<CancellationToken>()))
             .Returns<ChatRequestDto, Action<string>, CancellationToken>((r, _, _) =>
                 Task.FromResult(new ChatCompletedDto { ConversationId = r.ConversationId!.Value, Reply = "new answer" }));
        var vm = Vm();
        await vm.InitializeAsync();

        vm.SelectedConversation = vm.Conversations[0];
        await WaitUntil(() => vm.Messages.Count == 1);
        vm.Messages[0].AnimateIn.Should().BeFalse();

        vm.DraftMessage = "new question";
        await vm.SendMessageCommand.ExecuteAsync(null);

        vm.Messages.Skip(1).Should().OnlyContain(m => m.AnimateIn == MotionSettings.AnimationsEnabled);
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

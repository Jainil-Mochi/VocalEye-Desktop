using System.Net;
using FluentAssertions;
using Moq;
using VocalEye.Desktop.App.Services;
using VocalEye.Desktop.App.ViewModels;
using VocalEye.Desktop.Core.DTOs;
using VocalEye.Desktop.Core.Exceptions;
using VocalEye.Desktop.Core.Interfaces;
using VocalEye.Desktop.Core.Settings;
using Xunit;

namespace VocalEye.Desktop.UnitTests;

public class ChatViewModelModelTests
{
    private readonly Mock<IChatService> _chat = new();
    private readonly Mock<IDialogService> _dialogs = new();
    private readonly Mock<IModelCatalogService> _models = new();
    private readonly Mock<ISettingsStore> _store = new();
    private readonly AppSettings _saved = new();
    private readonly List<ChatRequestDto> _requests = [];

    private static readonly ModelInfoDto Groq = new() { Provider = "groq", Model = "llama-3.3-70b", DisplayName = "Llama 3.3 70B", SupportsTools = true, IsDefault = true };
    private static readonly ModelInfoDto Gemini = new() { Provider = "gemini", Model = "gemini-2.0-flash", DisplayName = "Gemini 2.0 Flash", SupportsTools = true };

    public ChatViewModelModelTests()
    {
        _chat.Setup(c => c.GetConversationsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<ConversationSummaryDto>());
        _chat.Setup(c => c.GetMessagesAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<ConversationMessageDto>());
        _chat.Setup(c => c.GetPendingApprovalsAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<PendingApprovalDto>());
        _chat.Setup(c => c.StreamMessageAsync(It.IsAny<ChatRequestDto>(), It.IsAny<Action<string>>(), It.IsAny<CancellationToken>()))
             .Returns<ChatRequestDto, Action<string>, CancellationToken>((r, _, _) =>
             {
                 _requests.Add(r);
                 return Task.FromResult(new ChatCompletedDto { ConversationId = r.ConversationId!.Value, Reply = "ok" });
             });
        _models.Setup(m => m.GetModelsAsync(It.IsAny<CancellationToken>())).ReturnsAsync([Groq, Gemini]);
        _store.Setup(s => s.LoadAsync(It.IsAny<CancellationToken>())).ReturnsAsync(_saved);
        _store.Setup(s => s.SaveAsync(It.IsAny<AppSettings>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
    }

    private ChatViewModel Vm() => new(_chat.Object, _dialogs.Object, null, null, _models.Object, _store.Object);

    [Fact]
    public async Task Models_load_and_the_backend_default_is_selected()
    {
        var vm = Vm();
        await vm.InitializeAsync();

        vm.AvailableModels.Should().HaveCount(2);
        vm.SelectedModel!.Key.Should().Be("groq/llama-3.3-70b");
        vm.NeedsSetup.Should().BeFalse();
    }

    [Fact]
    public async Task Empty_model_list_means_first_run_setup()
    {
        _models.Setup(m => m.GetModelsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<ModelInfoDto>());
        var vm = Vm();
        await vm.InitializeAsync();

        vm.NeedsSetup.Should().BeTrue();
        vm.SelectedModel.Should().BeNull();
    }

    [Fact]
    public async Task The_selected_model_rides_along_with_every_message()
    {
        var vm = Vm();
        await vm.InitializeAsync();
        vm.SelectedModel = vm.AvailableModels.First(m => m.Provider == "gemini");

        vm.DraftMessage = "hi";
        await vm.SendMessageCommand.ExecuteAsync(null);

        _requests.Single().Model.Should().BeEquivalentTo(new ModelSelectionDto { Provider = "gemini", Model = "gemini-2.0-flash" });
    }

    [Fact]
    public async Task Picking_a_model_for_a_chat_is_remembered_and_saved_without_dropping_other_settings()
    {
        _saved.OutputDirectory = @"D:\Out";
        var vm = Vm();
        await vm.InitializeAsync();
        vm.NewChatCommand.Execute(null);
        var id = vm.SelectedConversation!.Id.ToString();

        vm.SelectedModel = vm.AvailableModels.First(m => m.Provider == "gemini");
        await WaitUntil(() => _saved.ConversationModels.ContainsKey(id));

        _saved.ConversationModels[id].Should().Be("gemini/gemini-2.0-flash");
        _saved.OutputDirectory.Should().Be(@"D:\Out");
    }

    [Fact]
    public async Task Reopening_a_chat_restores_the_model_it_used()
    {
        var chatId = Guid.NewGuid();
        _saved.ConversationModels[chatId.ToString()] = "gemini/gemini-2.0-flash";
        _chat.Setup(c => c.GetConversationsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
             .ReturnsAsync([new ConversationSummaryDto { ConversationId = chatId, Title = "t", UpdatedAt = DateTimeOffset.UtcNow }]);
        var vm = Vm();
        await vm.InitializeAsync();
        vm.SelectedModel!.Key.Should().Be("groq/llama-3.3-70b");

        vm.SelectedConversation = vm.Conversations[0];
        await WaitUntil(() => vm.SelectedModel!.Provider == "gemini");

        vm.SelectedModel!.Key.Should().Be("gemini/gemini-2.0-flash");
    }

    [Fact]
    public async Task Without_a_stored_choice_the_backend_reported_model_is_used()
    {
        var chatId = Guid.NewGuid();
        _chat.Setup(c => c.GetConversationsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
             .ReturnsAsync([new ConversationSummaryDto { ConversationId = chatId, Title = "t", Model = "gemini/gemini-2.0-flash", UpdatedAt = DateTimeOffset.UtcNow }]);
        var vm = Vm();
        await vm.InitializeAsync();

        vm.SelectedConversation = vm.Conversations[0];
        await WaitUntil(() => vm.SelectedModel!.Provider == "gemini");
    }

    [Fact]
    public async Task Reloading_models_keeps_the_selection_when_it_still_exists()
    {
        var vm = Vm();
        await vm.InitializeAsync();
        vm.SelectedModel = vm.AvailableModels.First(m => m.Provider == "gemini");

        await vm.ReloadModelsAsync();

        vm.SelectedModel!.Key.Should().Be("gemini/gemini-2.0-flash");
    }

    [Fact]
    public async Task Model_failure_offers_switch_model_and_the_command_asks_the_view_to_open_the_picker()
    {
        _chat.Setup(c => c.StreamMessageAsync(It.IsAny<ChatRequestDto>(), It.IsAny<Action<string>>(), It.IsAny<CancellationToken>()))
             .ThrowsAsync(new ChatApiException(ChatApiErrorKind.Http, "Model call failed", "busy", HttpStatusCode.BadGateway));
        var vm = Vm();
        await vm.InitializeAsync();
        vm.DraftMessage = "hi";
        await vm.SendMessageCommand.ExecuteAsync(null);

        vm.ShowSwitchModel.Should().BeTrue();
        vm.CanRetry.Should().BeTrue();

        var opened = false;
        vm.FocusModelPickerRequested += (_, _) => opened = true;
        vm.SwitchModelCommand.Execute(null);

        opened.Should().BeTrue();
        vm.ShowSwitchModel.Should().BeFalse();
    }

    [Fact]
    public async Task No_models_configured_error_sends_the_user_to_setup_instead_of_retry()
    {
        _chat.Setup(c => c.StreamMessageAsync(It.IsAny<ChatRequestDto>(), It.IsAny<Action<string>>(), It.IsAny<CancellationToken>()))
             .ThrowsAsync(new ChatApiException(ChatApiErrorKind.Http, "Invalid request", "No AI models are configured.", HttpStatusCode.BadRequest));
        var vm = Vm();
        await vm.InitializeAsync();
        vm.DraftMessage = "hi";
        await vm.SendMessageCommand.ExecuteAsync(null);

        vm.NeedsSetup.Should().BeTrue();
        vm.CanRetry.Should().BeFalse();
        vm.ErrorMessage.Should().Contain("Settings");
    }

    [Fact]
    public async Task Open_settings_raises_the_event_and_is_blocked_while_a_reply_streams()
    {
        var vm = Vm();
        var raised = false;
        vm.OpenSettingsRequested += (_, _) => raised = true;
        vm.OpenSettingsCommand.Execute(null);
        raised.Should().BeTrue();

        var started = new TaskCompletionSource();
        _chat.Setup(c => c.StreamMessageAsync(It.IsAny<ChatRequestDto>(), It.IsAny<Action<string>>(), It.IsAny<CancellationToken>()))
             .Returns<ChatRequestDto, Action<string>, CancellationToken>(async (_, _, ct) => { started.SetResult(); await Task.Delay(Timeout.Infinite, ct); return new ChatCompletedDto(); });
        vm.DraftMessage = "hi";
        var send = vm.SendMessageCommand.ExecuteAsync(null);
        await started.Task;

        vm.OpenSettingsCommand.CanExecute(null).Should().BeFalse();
        vm.StopResponseCommand.Execute(null);
        await send;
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

using FluentAssertions;
using Moq;
using VocalEye.Desktop.App.Behaviors;
using VocalEye.Desktop.App.Services;
using VocalEye.Desktop.App.ViewModels;
using VocalEye.Desktop.Core.DTOs;
using VocalEye.Desktop.Core.Interfaces;

namespace VocalEye.Desktop.UnitTests;

public class ScrollAndMotionTests
{
    // ───────────────────────── eased wheel scrolling ─────────────────────────

    [Fact]
    public void One_wheel_notch_moves_the_target_96_pixels_and_wheel_up_scrolls_up()
    {
        SmoothScrollMath.Target(200, wheelDelta: -120, maxOffset: 1000).Should().Be(296);  // wheel down
        SmoothScrollMath.Target(200, wheelDelta: 120, maxOffset: 1000).Should().Be(104);   // wheel up
        SmoothScrollMath.Target(200, wheelDelta: -240, maxOffset: 1000).Should().Be(392);  // two notches
    }

    [Fact]
    public void The_target_never_leaves_the_scrollable_range()
    {
        SmoothScrollMath.Target(10, 120, 1000).Should().Be(0);
        SmoothScrollMath.Target(950, -120, 1000).Should().Be(1000);
        SmoothScrollMath.Target(0, -120, maxOffset: 0).Should().Be(0);
        SmoothScrollMath.Target(0, -120, maxOffset: -5).Should().Be(0);
    }

    [Fact]
    public void Each_step_moves_toward_the_target_without_overshooting()
    {
        var position = 0.0;
        for (var i = 0; i < 200; i++)
        {
            var next = SmoothScrollMath.Next(position, 500, 1.0 / 60);
            next.Should().BeGreaterThanOrEqualTo(position);
            next.Should().BeLessThanOrEqualTo(500);
            position = next;
        }
        position.Should().Be(500); // it always finishes exactly on the target
    }

    [Fact]
    public void It_works_in_both_directions()
    {
        SmoothScrollMath.Next(500, 100, 1.0 / 60).Should().BeLessThan(500).And.BeGreaterThan(100);
    }

    [Fact]
    public void The_animation_takes_the_same_time_on_a_slow_screen_as_a_fast_one()
    {
        // 60 Hz vs 30 Hz: after the same wall-clock time the position is (almost) the same.
        double Run(double dt, double seconds)
        {
            var p = 0.0;
            for (var t = 0.0; t < seconds - 1e-9; t += dt) p = SmoothScrollMath.Next(p, 1000, dt);
            return p;
        }

        Run(1.0 / 60, 0.2).Should().BeApproximately(Run(1.0 / 30, 0.2), 8);
    }

    [Fact]
    public void It_settles_within_about_half_a_second()
    {
        var position = 0.0;
        var steps = 0;
        while (position != 400 && steps < 600) { position = SmoothScrollMath.Next(position, 400, 1.0 / 60); steps++; }
        steps.Should().BeLessThan(40); // < ~0.67 s at 60 fps
    }

    [Fact]
    public void A_zero_or_negative_time_step_changes_nothing()
    {
        SmoothScrollMath.Next(123, 500, 0).Should().Be(123);
        SmoothScrollMath.Next(123, 500, -1).Should().Be(123);
    }

    // ───────────────────────── sidebar day groups ─────────────────────────

    private static DateTimeOffset Local(int y, int m, int d, int h = 10) => new(new DateTime(y, m, d, h, 0, 0, DateTimeKind.Local));

    [Theory]
    [InlineData(20, 9, "Today")]       // earlier the same day
    [InlineData(19, 23, "Yesterday")]  // late yesterday: still yesterday
    [InlineData(18, 8, "Previous 7 days")]
    [InlineData(13, 8, "Previous 7 days")]   // exactly 7 days back
    [InlineData(12, 8, "Older")]
    [InlineData(1, 8, "Older")]
    public void Chats_are_grouped_by_calendar_day(int day, int hour, string expected)
    {
        var now = Local(2026, 11, 20, 12);
        ConversationSummaryViewModel.GroupNameFor(Local(2026, 11, day, hour), now).Should().Be(expected);
    }

    [Fact]
    public void A_timestamp_slightly_in_the_future_counts_as_today()
    {
        ConversationSummaryViewModel.GroupNameFor(Local(2026, 11, 21), Local(2026, 11, 20)).Should().Be("Today");
    }

    [Fact]
    public void New_drafts_and_server_conversations_get_their_group()
    {
        ConversationSummaryViewModel.CreateDraft().GroupName.Should().Be("Today");
        new ConversationSummaryViewModel(new ConversationSummaryDto { ConversationId = Guid.NewGuid(), UpdatedAt = DateTimeOffset.Now.AddDays(-30) })
            .GroupName.Should().Be("Older");
    }

    // ───────────────────────── entrance animations that switch themselves off ─────────────────────────

    [Fact]
    public async Task A_chat_that_appears_after_the_first_load_slides_in_and_the_flag_clears_itself()
    {
        var chat = new Mock<IChatService>();
        var oldId = Guid.NewGuid();
        var newId = Guid.NewGuid();
        var batch = 0;
        IReadOnlyList<ConversationSummaryDto> NextBatch() => batch++ == 0
            ? new[] { new ConversationSummaryDto { ConversationId = oldId, Title = "old", UpdatedAt = DateTimeOffset.Now } }
            : new[]
            {
                new ConversationSummaryDto { ConversationId = oldId, Title = "old", UpdatedAt = DateTimeOffset.Now.AddMinutes(-1) },
                new ConversationSummaryDto { ConversationId = newId, Title = "new", UpdatedAt = DateTimeOffset.Now }
            };
        chat.Setup(c => c.GetConversationsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(NextBatch);
        var vm = new ChatViewModel(chat.Object, Mock.Of<IDialogService>());

        await vm.InitializeAsync();
        vm.Conversations.Should().OnlyContain(c => !c.AnimateIn);            // the first load never animates

        await vm.RefreshConversationsCommand.ExecuteAsync(null);
        var added = vm.Conversations.Single(c => c.Id == newId);
        added.AnimateIn.Should().Be(MotionSettings.AnimationsEnabled);
        vm.Conversations.Single(c => c.Id == oldId).AnimateIn.Should().BeFalse();

        await WaitUntil(() => !added.AnimateIn);                              // and it doesn't replay when the row is rebuilt
    }

    [Fact]
    public async Task Message_entrance_flags_clear_themselves_so_scrolling_back_does_not_replay_them()
    {
        var chat = new Mock<IChatService>();
        chat.Setup(c => c.GetConversationsAsync(It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<ConversationSummaryDto>());
        chat.Setup(c => c.StreamMessageAsync(It.IsAny<ChatRequestDto>(), It.IsAny<Action<string>>(), It.IsAny<CancellationToken>()))
            .Returns<ChatRequestDto, Action<string>, CancellationToken>((r, _, _) =>
                Task.FromResult(new ChatCompletedDto { ConversationId = r.ConversationId!.Value, Reply = "hi" }));
        var vm = new ChatViewModel(chat.Object, Mock.Of<IDialogService>()) { DraftMessage = "hello" };

        await vm.SendMessageCommand.ExecuteAsync(null);

        await WaitUntil(() => vm.Messages.All(m => !m.AnimateIn));
    }

    private static async Task WaitUntil(Func<bool> condition, int timeoutMs = 5000)
    {
        var start = Environment.TickCount64;
        while (!condition())
        {
            if (Environment.TickCount64 - start > timeoutMs) throw new TimeoutException("Condition not met.");
            await Task.Delay(10);
        }
    }
}

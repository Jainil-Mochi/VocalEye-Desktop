using FluentAssertions;
using VocalEye.Desktop.App.ViewModels;

namespace VocalEye.Desktop.UnitTests;

public class StartupViewModelTests
{
    private static StartupViewModel Vm(Func<TimeSpan, CancellationToken, Task>? delay = null, TimeSpan? slowAfter = null) =>
        new(delay ?? ((_, _) => Task.CompletedTask), slowAfter ?? TimeSpan.FromHours(1), minVisible: TimeSpan.Zero, successHold: TimeSpan.Zero);

    private static StartupStepState[] States(StartupViewModel vm) => vm.Steps.Select(s => s.State).ToArray();

    [Fact]
    public void Starts_visible_with_three_pending_steps_named_after_what_really_happens()
    {
        var vm = Vm();

        vm.IsVisible.Should().BeTrue();
        vm.Phase.Should().Be(StartupPhase.Starting);
        vm.Steps.Select(s => s.Title).Should().Equal("Starting the backend", "Checking it is healthy", "Loading your models and chats");
        States(vm).Should().OnlyContain(s => s == StartupStepState.Pending);
    }

    [Fact]
    public void Steps_advance_in_order_with_earlier_ones_done()
    {
        var vm = Vm();
        vm.Begin();

        vm.StepStarted(0);
        States(vm).Should().Equal(StartupStepState.Active, StartupStepState.Pending, StartupStepState.Pending);

        vm.StepStarted(1);
        States(vm).Should().Equal(StartupStepState.Done, StartupStepState.Active, StartupStepState.Pending);

        vm.StepStarted(2);
        States(vm).Should().Equal(StartupStepState.Done, StartupStepState.Done, StartupStepState.Active);
    }

    [Fact]
    public void A_failure_keeps_the_screen_marks_the_failing_step_and_explains()
    {
        var vm = Vm();
        vm.Begin();
        vm.StepStarted(1);

        vm.Fail(1, "The backend isn't answering", "Check BaseUrl.");

        vm.Phase.Should().Be(StartupPhase.Failed);
        vm.IsVisible.Should().BeTrue();
        vm.Message.Should().Be("The backend isn't answering");
        vm.Details.Should().Be("Check BaseUrl.");
        States(vm).Should().Equal(StartupStepState.Done, StartupStepState.Failed, StartupStepState.Pending);
    }

    [Fact]
    public void Retry_resets_everything()
    {
        var vm = Vm();
        vm.Begin();
        vm.Fail(0, "Failed", "details");

        vm.Begin();

        vm.Phase.Should().Be(StartupPhase.Starting);
        vm.Details.Should().BeEmpty();
        vm.IsVisible.Should().BeTrue();
        States(vm).Should().OnlyContain(s => s == StartupStepState.Pending);
    }

    [Fact]
    public async Task Success_completes_all_steps_then_hides_the_screen()
    {
        var vm = Vm();
        vm.Begin();
        vm.StepStarted(2);

        await vm.FinishAsync();

        States(vm).Should().OnlyContain(s => s == StartupStepState.Done);
        vm.Phase.Should().Be(StartupPhase.Succeeded);
        vm.IsVisible.Should().BeFalse();
    }

    [Fact]
    public async Task The_screen_stays_for_the_minimum_time_and_the_success_ripple_before_hiding()
    {
        var waits = new List<TimeSpan>();
        var vm = new StartupViewModel((t, _) => { waits.Add(t); return Task.CompletedTask; },
            slowAfter: TimeSpan.FromHours(1), minVisible: TimeSpan.FromSeconds(30), successHold: TimeSpan.FromMilliseconds(500));
        vm.Begin();
        waits.Clear(); // ignore the slow-hint timer

        await vm.FinishAsync();

        waits.Should().HaveCount(2);
        waits[0].Should().BeGreaterThan(TimeSpan.FromSeconds(29));   // never flashes: waits out the minimum
        waits[1].Should().Be(TimeSpan.FromMilliseconds(500));        // then lets the orb's ripple play
    }

    [Fact]
    public async Task A_failure_that_arrives_during_the_success_pause_keeps_the_screen()
    {
        StartupViewModel? vm = null;
        vm = new StartupViewModel((t, _) =>
        {
            if (t == TimeSpan.FromMilliseconds(500)) vm!.Fail(2, "Late failure", "boom");
            return Task.CompletedTask;
        }, slowAfter: TimeSpan.FromHours(1), minVisible: TimeSpan.Zero, successHold: TimeSpan.FromMilliseconds(500));
        vm.Begin();

        await vm.FinishAsync();

        vm.Phase.Should().Be(StartupPhase.Failed);
        vm.IsVisible.Should().BeTrue();
    }

    [Fact]
    public async Task The_slow_hint_appears_after_the_delay_and_only_while_starting()
    {
        var release = new TaskCompletionSource();
        var vm = new StartupViewModel(async (t, ct) =>
        {
            if (t == TimeSpan.FromSeconds(8)) await release.Task.WaitAsync(ct);
        }, slowAfter: TimeSpan.FromSeconds(8), minVisible: TimeSpan.Zero, successHold: TimeSpan.Zero);

        vm.Begin();
        vm.ShowSlowHint.Should().BeFalse();

        release.SetResult();
        await WaitUntil(() => vm.ShowSlowHint);

        // Once startup succeeds the hint goes away.
        await vm.FinishAsync();
        vm.ShowSlowHint.Should().BeFalse();
    }

    [Fact]
    public async Task Finishing_or_failing_cancels_the_slow_hint_timer()
    {
        var cancelled = new TaskCompletionSource();
        var vm = new StartupViewModel(async (t, ct) =>
        {
            if (t == TimeSpan.FromSeconds(8))
            {
                try { await Task.Delay(Timeout.Infinite, ct); }
                catch (OperationCanceledException) { cancelled.SetResult(); throw; }
            }
        }, slowAfter: TimeSpan.FromSeconds(8), minVisible: TimeSpan.Zero, successHold: TimeSpan.Zero);

        vm.Begin();
        vm.Fail(0, "x", "y");

        await cancelled.Task.WaitAsync(TimeSpan.FromSeconds(3));
        vm.ShowSlowHint.Should().BeFalse();
    }

    [Fact]
    public void Step_flags_match_the_state_for_the_icons()
    {
        var step = new StartupStepViewModel("x");
        step.IsPending.Should().BeTrue();

        step.State = StartupStepState.Active;
        (step.IsPending, step.IsActive, step.IsDone, step.IsFailed).Should().Be((false, true, false, false));

        step.State = StartupStepState.Done;
        step.IsDone.Should().BeTrue();

        step.State = StartupStepState.Failed;
        step.IsFailed.Should().BeTrue();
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

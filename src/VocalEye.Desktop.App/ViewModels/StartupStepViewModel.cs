using CommunityToolkit.Mvvm.ComponentModel;

namespace VocalEye.Desktop.App.ViewModels;

/// <summary>One line of the opening screen's checklist.</summary>
public partial class StartupStepViewModel : ObservableObject
{
    public StartupStepViewModel(string title) => Title = title;

    public string Title { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPending), nameof(IsActive), nameof(IsDone), nameof(IsFailed))]
    private StartupStepState _state;

    public bool IsPending => State == StartupStepState.Pending;
    public bool IsActive => State == StartupStepState.Active;
    public bool IsDone => State == StartupStepState.Done;
    public bool IsFailed => State == StartupStepState.Failed;
}

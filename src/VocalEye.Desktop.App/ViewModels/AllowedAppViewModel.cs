namespace VocalEye.Desktop.App.ViewModels;

public sealed class AllowedAppViewModel
{
    public AllowedAppViewModel(string name, string executable)
    {
        Name = name;
        Executable = executable;
    }

    public string Name { get; }
    public string Executable { get; }
}

using System.Text.RegularExpressions;
using System.Xml.Linq;
using FluentAssertions;
using Xunit;


namespace VocalEye.Desktop.UnitTests;

/// <summary>
/// Guards the XAML without a window: both palettes define the same brushes, every DynamicResource key exists, and
/// icon-only buttons and input boxes have screen-reader names. They read the .xaml files from the repository;
/// when the tests run somewhere the source tree isn't available they do nothing.
/// </summary>
public class ThemeAndAccessibilityTests
{
    private static string? AppDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "VocalEye.Desktop.App");
            if (Directory.Exists(Path.Combine(candidate, "Themes"))) return candidate;
            dir = dir.Parent;
        }
        return null;
    }

    private static HashSet<string> Keys(string file) =>
        Regex.Matches(File.ReadAllText(file), "x:Key=\"([^\"]+)\"").Select(m => m.Groups[1].Value).ToHashSet();

    [Fact]
    public void Dark_and_light_palettes_define_exactly_the_same_brushes()
    {
        var app = AppDir();
        if (app is null) return;

        Keys(Path.Combine(app, "Themes", "Palette.Dark.xaml")).Should()
            .BeEquivalentTo(Keys(Path.Combine(app, "Themes", "Palette.Light.xaml")));
    }

    [Fact]
    public void Every_dynamic_resource_used_by_the_views_exists()
    {
        var app = AppDir();
        if (app is null) return;

        var defined = Directory.GetFiles(Path.Combine(app, "Themes"), "*.xaml").SelectMany(f => Keys(f)).ToHashSet();
        var files = Directory.GetFiles(Path.Combine(app, "Views"), "*.xaml").Concat(Directory.GetFiles(Path.Combine(app, "Themes"), "*.xaml"));
        var used = files.SelectMany(f => Regex.Matches(File.ReadAllText(f), @"\{DynamicResource ([A-Za-z0-9_]+)\}").Select(m => m.Groups[1].Value)).ToHashSet();

        used.Except(defined).Should().BeEmpty();
    }

    [Fact]
    public void Palette_brushes_are_never_referenced_statically_because_that_would_freeze_the_theme()
    {
        var app = AppDir();
        if (app is null) return;

        var palette = Keys(Path.Combine(app, "Themes", "Palette.Dark.xaml"));
        var files = Directory.GetFiles(Path.Combine(app, "Views"), "*.xaml").Concat(Directory.GetFiles(Path.Combine(app, "Themes"), "*.xaml"));
        foreach (var file in files)
            foreach (Match m in Regex.Matches(File.ReadAllText(file), @"\{StaticResource ([A-Za-z0-9_]+)\}"))
                palette.Should().NotContain(m.Groups[1].Value, $"{Path.GetFileName(file)} uses a static reference to a themed brush");
    }

    [Fact]
    public void Icon_only_buttons_and_input_boxes_have_screen_reader_names()
    {
        var app = AppDir();
        if (app is null) return;

        XNamespace wpf = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        var problems = new List<string>();
        foreach (var file in Directory.GetFiles(Path.Combine(app, "Views"), "*.xaml"))
        {
            foreach (var el in XDocument.Load(file).Descendants())
            {
                var hasName = el.Attribute("AutomationProperties.Name") is not null;
                if (el.Name == wpf + "Button" && el.Attribute("Content")?.Value is { } content
                    && content.Count(char.IsLetter) < 2 && !hasName)
                    problems.Add($"{Path.GetFileName(file)}: button '{content}' has no AutomationProperties.Name");

                if ((el.Name == wpf + "TextBox" || el.Name == wpf + "PasswordBox" || el.Name == wpf + "ComboBox") && !hasName)
                    problems.Add($"{Path.GetFileName(file)}: {el.Name.LocalName} has no AutomationProperties.Name");
            }
        }
        problems.Should().BeEmpty();
    }
}

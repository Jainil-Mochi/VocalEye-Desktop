namespace VocalEye.Desktop.App.Controls;

/// <summary>Small pure helpers for fenced code blocks ("```csharp").</summary>
public static class CodeFence
{
    /// <summary>Header label for a code block: the language as written, or "Code" when none was given.</summary>
    public static string LabelFor(string? info)
    {
        var language = (info ?? string.Empty).Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        if (string.IsNullOrWhiteSpace(language)) return "Code";

        return language.ToLowerInvariant() switch
        {
            "csharp" or "cs" => "C#",
            "cpp" or "c++" => "C++",
            "js" or "javascript" => "JavaScript",
            "ts" or "typescript" => "TypeScript",
            "py" or "python" => "Python",
            "ps1" or "powershell" => "PowerShell",
            "sh" or "bash" or "shell" => "Shell",
            "json" => "JSON",
            "xml" => "XML",
            "xaml" => "XAML",
            "html" => "HTML",
            "css" => "CSS",
            "sql" => "SQL",
            "yaml" or "yml" => "YAML",
            "md" or "markdown" => "Markdown",
            _ => language.Length <= 2 ? language.ToUpperInvariant() : char.ToUpperInvariant(language[0]) + language[1..]
        };
    }
}

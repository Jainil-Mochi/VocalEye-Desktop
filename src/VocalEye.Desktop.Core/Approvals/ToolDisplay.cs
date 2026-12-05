namespace VocalEye.Desktop.Core.Approvals;

public static class ToolDisplay
{
    public static string Name(string toolName) => toolName switch
    {
        "file_generator" => "Create a file",
        "code_builder" => "Create a code project",
        "desktop_command" => "Open on this PC",
        "send_email" => "Send an email",
        "get_current_time" => "Check the time",
        _ => toolName
    };

    /// <summary>Icon for a tool (Segoe Fluent Icons / Segoe MDL2 Assets).</summary>
    public static string Glyph(string toolName) => toolName switch
    {
        "file_generator" => "\uE8A5",     // document
        "code_builder" => "\uE943",       // code
        "desktop_command" => "\uE8A7",    // open in new window
        "send_email" => "\uE715",         // mail
        "get_current_time" => "\uE121",   // clock
        _ => "\uE713"                     // gear
    };

    /// <summary>The label on the main button of an approval card, in the tool's own words.</summary>
    public static string ApproveLabel(string toolName) => toolName switch
    {
        "file_generator" => "Create file",
        "code_builder" => "Create project",
        "desktop_command" => "Run it",
        "send_email" => "Send email",
        _ => "Approve"
    };
}

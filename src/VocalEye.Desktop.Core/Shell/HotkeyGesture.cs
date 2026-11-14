namespace VocalEye.Desktop.Core.Shell;

/// <summary>A global shortcut such as "Ctrl+Alt+Space". Pure logic: parsing, display and Win32 key codes.</summary>
public sealed record HotkeyGesture(HotkeyModifiers Modifiers, string Key)
{
    public static readonly HotkeyGesture Default = new(HotkeyModifiers.Control | HotkeyModifiers.Alt, "Space");

    /// <summary>Modifier combinations offered in Settings. Every one includes Ctrl or Alt so plain typing is never captured.</summary>
    public static IReadOnlyList<string> ModifierChoices { get; } = ["Ctrl+Alt", "Ctrl+Shift", "Alt+Shift", "Ctrl+Alt+Shift"];

    public static IReadOnlyList<string> KeyChoices { get; } =
        ["Space", .. Enumerable.Range('A', 26).Select(c => ((char)c).ToString()),
                  .. Enumerable.Range(0, 10).Select(d => d.ToString()),
                  .. Enumerable.Range(1, 12).Select(n => "F" + n)];

    public bool IsValid =>
        (Modifiers & (HotkeyModifiers.Control | HotkeyModifiers.Alt)) != 0 && TryGetVirtualKey(out _);

    public override string ToString() =>
        string.Join("+", new[]
        {
            Modifiers.HasFlag(HotkeyModifiers.Control) ? "Ctrl" : null,
            Modifiers.HasFlag(HotkeyModifiers.Alt) ? "Alt" : null,
            Modifiers.HasFlag(HotkeyModifiers.Shift) ? "Shift" : null,
            Modifiers.HasFlag(HotkeyModifiers.Windows) ? "Win" : null,
            Key
        }.Where(p => p is not null));

    public static bool TryParse(string? text, out HotkeyGesture gesture)
    {
        gesture = Default;
        if (string.IsNullOrWhiteSpace(text)) return false;

        var parts = text.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2) return false;

        var modifiers = HotkeyModifiers.None;
        foreach (var part in parts[..^1])
        {
            switch (part.ToLowerInvariant())
            {
                case "ctrl" or "control": modifiers |= HotkeyModifiers.Control; break;
                case "alt": modifiers |= HotkeyModifiers.Alt; break;
                case "shift": modifiers |= HotkeyModifiers.Shift; break;
                case "win" or "windows": modifiers |= HotkeyModifiers.Windows; break;
                default: return false;
            }
        }

        var key = KeyChoices.FirstOrDefault(k => k.Equals(parts[^1], StringComparison.OrdinalIgnoreCase));
        if (key is null) return false;

        var parsed = new HotkeyGesture(modifiers, key);
        if (!parsed.IsValid) return false;
        gesture = parsed;
        return true;
    }

    /// <summary>The Win32 virtual-key code for <see cref="Key"/>.</summary>
    public bool TryGetVirtualKey(out uint virtualKey)
    {
        virtualKey = 0;
        if (Key.Equals("Space", StringComparison.OrdinalIgnoreCase)) { virtualKey = 0x20; return true; }
        if (Key.Length == 1 && char.IsAsciiLetterOrDigit(Key[0])) { virtualKey = char.ToUpperInvariant(Key[0]); return true; } // 'A'-'Z', '0'-'9'
        if (Key.Length is 2 or 3 && (Key[0] is 'F' or 'f') && int.TryParse(Key.AsSpan(1), out var n) && n is >= 1 and <= 12)
        {
            virtualKey = (uint)(0x70 + n - 1);
            return true;
        }
        return false;
    }
}

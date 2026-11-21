namespace VocalEye.Desktop.App.Controls;

/// <summary>What the logo orb is "feeling". It drives the animation.</summary>
public enum OrbState
{
    /// <summary>Calm breathing: everything is fine.</summary>
    Idle,
    /// <summary>Faster pulse and a spinning ring: connecting or working.</summary>
    Working,
    /// <summary>Dim, red-tinted, barely moving: something is wrong.</summary>
    Error,
    /// <summary>A single ripple, then back to Idle.</summary>
    Success
}

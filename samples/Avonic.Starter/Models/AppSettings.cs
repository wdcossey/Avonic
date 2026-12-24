namespace Avonic.Starter.Models;

/// <summary>The light or dark palette, or the one the system asks for.</summary>
public enum ThemeMode
{
    System,
    Light,
    Dark,
}

/// <summary>What the settings page changes, saved as <c>settings.json</c>.</summary>
public sealed class AppSettings
{
    public ThemeMode Theme { get; set; } = ThemeMode.System;

    /// <summary>The key of one of <see cref="Services.AccentPalette.Swatches"/>.</summary>
    public string PrimaryColor { get; set; } = Services.AccentPalette.DefaultKey;

    /// <summary><c>AvonicConfig.Animated</c>: transitions, overlays' animations and the ripple.</summary>
    public bool Animated { get; set; } = true;

    /// <summary><c>AvonicConfig.RippleEffect</c>: the ripple on a press.</summary>
    public bool RippleEffect { get; set; } = true;
    //#if (app)

    /// <summary>Whether deleting a task asks first, in an alert.</summary>
    public bool ConfirmDelete { get; set; } = true;
    //#endif
}

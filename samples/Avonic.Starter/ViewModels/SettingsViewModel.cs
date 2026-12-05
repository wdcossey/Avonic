using System.Reflection;
using Avonic.Components;
using Avonic.Starter.Models;
using Avonic.Starter.Services;

namespace Avonic.Starter.ViewModels;

/// <summary>One of the primary colours, as the settings page shows it: a swatch, ticked when it's the one in use.</summary>
public sealed class SwatchViewModel(Swatch swatch, Action<SwatchViewModel> select) : ObservableObject
{
    private bool _isSelected;

    public Swatch Swatch { get; } = swatch;

    public string Name => Swatch.Name;

    public string ColorName => Swatch.ColorName;

    public bool IsSelected
    {
        get => _isSelected;
        set => Set(ref _isSelected, value);
    }

    public RelayCommand Select => new(() => select(this));
}

/// <summary>
/// The settings page: each property is a setting, applied and saved as soon as it changes. The theme and the primary colour go to
/// <see cref="ThemeService"/>; animations and the ripple to Avonic's global config, <see cref="AvonicConfig"/>, which controls read
/// when they next animate.
/// </summary>
public sealed class SettingsViewModel : ObservableObject
{
    private readonly JsonStore _store;
    private readonly ThemeService? _theme;
    private AppSettings _settings;

    /// <summary>The theme and primary colour last given to the theme service: null until the first.</summary>
    private (ThemeMode Theme, string PrimaryColor)? _applied;

    public SettingsViewModel(JsonStore store, ThemeService? theme)
    {
        _store = store;
        _theme = theme;
        _settings = store.LoadSettings();
        Swatches = AccentPalette.Swatches.Select(s => new SwatchViewModel(s, swatch => PrimaryColor = swatch.Swatch.Key)).ToList();
        Apply();
    }

    public IReadOnlyList<SwatchViewModel> Swatches { get; }

    /// <summary>The theme as the segment's value: <c>system</c>, <c>light</c> or <c>dark</c>.</summary>
    public string Theme
    {
        get => _settings.Theme.ToString().ToLowerInvariant();
        set
        {
            var theme = Enum.TryParse<ThemeMode>(value, ignoreCase: true, out var parsed) ? parsed : ThemeMode.System;
            if (theme != _settings.Theme)
            {
                _settings.Theme = theme;
                Changed();
            }
        }
    }

    public string PrimaryColor
    {
        get => AccentPalette.Find(_settings.PrimaryColor).Key;
        set
        {
            if (value != _settings.PrimaryColor)
            {
                _settings.PrimaryColor = AccentPalette.Find(value).Key;
                Changed();
            }
        }
    }

    public string PrimaryColorName => AccentPalette.Find(_settings.PrimaryColor).Name;

    public bool Animated
    {
        get => _settings.Animated;
        set
        {
            if (value != _settings.Animated)
            {
                _settings.Animated = value;
                Changed();
            }
        }
    }

    public bool RippleEffect
    {
        get => _settings.RippleEffect;
        set
        {
            if (value != _settings.RippleEffect)
            {
                _settings.RippleEffect = value;
                Changed();
            }
        }
    }

    public bool ConfirmDelete
    {
        get => _settings.ConfirmDelete;
        set
        {
            if (value != _settings.ConfirmDelete)
            {
                _settings.ConfirmDelete = value;
                Changed();
            }
        }
    }

    /// <summary>The app's version, from its assembly.</summary>
    public string Version { get; } =
        typeof(SettingsViewModel).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
        ?? "1.0.0";

    /// <summary>Every setting back to its default.</summary>
    public void Reset()
    {
        _settings = new AppSettings();
        Changed();
        foreach (var name in new[] { nameof(Theme), nameof(Animated), nameof(RippleEffect), nameof(ConfirmDelete) })
        {
            OnPropertyChanged(name);
        }
    }

    private void Changed([System.Runtime.CompilerServices.CallerMemberName] string? name = null)
    {
        Apply();
        _store.SaveSettings(_settings);
        OnPropertyChanged(name);
    }

    private void Apply()
    {
        // Only when the theme or the colour changes: the service replaces every colour key, which goes through the whole UI, and
        // a toggle's slide isn't something to restart for a setting that has nothing to do with colour (#331).
        var applied = (_settings.Theme, PrimaryColor);
        if (applied != _applied)
        {
            _theme?.Apply(_settings.Theme, _settings.PrimaryColor);
            _applied = applied;
        }

        AvonicConfig.Animated = _settings.Animated;
        AvonicConfig.RippleEffect = _settings.RippleEffect;
        foreach (var swatch in Swatches)
        {
            swatch.IsSelected = swatch.Swatch.Key == PrimaryColor;
        }

        OnPropertyChanged(nameof(PrimaryColor));
        OnPropertyChanged(nameof(PrimaryColorName));
    }
}

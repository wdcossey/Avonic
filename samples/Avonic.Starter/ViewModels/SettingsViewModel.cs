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

    //#if (app)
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

    //#endif
    /// <summary>The app's version, from its assembly.</summary>
    public string Version { get; } =
        typeof(SettingsViewModel).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]
        ?? "1.0.0";

    /// <summary>Every setting back to its default.</summary>
    public void Reset()
    {
        _settings = new AppSettings();
        Changed();
        OnPropertyChanged(nameof(Theme));
        OnPropertyChanged(nameof(Animated));
        OnPropertyChanged(nameof(RippleEffect));
        //#if (app)
        OnPropertyChanged(nameof(ConfirmDelete));
        //#endif
    }

    private void Changed([System.Runtime.CompilerServices.CallerMemberName] string? name = null)
    {
        Apply();
        _store.SaveSettings(_settings);
        OnPropertyChanged(name);
    }

    private void Apply()
    {
        // Every setting comes through here. The service changes the app's colours only when the theme or the colour has changed.
        _theme?.Apply(_settings.Theme, _settings.PrimaryColor);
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

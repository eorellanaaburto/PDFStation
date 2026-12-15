using System.Windows;
using Microsoft.Win32;

namespace PDFStation.Services;

public enum ThemeMode
{
    Light,
    Dark,
    System
}

/// <summary>Aplica el tema blanco o negro reemplazando el diccionario de recursos activo, sin reiniciar.</summary>
public sealed class ThemeService
{
    public event EventHandler? ThemeChanged;

    public ThemeMode Mode { get; private set; } = ThemeMode.System;

    public bool IsDark { get; private set; }

    public ThemeService()
    {
        SystemEvents.UserPreferenceChanged += (_, e) =>
        {
            if (e.Category != UserPreferenceCategory.General || Mode != ThemeMode.System) return;
            Application.Current?.Dispatcher.Invoke(() => Apply(ThemeMode.System));
        };
    }

    public void Apply(ThemeMode mode)
    {
        Mode = mode;
        IsDark = mode == ThemeMode.Dark || (mode == ThemeMode.System && SystemUsesDarkTheme());

        var source = IsDark ? "/Themes/DarkTheme.xaml" : "/Themes/LightTheme.xaml";
        var merged = Application.Current.Resources.MergedDictionaries;
        merged[0] = new ResourceDictionary { Source = new Uri(source, UriKind.Relative) };
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }

    private static bool SystemUsesDarkTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch
        {
            return false;
        }
    }
}

namespace OpenSense.App.Services;

/// <summary>RGBA colour token kept independent of WinUI so accent presets can be unit tested directly.</summary>
public readonly record struct ThemeRgba(byte A, byte R, byte G, byte B);

/// <summary>One selectable accent preset in the Deep Dark Obsidian design system.</summary>
public sealed record AccentThemePreset(
    string Id,
    string DisplayName,
    ThemeRgba Accent,
    ThemeRgba AccentHover,
    ThemeRgba AccentSoft,
    ThemeRgba AccentGlow,
    ThemeRgba AccentContrast);

/// <summary>
/// Built-in accent presets matching the Deep Dark Obsidian design system.
/// Monochrome ("Mono") is the default on first launch.
/// </summary>
public static class AccentThemes
{
    public const string DefaultId = "monochrome";

    public static AccentThemePreset Monochrome { get; } = new(
        "monochrome",
        "Mono",
        Accent: new(0xFF, 0xF3, 0xF4, 0xF6),
        AccentHover: new(0xFF, 0xFF, 0xFF, 0xFF),
        AccentSoft: new(0x1F, 0xF3, 0xF4, 0xF6),
        AccentGlow: new(0x3D, 0xF3, 0xF4, 0xF6),
        AccentContrast: new(0xFF, 0x07, 0x08, 0x0B));

    public static AccentThemePreset Crimson { get; } = new(
        "crimson",
        "Crimson",
        Accent: new(0xFF, 0xEF, 0x44, 0x44),
        AccentHover: new(0xFF, 0xF8, 0x71, 0x71),
        AccentSoft: new(0x24, 0xEF, 0x44, 0x44),
        AccentGlow: new(0x47, 0xEF, 0x44, 0x44),
        AccentContrast: new(0xFF, 0xFF, 0xFF, 0xFF));

    public static AccentThemePreset Cyan { get; } = new(
        "cyan",
        "Cyan",
        Accent: new(0xFF, 0x38, 0xBD, 0xF8),
        AccentHover: new(0xFF, 0x7D, 0xD3, 0xFC),
        AccentSoft: new(0x24, 0x38, 0xBD, 0xF8),
        AccentGlow: new(0x47, 0x38, 0xBD, 0xF8),
        AccentContrast: new(0xFF, 0x07, 0x08, 0x0B));

    public static AccentThemePreset Emerald { get; } = new(
        "emerald",
        "Emerald",
        Accent: new(0xFF, 0x10, 0xB9, 0x81),
        AccentHover: new(0xFF, 0x34, 0xD3, 0x99),
        AccentSoft: new(0x24, 0x10, 0xB9, 0x81),
        AccentGlow: new(0x47, 0x10, 0xB9, 0x81),
        AccentContrast: new(0xFF, 0x07, 0x08, 0x0B));

    public static AccentThemePreset Violet { get; } = new(
        "violet",
        "Violet",
        Accent: new(0xFF, 0x8B, 0x5C, 0xF6),
        AccentHover: new(0xFF, 0xA7, 0x8B, 0xFA),
        AccentSoft: new(0x29, 0x8B, 0x5C, 0xF6),
        AccentGlow: new(0x4D, 0x8B, 0x5C, 0xF6),
        AccentContrast: new(0xFF, 0xFF, 0xFF, 0xFF));

    /// <summary>Ordered presets shown in Settings → Appearance.</summary>
    public static IReadOnlyList<AccentThemePreset> All { get; } =
    [
        Monochrome,
        Crimson,
        Cyan,
        Emerald,
        Violet,
    ];

    /// <summary>Resolves a stored preset id, falling back to <see cref="Monochrome"/> for unknown or null values.</summary>
    public static AccentThemePreset Resolve(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return Monochrome;
        foreach (var preset in All)
        {
            if (string.Equals(preset.Id, id, StringComparison.OrdinalIgnoreCase))
                return preset;
        }
        return Monochrome;
    }

    public static int IndexOf(string? id)
    {
        var preset = Resolve(id);
        for (var i = 0; i < All.Count; i++)
        {
            if (All[i].Id == preset.Id)
                return i;
        }
        return 0;
    }
}

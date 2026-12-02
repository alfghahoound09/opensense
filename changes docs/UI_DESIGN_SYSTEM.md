# OpenSense Deep Dark Obsidian UI Design System

Developer reference for the WinUI 3 + Win2D Deep Dark Minimalist OLED interface introduced in `v0.3.9`.

---

## 1. Design Philosophy & Visual Tokens

OpenSense `v0.3.9` replaces the translucent Mica backdrop and dense card layout with a high-contrast, low-glare **Deep Dark Obsidian OLED** architecture designed for gaming and dark-room hardware monitoring.

### Surface & Border Hierarchy ([`src/OpenSense.App/Themes/Theme.xaml`](../src/OpenSense.App/Themes/Theme.xaml))

| Token | Default (Dark OLED) | Light Fallback | Usage |
|---|---|---|---|
| `ObsidianCanvasBrush` | `#07080B` | `#F5F7FA` | Root application window canvas & main content pane |
| `ObsidianSidebarBrush` | `#0B0D12` | `#ECEFF4` | Left NavigationView pane (216 px) and custom TitleBar |
| `ObsidianCardBrush` / `ObsidianCardSolidBrush` | `#161923` → `#11141C` / `#11141C` | `#FFFFFF` | Bento telemetry cards, grouped settings containers |
| `ObsidianHoverBrush` | `#181C27` | `#E5EAF2` | Hover / elevated interactive surfaces |
| `ObsidianCardInnerBrush` | `#0A0C10` | `#F1F4F8` | Inset chart wells, rotor rings, segmented tracks, keyboard preview well |
| `ObsidianBorderBrush` | `#11FFFFFF` (1 px hairline) | `#16000000` | 1 px card borders and internal hairline dividers |
| `ObsidianTextPrimaryBrush` | `#F3F4F6` | `#11141C` | Primary headings, hero metrics |
| `ObsidianTextSecondaryBrush` | `#8A93A6` | `#5A6376` | Card subtitles, unit labels, section headers, secondary metadata |

### Semantic Thermal & Hardware Status Colors

Semantic thermal indicators remain independent of the user's accent theme (`TemperatureScale.StatusColorFor` in [`src/OpenSense.App/Helpers/Formatting.cs`](../src/OpenSense.App/Helpers/Formatting.cs)):

| Threshold | Token | Hex | Meaning |
|---|---|---|---|
| `< 65 °C` | `ThermalCoolBrush` | `#22C55E` | Cool / healthy / connected |
| `65 – 82 °C` | `ThermalWarmBrush` | `#F59E0B` | Warm / moderate load / on battery |
| `> 82 °C` | `ThermalHotBrush` | `#EF4444` | Hot / high thermal load |

### Typography & Tabular Numerals

- Primary font stack: `Inter, Segoe UI Variable, Segoe UI` (`AppFontFamily` / `AppDisplayFontFamily`).
- All dynamic numeric telemetry (`HeroTempStyle` 48 px Bold, `FanRpmHeroStyle` 34 px SemiBold, `FanRpmCompactStyle` 26 px SemiBold, `BigNumberStyle` 36 px, `TileValueStyle` 32 px) enables `Typography.NumeralAlignment="Tabular"` (`tnum`) so rapidly updating temperatures, percentages, and RPM values never shift horizontally.
- Section titles (`SectionHeaderStyle`) use `11.5 px` SemiBold with tracked spacing (`CharacterSpacing="80"`).
- Branding stays strictly **`OpenSense`** across the titlebar, sidebar, and About page (no marketing suffixes such as `PRO`, `BETA`, or `ULTRA`).

---

## 2. Live Accent Theme Engine (5 Presets)

Users can switch among 5 accent presets live in **Settings → Appearance → Accent colour** without restarting the app.

### Component Ownership

- [`src/OpenSense.Core/Settings/Settings.cs`](../src/OpenSense.Core/Settings/Settings.cs) — Stores `UiSettings.AccentTheme` (default `"monochrome"`) in per-user `%APPDATA%\OpenSense\settings.json`. Existing `UiSettings.Theme` (`System`/`Light`/`Dark`) is preserved intact for settings compatibility.
- [`src/OpenSense.App/Services/AccentTheme.cs`](../src/OpenSense.App/Services/AccentTheme.cs) — WinUI-free preset registry (`AccentThemes.All`, `Resolve`, `IndexOf`) shared directly with `OpenSense.Core.Tests`.
- [`src/OpenSense.App/Services/AccentThemeService.cs`](../src/OpenSense.App/Services/AccentThemeService.cs) — Mutates shared `SolidColorBrush.Color` and `Color` resource keys in `Application.Current.Resources` in-place (covering custom tokens and WinUI lightweight styling keys for `ToggleSwitch`, `Slider`, `ProgressBar`, `NavigationView`, and `Segmented`), then fires `AccentThemeService.Changed`.
- [`src/OpenSense.App/Controls/CanvasElement.cs`](../src/OpenSense.App/Controls/CanvasElement.cs) — Subscribes to `AccentThemeService.Changed` while loaded so Win2D controls (`HistoryChart`, `FanRotor`, `FanCurveEditor`, `KeyboardPreview`, etc.) immediately re-render with the new accent color.

### Preset Palette

| Id | Display Name | Primary Accent | Accent Hover | Accent Soft | Accent Glow | Accent Contrast |
|---|---|---|---|---|---|---|
| `monochrome` *(default)* | `Mono` | `#F3F4F6` | `#FFFFFF` | `rgba(243, 244, 246, 0.12)` | `rgba(243, 244, 246, 0.24)` | `#07080B` |
| `crimson` | `Crimson` | `#EF4444` | `#F87171` | `rgba(239, 68, 68, 0.14)` | `rgba(239, 68, 68, 0.28)` | `#FFFFFF` |
| `cyan` | `Cyan` | `#38BDF8` | `#7DD3FC` | `rgba(56, 189, 248, 0.14)` | `rgba(56, 189, 248, 0.28)` | `#07080B` |
| `emerald` | `Emerald` | `#10B981` | `#34D399` | `rgba(16, 185, 129, 0.14)` | `rgba(16, 185, 129, 0.28)` | `#07080B` |
| `violet` | `Violet` | `#8B5CF6` | `#A78BFA` | `rgba(139, 92, 246, 0.16)` | `rgba(139, 92, 246, 0.30)` | `#FFFFFF` |

```mermaid
flowchart LR
    A["SettingsPage Segmented\n(SettingsViewModel.AccentThemeIndex)"] --> B["AccentThemeService.Apply(id)"]
    A --> C["SettingsService.Update(Ui.AccentTheme)"]
    B --> D["Mutate SolidColorBrush.Color in\nApplication.Current.Resources"]
    B --> E["Fire AccentThemeService.Changed"]
    D --> F["WinUI controls repaint live\n(ToggleSwitch, Slider, Segmented, Nav)"]
    E --> G["CanvasElement.Invalidate()\n(HistoryChart, FanRotor, KeyboardPreview)"]
```

---

## 3. Shell & Five-View Layout Architecture

- **Shell ([`MainWindow.xaml`](../src/OpenSense.App/MainWindow.xaml) / [`MainWindow.xaml.cs`](../src/OpenSense.App/MainWindow.xaml.cs)):**
  - Deep Obsidian canvas (`#07080B`) and `#0B0D12` titlebar/sidebar (Mica removed).
  - Responsive `NavigationView` (`OpenPaneLength="216"`, `CompactModeThresholdWidth="1024"`, `ExpandedModeThresholdWidth="1024"`, `PaneDisplayMode="Auto"`).
  - Bottom `PaneFooter` **Hardware Status Badge Card** binding `Shell.LaptopModel` and `Monitor.PowerSummaryText` (`Plugged in · 100%` / `On battery · 78%`) with a live status indicator dot.
- **Dashboard ([`DashboardPage.xaml`](../src/OpenSense.App/Views/DashboardPage.xaml)):**
  - Decoupled **3-row Bento Grid**:
    1. **Row 1 — Thermal Hero Cards (CPU & GPU):** Accent category badge, semantic thermal dot (`<65°C` green / `65–82°C` amber / `>82°C` red), `48 px` tabular temperature, live load & clock/status metadata, and a `96 px` inset `#0A0C10` Win2D sparkline (`HistoryChart`).
    2. **Row 2 — Compact Horizontal Fan Cards:** 2-column grid with `44 px` inset spinning `FanRotor`, `26 px` tabular RPM, fan behavior label, and max-capacity percentage pill.
    3. **Row 3 — Quick Controls:** Synchronized Cooling (Fan mode `Segmented` + `CoolBoost` toggle + DustDefender clean) and Performance (Operating mode `Segmented` + Windows power plan) cards.
- **Fans ([`FansPage.xaml`](../src/OpenSense.App/Views/FansPage.xaml)):**
  - 2-column radial fan gauge cards (`34 px` tabular RPM, `120 px` inset `FanRotor`, capacity pill).
  - **Direct-manipulation Custom Targets:** Always accessible under the gauges; dragging any manual slider or editing a curve automatically switches `FanControlViewModel.ModeIndex` to `Custom`.
  - Grouped Obsidian settings card (`Anti-throttle`, `CoolBoost`, firmware `Fan curve`, `Hand fans back`) separated by `1 px` hairline dividers.
- **Lighting ([`LightingPage.xaml`](../src/OpenSense.App/Views/LightingPage.xaml), [`KeyboardPreview.cs`](../src/OpenSense.App/Controls/KeyboardPreview.cs), [`LIGHTING_UI_REDESIGN.md`](./LIGHTING_UI_REDESIGN.md)):**
  - Single preview card with `"4-Zone RGB Keyboard"` header, interactive click-to-select subtitle, live status pill (`Zone 1` / `All zones` / `Effect · Breathing`), `#0A0C10` rounded preview inset (dark `#141821` keycaps + zone-coloured strokes + blurred ambient under-glow + live procedural/EC effect preview), and bottom brightness `Segmented` bar.
  - Full-width Mode Switcher (`Static colours` / `Effect` [/ `Per key`]) above a single contextual control card featuring horizontal zone pills (`Zone 1`–`Zone 4` + `All zones`), 10 OLED swatches + an active colour pill (`● #RRGGBB`) opening the full Ring/RGB/Hex `ColorPicker` flyout, and Smart Brightness Wake from `Off`.
- **System ([`SystemPage.xaml`](../src/OpenSense.App/Views/SystemPage.xaml)):**
  - All hardware sections (`Keyboard`, `Display`, `Graphics`, `Battery`, `Startup`, `Power`, `BIOS`) consolidated into single grouped Obsidian cards (`GroupedCardStyle`) with hairline dividers (`HairlineDividerStyle`) and a slim `4 px` battery health `ProgressBar`.
- **Settings ([`SettingsPage.xaml`](../src/OpenSense.App/Views/SettingsPage.xaml)):**
  - Grouped Obsidian cards for Startup, Appearance (with the 5-preset Accent swatch picker), Your Laptop (with connected status pill), Updates, Troubleshooting, and About.

---

## 4. Localization & Vietnamese (`vi-VN`) Standards

- All 36 locale folders under `src/OpenSense.App/Strings/*/Resources.resw` must maintain exact key, placeholder (`{0}`), and newline parity with `en-US/Resources.resw` (enforced by `LocalizationTests`).
- `vi-VN/Resources.resw` follows native Vietnamese technical UI conventions:
  - Standardizes domain terms (`firmware`, `laptop`, `quyền quản trị`, `khay hệ thống`, `gói nguồn điện`, `mã băm SHA-256`, `mức offset`, `tần số quét`, `bản Portable`, `RPM`, `Hybrid`, `GPU rời`, `Driver NVIDIA`, `Tổng quan`).
  - Uses consistent **kiểu mới** tone placement (`xoá`, `huỷ`, `khoá`, `hoạ`, `toả`, `loá`, `loé`, `tuỳ`, `nhoè`).
  - Stored as UTF-8 (no BOM) in **NFC (`NormalizationForm.FormC`)**.

---

## 5. Testing & Extending

- Pure theme registry logic (`AccentTheme.cs`) is linked directly into `tests/OpenSense.Core.Tests` without WinUI dependencies:
  - [`tests/OpenSense.Core.Tests/AccentThemeTests.cs`](../tests/OpenSense.Core.Tests/AccentThemeTests.cs) — Verifies all 5 preset tokens, default `monochrome` fallback, case-insensitive resolution, and `UiSettings.AccentTheme` JSON round-trip / backward compatibility.
  - [`tests/OpenSense.Core.Tests/LocalizationTests.cs`](../tests/OpenSense.Core.Tests/LocalizationTests.cs) — Verifies all 36 app locales and 36 installer locales have zero missing, unused, or mismatched strings.
- **Adding a new Accent Preset:**
  1. Append an `AccentThemePreset` to `AccentThemes.All` in `src/OpenSense.App/Services/AccentTheme.cs`.
  2. Verify contrast against `#11141C` (`CardBackgroundBrush`) and `#0A0C10` (`InsetBackgroundBrush`) and set `OnAccent` (`#07080B` or `#FFFFFF`) for >= 4.5:1 text contrast on active pills.
  3. Update `AccentThemeTests.cs` to assert the new preset's tokens and `Resolve`/`IndexOf` behavior.

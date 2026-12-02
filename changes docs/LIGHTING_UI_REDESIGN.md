# Lighting Screen (Keyboard Backlight) Deep Dark OLED Redesign

Developer reference for the compact, interactive 4-zone **Lighting** screen in `OpenSense.App`, replacing the previous 4-card zone layout with a single-card contextual workflow while preserving 100% of hardware backends (EC, USB, Kyd100, Darfon, per-key RGB, light bars, and logos).

---

## 1. Architecture & Component Ownership

| File | Responsibility |
|---|---|
| [`src/OpenSense.App/Views/LightingPage.xaml`](../src/OpenSense.App/Views/LightingPage.xaml) | Compact vertical layout (`MaxWidth="1040"`, `Spacing="20"`): Page Header → Interactive Preview Card (with bottom Brightness `Segmented` bar) → Full-width Mode Switcher → Single Contextual Control Card (`Static colours` / `Effect` / `Per key`). |
| [`src/OpenSense.App/Views/LightingPage.xaml.cs`](../src/OpenSense.App/Views/LightingPage.xaml.cs) | Binds live `AppAccentBrush` / `AppAccentContrastBrush` resources to active zone pills, routes shared swatch clicks (`static` / `effect` / `keys`) to `LightingViewModel`, and syncs the multi-device `SelectorBar`. |
| [`src/OpenSense.App/ViewModels/LightingViewModel.cs`](../src/OpenSense.App/ViewModels/LightingViewModel.cs) | Owns the 10 OLED quick swatches, unified `SelectedZoneIndex` (`0..Zones.Count-1` or `-1` for `All zones`), `ActiveStaticColor`, `SelectZoneFromPreview()`, `ApplyStaticColorCommand`, `EnsureVisibleBrightness()` (Smart Brightness Wake), and dynamic header/pill strings. |
| [`src/OpenSense.App/Controls/KeyboardPreview.cs`](../src/OpenSense.App/Controls/KeyboardPreview.cs) | Win2D interactive keyboard preview: dark `#141821` keycaps with zone-coloured strokes, `#161A24`/`#252B38` off-state fallback, blurred ambient under-glow, hover & dashed focus outlines, click-to-select from any mode, hardware-exact `KeyboardAnimation` for EC keyboards, and live procedural effect preview for non-EC zoned keyboards. |
| [`src/OpenSense.App/Strings/*/Resources.resw`](../src/OpenSense.App/Strings/en-US/Resources.resw) | 36 locale files including the 4 new Lighting keys (`Lighting_AllZonesPill`, `Lighting_Keyboard4Zone`, `Lighting_ZoneSelectHint`, `Lighting_EffectSummary`). |

---

## 2. Visual Hierarchy & Layout Structure

```text
Lighting (22px SemiBold)
├─ [SelectorBar: DeviceBar — shown only when HasSeveralDevices]
├─ Card 1: Interactive 4-Zone Keyboard Preview Card (#11141C, 1px #11FFFFFF)
│   ├─ Header Row: PreviewTitle ("4-Zone RGB Keyboard") + ZoneSelectHint | [Apply to all] + ActiveSummary Pill
│   ├─ Inset Well (#0A0C10, radius 12px, 1px #0CFFFFFF): KeyboardPreview / LightBarPreview / LogoPreview / PerKeyKeyboard
│   └─ Bottom Brightness Bar: Sun Icon + Full-width Segmented (Off | 25% | 50% | 75% | 100%, tabular numerals)
├─ Mode Switcher: Full-width Segmented (Static colours | Effect [| Per key])
└─ Card 2: Single Contextual Control Card (shown when HasControlCard)
    ├─ [Static colours]
    │   ├─ Zone Selector Row: [Zone 1 •] [Zone 2 •] [Zone 3 •] [Zone 4 •] [All zones]  |  [SelectedZoneOn ToggleSwitch]
    │   ├─ 1px Hairline Divider
    │   └─ Colour Row: "Colour"  |  10 Circular Swatches  |  Active Colour Pill (● #RRGGBB + palette icon -> Ring/RGB/Hex ColorPicker Flyout)
    ├─ [Effect]
    │   ├─ Effect Row: "Effect" + dynamic EffectDescription  |  Effect ComboBox
    │   ├─ [Speed Row — when EffectUsesSpeed]: 1px Divider + "Speed" / tabular numeric readout + Slider
    │   ├─ [Direction Row — when EffectUsesDirection]: 1px Divider + "Direction" | Segmented
    │   └─ [Effect Colour Row — when EffectUsesColor]: 1px Divider + "Effect colour" [+ Random CheckBox] | 10 Swatches + "+" Picker
    └─ [Per key — when HasPerKey]
        └─ Per-key hint + selection presets (WASD, Arrows, F1–F12, Numbers, All, Clear) + 10 Swatches + "+" Picker + Turn off + Layout
```

### Curated 10-Swatch Palette (`LightingViewModel.Swatches`)

| # | Swatch | Hex |
|---|---|---|
| 1 | Red | `#EF4444` |
| 2 | Orange | `#F97316` |
| 3 | Yellow | `#EAB308` |
| 4 | Green | `#22C55E` |
| 5 | Teal | `#14B8A6` |
| 6 | Sky Blue | `#38BDF8` |
| 7 | Indigo | `#6366F1` |
| 8 | Violet | `#8B5CF6` |
| 9 | Pink | `#EC4899` |
| 10 | Monochrome White | `#F3F4F6` |

---

## 3. Win2D Keyboard Preview Rendering & Animation Pipeline

`KeyboardPreview.OnDraw` renders four distinct visual layers inside the `#0A0C10` inset well:

1. **Ambient Under-Glow (`BrightnessFraction > 0`):**
   - Renders the grouped key shapes (`CanvasGeometry`) filled with the blended zone `CanvasLinearGradientBrush` into a `CanvasCommandList`, blurs with `GaussianBlurEffect` (`BlurAmount = unit * 0.85`), and composites with `OpacityEffect` scaled by `BrightnessFraction` (`0.62 * BrightnessFraction` in Dark OLED, `0.30 * BrightnessFraction` in Light). When brightness is `Off`, opacity is `0` and this pass is skipped.
2. **Dark Keycap Body & Neutral Base Stroke:**
   - Dark OLED lit fill `#141821` (off fill `#161A24`) with a neutral `#252B38` base stroke so individually switched-off zones retain crisp outlines.
3. **Lit Keycap Interior Tint & Zone-Coloured Stroke (`BrightnessFraction > 0`):**
   - Draws a soft `16%` interior tint over lit keycaps followed by a `1.1–1.65 px` stroke (`DrawGeometry`) coloured by the blended zone brush whose alpha scales via `0.30 + 0.70 * BrightnessFraction`.
4. **Interactive Hover & Dashed Selection Ring:**
   - Hovering any clickable zone on a multi-zone keyboard draws a subtle `1 px` highlight outline.
   - In Static multi-zone mode, the selected zone (`SelectedZoneIndex >= 0`) receives a soft accent tint (`0x14` alpha) and a `1.5 px` dashed rounded rectangle (`CanvasDashStyle.Dash`) in the active theme `Accent`.

### Live Effect Preview Modes

| Backend Kind | Animation Engine | Pause Behavior |
|---|---|---|
| `LightingBackendKind.EcKeyboard` | Hardware-exact `KeyboardAnimation` (`10 ms` tick, `30 ms` `HardwareDelay`) matching EC firmware frames. | Pauses `CompositionTarget.Rendering` whenever `!Shown` (hidden to tray, minimized, or page unloaded). |
| Non-EC zoned keyboards (USB / Kyd100 / Darfon) | Smooth procedural preview (`ProceduralEffectStops`) driven by elapsed time, `Speed`, `ActiveDirection`, and `Effect` (`Breathing`/`Heartbeat` fade, `Wave`/`Rainbow`/`Swiping`/`RowWave` hue sweep, `Zoom` center-outward pulse, `Shifting`/`Meteor`/`Racing`/`PingPong` traveling band). | Pauses immediately when `!Shown`, in Static mode, or when `BrightnessFraction <= 0`. |

---

## 4. Interaction Flow & UX Invariants

```mermaid
flowchart TD
    A["User clicks Zone 1–4 on KeyboardPreview"] --> B["LightingViewModel.SelectZoneFromPreview(zone)"]
    B --> C{"Currently in Effect mode?"}
    C -- "Yes" --> D["Switch ModeIndex = 0 (Static colours)"]
    C -- "No" --> E["Stay in Static colours"]
    D --> F["Set SelectedZoneIndex = zone\n• Highlight dashed ring on preview\n• Highlight Zone pill in Accent\n• Sync ActiveStaticColor"]
    E --> F

    G["User clicks Swatch / ColorPicker / selects Effect"] --> H{"BrightnessFraction <= 0?"}
    H -- "Yes (Smart Brightness Wake)" --> I["Raise BrightnessIndex to highest\nnon-zero level <= 75% (else max)"]
    H -- "No" --> J["Keep current BrightnessIndex"]
    I --> K["Apply colour/effect (turn target zone On if off)\nDebounce 80 ms -> SetLightingAsync"]
    J --> K
```

### Key Invariants
1. **Default Multi-Zone Selection:** On first load of a multi-zone keyboard, `SelectedZoneIndex` starts at `0` (`Zone 1`) so users immediately see the dashed zone outline and active pill; single-zone lights use `-1`.
2. **Smart Brightness Wake Never Blocks Manual `Off`:** `EnsureVisibleBrightness()` is only invoked from active user colour/effect actions when `!_loading` — explicitly clicking `Off` on the brightness `Segmented` control never wakes back up, and loading saved `Off` state from the service never overwrites it.
3. **Live Accent Synchronization:** `LightingPage.PillBackground` / `PillForeground` / `PillBorder` return the shared mutable `Brush` instances (`AppAccentBrush`, `AppAccentContrastBrush`) from `Application.Current.Resources`, so switching Accent presets in Settings updates cached Lighting pills immediately without recreating the page.
4. **Hardware Capability Preservation:** Single-zone lights hide the zone pill row and divider; brightness-only lights hide the contextual control card (`HasControlCard == false`); switchable EC zones expose a compact right-aligned `ToggleSwitch` (`CanToggleSelectedZone`) when a single zone is selected; multi-device laptops preserve `DeviceBar` and `Apply to all lights`.

---

## 5. Localization & Verification

- **New keys added across all 36 `Strings/*/Resources.resw` files:**
  - `Lighting_AllZonesPill` (`All zones` / `Tất cả vùng`)
  - `Lighting_Keyboard4Zone` (`4-Zone RGB Keyboard` / `Bàn phím RGB 4 vùng`)
  - `Lighting_ZoneSelectHint` (`Click directly on Zone 1–4 to select and customize its colour.` / `Nhấp trực tiếp vào Vùng 1–4 để chọn và tuỳ chỉnh màu.`)
  - `Lighting_EffectSummary` (`Effect · {0}` / `Hiệu ứng · {0}`)
- Existing keys (`Lighting_ZoneColor`, `Lighting_AllZones.Text`, `Lighting_Speed.Header`, `Lighting_Color.Text`, etc.) remain actively bound so `LocalizationTests.Every_string_is_used` and all 36-locale parity tests stay green.
- **Verification commands:**
  ```powershell
  dotnet build src\OpenSense.App -c Release -p:Platform=x64 --no-restore --disable-build-servers
  dotnet build tests\OpenSense.Core.Tests -c Release --no-restore --disable-build-servers
  tests\OpenSense.Core.Tests\bin\Release\net10.0-windows10.0.19041.0\OpenSense.Core.Tests.exe
  ```

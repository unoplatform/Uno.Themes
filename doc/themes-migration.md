---
uid: Uno.Themes.Migration
---

# Upgrading Uno Themes

This guide covers changes shared across Uno Themes packages. If you skip versions, start with the first release after your current version and work forward. For changes to Material controls and styles, see [Upgrading Uno Material](xref:Uno.Themes.Material.Migration).

## Upgrading to Uno Themes v9.1

Uno Themes v9.1 is built against Uno Platform 7.1.

### C# Markup resource helper types

If your code explicitly declares the type of a `ThemeResourceKey<T>` from `Uno.Themes.WinUI.Markup`, update the type argument for these helpers.

| Helper | Previous type argument | New type argument |
| --- | --- | --- |
| Typography `FontWeight` helpers | `Microsoft.UI.Text.FontWeights` | `Windows.UI.Text.FontWeight` |
| `PipsPager` helpers `PreviousPageButtonData` and `NextPageButtonData` | `double` | `string` |

The new types match the font weight and path data stored in the resources. The resource names are unchanged. XAML and C# code that passes these helpers directly to a Markup setter need no changes.

## Upgrading to Uno Themes v9

### Uno Platform 7.0 and .NET 10 are required

Uno Themes v9 is built against Uno Platform 7.0 and targets .NET 10 (`net10.0` and its platform-specific variants). Uno Themes v8 targets .NET 9 and Uno Platform 6.x. Before upgrading the Uno Themes packages, update your app to Uno Platform 7.0 and .NET 10; see [Migrating to Uno Platform 7.0](xref:Uno.Development.MigratingToUno7).

Uno Platform 7.0 builds applications with the `Uno.Sdk` single project only. An app that still uses the older multi-head project structure fails to build with `UNOB0029` and must first be migrated, as described in [Migrating Projects to Single Project](xref:Uno.Development.MigratingToSingleProject).

### The spacing scale is rebased on 8

To match Material 3, `Space100` is now 8 (it was 4) and every `Space*` key doubled in value. The steps changed too: `Space025`, `Space075`, `Space125`, `Space250`, `Space700`, `Space900` and `Space2000` are new, and `Space1600`, `Space2400` and `Space4000` are removed. The control styles were remapped, so built-in controls render the same spacing as before, and the density modes still yield the same rendered spacing.

An app that uses `Space*` keys directly, or sets `DefaultSpacing="4"` to get the default spacing, needs updating: see [Migrating from the 4-based scale](xref:Uno.Themes.DesignTokens#migrating-from-the-4-based-scale).

## Upgrading to Uno Themes v8

Uno Themes 8.0 reworks seed color generation so the palette faithfully reproduces the seed color you provide. **If your app never sets `PrimarySeed`, its colors do not change** — the built-in palettes, style keys, and brush resources are untouched, and most apps upgrade without code changes. If your app does use a seed, the generated colors will look different after the upgrade — the sections below explain how and why, and also cover the few API changes that affect code that persists `Density` values or derives from `BaseTheme`.

### Seed-generated palettes look different

Two changes affect every app that sets `PrimarySeed`:

- **A color-math fix.** 7.x silently washed out saturated seeds — a vivid brand color generated a muted palette. 8.0 corrects this, so generated palettes are more vivid in every mode. This part of the change has no opt-out.
- **A new default generation mode.** The default is now `SeedColorMode="Fidelity"`: the light `PrimaryColor` is your seed color verbatim, the color rendered on top of it (`OnPrimaryColor`) is picked automatically for readable contrast, and the supporting palettes follow the seed's saturation — a muted seed now produces a muted palette. To keep the previous always-vibrant recipe, set `SeedColorMode="TonalSpot"`:

```xml
<MaterialTheme xmlns="using:Uno.Material">
    <MaterialTheme.Colors>
        <ut:ThemeColors xmlns:ut="using:Uno.Themes"
                        PrimarySeed="#6750A4"
                        SeedColorMode="TonalSpot" />
    </MaterialTheme.Colors>
</MaterialTheme>
```

See [Two generation modes](xref:Uno.Themes.SeedColors#two-generation-modes) for the full description of both modes and guidance on which to choose.

### `UseHighFidelityColors` is now obsolete

This only affects code that subclasses `BaseTheme`. The protected `UseHighFidelityColors` property is `[Obsolete]`, replaced by the public `SeedColorMode` property on `ThemeColors` (also available at runtime via `SemanticThemeHelper.SeedColorMode`). An existing override keeps working — `true` maps to `Fidelity` and `false` to `TonalSpot` — but an explicit `SeedColorMode` assignment on `Colors` wins over the override.

### Runtime seed changes repaint immediately

Changing a seed color at runtime now recolors everything already on screen — including the HighContrast theme — with no page re-navigation or theme toggle needed. If your app worked around the 7.x behavior by recreating its root content after a seed change, that workaround can be removed. See [Runtime Seed Color Changes](xref:Uno.Themes.SeedColors#runtime-seed-color-changes).

To make this possible, the semantic `*Brush` resources are now shared, long-lived instances whose `Color` and `Opacity` are rewritten in place when a seed or override changes. If your code caches a `brush.Color` snapshot or expects a fresh brush instance per theme rebuild, hold on to the resource key instead.

### `BaseTheme.SemanticStylesSource`

This only affects code that subclasses `BaseTheme`. A design system that declares semantic style aliases (`FilledButtonStyle` aliasing its own prefixed style, and so on) returns their URI from the new protected virtual `SemanticStylesSource` property; the base constructor merges that file as a `SemanticResources` dictionary right after `DefaultStylesSource`. Keep the file out of the XamlMerge bundle, since entries flattened into `DefaultStylesSource` lose the marker type. The default is `null` (no semantic aliases), so existing subclasses are unaffected. See [Runtime discovery](xref:Uno.Themes.SemanticStyles#runtime-discovery-for-tooling).

### Spacing base unit and runtime scale measures

- **New `DefaultSpacing` property.** The spacing scale now has its own base unit (default 4), so `Space*` tokens can be rebranded without changing the density mode. See [Design Tokens](xref:Uno.Themes.DesignTokens#via-scalar-properties).
- **`Density` is now a pure mode, and its underlying values changed.** `DefaultDensity` scales the `DefaultSpacing` base unit (`Compact` ×0.75, `Regular` ×1, `Comfy` ×1.25) instead of defining it, and the `Density` enum members are now `Compact = 0`, `Regular = 1`, `Comfy = 2` (they were `3` / `4` / `5`, the base unit in pixels). Apps that set `DefaultDensity` by name are unaffected and render the same spacing as before. This only affects code that casts `Density` to or from an integer, or persists it as a number: a stale `3` / `4` / `5` is not a defined member any more and is treated as `Regular`, without an exception.
- **Scale measures are runtime-settable.** `DefaultSpacing`, `DefaultDensity`, and `DefaultCornerRadius` can now be changed after startup: the control styles read the generated `Space*` / `Radius*` tokens through `{ThemeResource}`, so controls created afterwards pick the new scale up, and controls already on screen follow on a theme-change pass. See the note in [Via Scalar Properties](xref:Uno.Themes.DesignTokens#via-scalar-properties).

### Single root typeface: `DefaultFontFamily`

The semantic type scales now derive from one root token, `DefaultFontFamily`, and per-scale weight nuance is carried by the `*FontWeight` tokens, resolved from that single family (a variable font, or a font shipping a font manifest) — see [Typography](xref:Uno.Themes.SemanticStyles#typography). The font override surface changes accordingly:

- The `TypefacePlain` / `TypefaceBrand` token pair introduced in 7.1.1 is removed. An override file that still defines them is silently ignored; redefine `DefaultFontFamily` instead.
- Simple's `SimpleFontFamily` and per-weight `SimpleRegularFontFamily` / `SimpleMediumFontFamily` / `SimpleSemiBoldFontFamily` / `SimpleBoldFontFamily` keys are removed; a slot that needs a different weight overrides its `*FontWeight` token.
- The Material v2 type scales and per-control `*FontFamily` keys (`HyperlinkButtonFontFamily`, `SliderFontFamily`, `TextToggleButtonFontFamily`, `DatePickerFlyoutPresenterFontFamily`, `RatingControlCaptionFontFamily`, `SecondaryRatingControlCaptionFontFamily`) no longer derive from `MaterialRegularFontFamily` / `MaterialMediumFontFamily` / `MaterialLightFontFamily`. Those keys still resolve, to the weight-specific Roboto files, and the v1 styles are unchanged, but overriding them no longer changes v2 typography.
- `SimpleButtonFontWeight` is now `Medium` (it was `Normal`, with the weight baked into the old Inter-Medium button family) and `SimpleToggleButtonFontWeight` is new. An app that overrides `SimpleButtonFontFamily` with its own font gets Medium buttons unless it also overrides the weight key.

| Legacy key                                                 | Portable token                      | Cascades to         |
| ---------------------------------------------------------- | ----------------------------------- | ------------------- |
| `TypefacePlain`, `TypefaceBrand`                           | `DefaultFontFamily`                 | Every type scale    |
| `SimpleFontFamily`                                         | `DefaultFontFamily`                 | Every type scale    |
| `SimpleRegular` / `Medium` / `SemiBold` / `BoldFontFamily` | `DefaultFontFamily` + `*FontWeight` | Every type scale    |
| `MaterialRegularFontFamily`, `MaterialMediumFontFamily`    | `DefaultFontFamily`                 | Every v2 type scale |

The override goes in the file referenced as the theme's `FontOverrideSource` — see [Typography Font Swap](xref:Uno.Themes.DesignTokens#typography-font-swap).

The root is also settable as the new `DefaultFontFamily` theme property (`<MaterialTheme DefaultFontFamily="…" />`), which generates every type-scale `*FontFamily` key from one value and can be changed at runtime.

## Upgrading to Uno Themes v7

Uno Themes 7.0 introduces the Simple design system, the theme-agnostic Semantic Design Language, design tokens, and opt-in seed color generation. Visual defaults are unchanged — no semantic color or brush resource key was renamed or removed, and seed generation is off unless you enable it — so most apps upgrade without code changes. The sections below cover the changes that may require action.

### What's new in v7

- **Simple theme**: new `Uno.Simple.WinUI` and `Uno.Simple.WinUI.Markup` packages providing a minimal, density-driven design system. See [Simple - Getting Started](xref:Uno.Themes.Simple.GetStarted).
- **Semantic Design Language**: design-system-agnostic style aliases (`FilledButtonStyle`, `OutlinedTextBoxStyle`, …) shared by Material and Simple, so apps can switch design systems without changing style keys. See [Semantic Design Language](xref:Uno.Themes.SemanticStyles).
- **Design tokens**: spacing (`Space*`), shape (`Radius*`), and density (`ControlHeight*`, `IconSize*`) tokens, driven globally by the new `DefaultDensity` and `DefaultCornerRadius` theme properties. See [Design Tokens](xref:Uno.Themes.DesignTokens).
- **Seed color generation** (opt-in): generate a full palette from one or more seed colors via the new `Colors` property (`ThemeColors`) and `SemanticThemeHelper`. See [Seed Color Palette](xref:Uno.Themes.SeedColors).
- **Control extensions**: new `ControlExtensions.LeadingIcon` and `ControlExtensions.TrailingIcon` attached properties; `ControlExtensions.Icon` keeps working and now forwards its value to `LeadingIcon`. See [Control Extensions](xref:Uno.Themes.Control.Extensions).
- **XAML Hot Reload**: theme resources now participate in Hot Reload.

Cupertino styles are unchanged in v7. If you use Material, also review the [Material style changes](xref:Uno.Themes.Material.Migration#material-style-changes).

### Packages and dependencies

Uno Themes 7.0 requires Uno.WinUI 6.4.229 or later. If your app uses the Uno SDK with `UnoFeatures` (for example `<UnoFeatures>Material</UnoFeatures>`), package versions are managed automatically and no action is needed; apps pinning package versions manually should update `Uno.WinUI` accordingly.

The packages no longer include macOS and Mac Catalyst (`net9.0-macos` / `net9.0-maccatalyst`) binaries. Move these heads to the Skia Desktop target (`net9.0-desktop`) instead.

### BaseTheme API changes

This only affects code that subclasses `BaseTheme` to build a custom design system — apps consuming `MaterialTheme`, `CupertinoTheme`, or `SimpleTheme` from XAML are unaffected. `GenerateSpecificResources()` has been removed: provide the static styles URI through the new `DefaultStylesSource` property, and append dynamic resource dictionaries with `AddThemeDictionary()` from an `AddThemeSpecificResources()` override.

### `ColorOverrideSource` and `ColorOverrideDictionary` deprecated

Color configuration is now grouped on the new `Colors` property, a `ThemeColors` object that also hosts the seed color properties. The legacy properties are deprecated but still work — they write through to the corresponding `Colors` members internally:

| Deprecated member                   | Replacement                                      |
|-------------------------------------|--------------------------------------------------|
| `BaseTheme.ColorOverrideSource`     | `OverrideSource` on `Colors` (`ThemeColors`)     |
| `BaseTheme.ColorOverrideDictionary` | `OverrideDictionary` on `Colors` (`ThemeColors`) |

Before:

```xml
<MaterialTheme xmlns="using:Uno.Material"
               ColorOverrideSource="ms-appx:///Styles/ColorPaletteOverride.xaml" />
```

After:

```xml
<MaterialTheme xmlns="using:Uno.Material">
    <MaterialTheme.Colors>
        <ut:ThemeColors xmlns:ut="using:Uno.Themes"
                        OverrideSource="ms-appx:///Styles/ColorPaletteOverride.xaml" />
    </MaterialTheme.Colors>
</MaterialTheme>
```

`FontOverrideSource` and `FontOverrideDictionary` are not deprecated and keep working unchanged.

> [!IMPORTANT]
> Seed generation is opt-in and no theme sets a default seed, so an upgraded app renders with exactly the same colors as 6.1, and explicit color overrides keep winning over everything else — including seed-generated palettes. For the full precedence order, see [Color Precedence](xref:Uno.Themes.SeedColors#color-precedence).

### `StringFormatConverter` is now culture-aware

`StringFormatConverter` now formats using the binding's `ConverterLanguage` (a BCP-47 tag), falling back to `CultureInfo.CurrentCulture` — previously it used the invariant culture. Culture-sensitive formats such as `{0:d}` now render localized; set `ConverterLanguage` on the binding to pin a specific culture.

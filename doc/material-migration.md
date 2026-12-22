---
uid: Uno.Themes.Material.Migration
---

# Upgrading Uno Material

> [!IMPORTANT]
> UnoFeatures: **Material** — add `<UnoFeatures>Material</UnoFeatures>` to your app's `.csproj` to include Uno Material resources.

## Upgrading to Uno Themes v9.1

Uno Themes v9.1 is built against Uno Platform 7.1.

### Some C# Markup resource helpers changed type

This only affects C# Markup code that declares the type of a `ThemeResourceKey<T>` explicitly. The resource key names are unchanged, and XAML is not affected.

- The typography `FontWeight` helpers now return `ThemeResourceKey<Windows.UI.Text.FontWeight>`. They returned `ThemeResourceKey<Microsoft.UI.Text.FontWeights>`, which is the class of predefined weights and not the type of the resource.
- The `PipsPager` `PreviousPageButtonData` and `NextPageButtonData` helpers now return `ThemeResourceKey<string>`. They returned `ThemeResourceKey<double>`, although the resources hold path data.

Update the generic argument where your code names it. Code that passes the helpers straight to a C# Markup setter compiles as before.

## Upgrading to Uno Themes v9

### Uno Platform 7.0 and .NET 10 are required

Uno Themes v9 is built against Uno Platform 7.0 and targets .NET 10 (`net10.0` and its platform-specific variants). Uno Themes v8 targets .NET 9 and Uno Platform 6.x. Before upgrading the Uno Themes packages, update your app to Uno Platform 7.0 and .NET 10; see [Migrating to Uno Platform 7.0](xref:Uno.Development.MigratingToUno7).

Uno Platform 7.0 builds applications with the `Uno.Sdk` single project only. An app that still uses the older multi-head project structure fails to build with `UNOB0029` and must first be migrated, as described in [Migrating Projects to Single Project](xref:Uno.Development.MigratingToSingleProject).

### The spacing scale is rebased on 8

To match Material 3, `Space100` is now 8 (it was 4) and every `Space*` key doubled in value. The steps changed too: `Space025`, `Space075`, `Space125`, `Space250`, `Space700`, `Space900` and `Space2000` are new, and `Space1600`, `Space2400` and `Space4000` are removed. The control styles were remapped, so built-in controls render the same spacing as before, and the density modes still yield the same rendered spacing.

An app that uses `Space*` keys directly, or sets `DefaultSpacing="4"` to get the default spacing, needs updating: see [Migrating from the 4-based scale](design-tokens.md#migrating-from-the-4-based-scale).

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

See [Two generation modes](seed-colors.md#two-generation-modes) for the full description of both modes and guidance on which to choose.

### `UseHighFidelityColors` is now obsolete

This only affects code that subclasses `BaseTheme`. The protected `UseHighFidelityColors` property is `[Obsolete]`, replaced by the public `SeedColorMode` property on `ThemeColors` (also available at runtime via `SemanticThemeHelper.SeedColorMode`). An existing override keeps working — `true` maps to `Fidelity` and `false` to `TonalSpot` — but an explicit `SeedColorMode` assignment on `Colors` wins over the override.

### Runtime seed changes repaint immediately

Changing a seed color at runtime now recolors everything already on screen — including the HighContrast theme — with no page re-navigation or theme toggle needed. If your app worked around the 7.x behavior by recreating its root content after a seed change, that workaround can be removed. See [Runtime Seed Color Changes](seed-colors.md#runtime-seed-color-changes).

To make this possible, the semantic `*Brush` resources are now shared, long-lived instances whose `Color` and `Opacity` are rewritten in place when a seed or override changes. If your code caches a `brush.Color` snapshot or expects a fresh brush instance per theme rebuild, hold on to the resource key instead.

### `BaseTheme.SemanticStylesSource`

This only affects code that subclasses `BaseTheme`. A design system that declares semantic style aliases (`FilledButtonStyle` aliasing its own prefixed style, and so on) returns their URI from the new protected virtual `SemanticStylesSource` property; the base constructor merges that file as a `SemanticResources` dictionary right after `DefaultStylesSource`. Keep the file out of the XamlMerge bundle, since entries flattened into `DefaultStylesSource` lose the marker type. The default is `null` (no semantic aliases), so existing subclasses are unaffected. See [Runtime discovery](semantic-styles.md#runtime-discovery-for-tooling).

### Spacing base unit and runtime scale measures

- **New `DefaultSpacing` property.** The spacing scale now has its own base unit (default 4), so `Space*` tokens can be rebranded without changing the density mode. See [Design Tokens](design-tokens.md#via-scalar-properties).
- **`Density` is now a pure mode, and its underlying values changed.** `DefaultDensity` scales the `DefaultSpacing` base unit (`Compact` ×0.75, `Regular` ×1, `Comfy` ×1.25) instead of defining it, and the `Density` enum members are now `Compact = 0`, `Regular = 1`, `Comfy = 2` (they were `3` / `4` / `5`, the base unit in pixels). Apps that set `DefaultDensity` by name are unaffected and render the same spacing as before. This only affects code that casts `Density` to or from an integer, or persists it as a number: a stale `3` / `4` / `5` is not a defined member any more and is treated as `Regular`, without an exception.
- **Scale measures are runtime-settable.** `DefaultSpacing`, `DefaultDensity`, and `DefaultCornerRadius` can now be changed after startup: the control styles read the generated `Space*` / `Radius*` tokens through `{ThemeResource}`, so controls created afterwards pick the new scale up, and controls already on screen follow on a theme-change pass. See the note in [Via Scalar Properties](design-tokens.md#via-scalar-properties).

### Single root typeface: `DefaultFontFamily`

The semantic type scales now derive from one root token, `DefaultFontFamily`, and per-scale weight nuance is carried by the `*FontWeight` tokens, resolved from that single family (a variable font, or a font shipping a font manifest) — see [Typography](semantic-styles.md#typography). The font override surface changes accordingly:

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

The override goes in the file referenced as the theme's `FontOverrideSource` — see [Typography Font Swap](design-tokens.md#typography-font-swap).

The root is also settable as the new `DefaultFontFamily` theme property (`<MaterialTheme DefaultFontFamily="…" />`), which generates every type-scale `*FontFamily` key from one value and can be changed at runtime.

## Upgrading to Uno Themes v7

Uno Themes 7.0 introduces the Simple design system, the theme-agnostic Semantic Design Language, design tokens, and opt-in seed color generation. Visual defaults are unchanged — no semantic color or brush resource key was renamed or removed, and seed generation is off unless you enable it — so most apps upgrade without code changes. The sections below cover the changes that may require action.

### What's new in v7

- **Simple theme**: new `Uno.Simple.WinUI` and `Uno.Simple.WinUI.Markup` packages providing a minimal, density-driven design system. See [Simple - Getting Started](simple-getting-started.md).
- **Semantic Design Language**: design-system-agnostic style aliases (`FilledButtonStyle`, `OutlinedTextBoxStyle`, …) shared by Material and Simple, so apps can switch design systems without changing style keys. See [Semantic Design Language](semantic-styles.md).
- **Design tokens**: spacing (`Space*`), shape (`Radius*`), and density (`ControlHeight*`, `IconSize*`) tokens, driven globally by the new `DefaultDensity` and `DefaultCornerRadius` theme properties. See [Design Tokens](design-tokens.md).
- **Seed color generation** (opt-in): generate a full palette from one or more seed colors via the new `Colors` property (`ThemeColors`) and `SemanticThemeHelper`. See [Seed Color Palette](seed-colors.md).
- **Control extensions**: new `ControlExtensions.LeadingIcon` and `ControlExtensions.TrailingIcon` attached properties; `ControlExtensions.Icon` keeps working and now forwards its value to `LeadingIcon`. See [Control Extensions](themes-control-extensions.md).
- **XAML Hot Reload**: theme resources now participate in Hot Reload.

Cupertino styles are unchanged in v7.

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
> Seed generation is opt-in and no theme sets a default seed, so an upgraded app renders with exactly the same colors as 6.1, and explicit color overrides keep winning over everything else — including seed-generated palettes. For the full precedence order, see [Color Precedence](seed-colors.md#color-precedence).

### Material style changes

#### Native mobile styles removed

On iOS and Android, the Material v1 `ToggleSwitch` styles and `MaterialCommandBarStyle` no longer render the native platform controls — they now use the same XAML templates as all other platforms, which are close to, but not pixel-identical to, the native look. The `NativeCommandBarTemplate` resource key has been removed.

#### `AppBarButton` layout and text wrapping

The Material `AppBarButton` content now stretches horizontally and its label wraps by default (long labels previously stayed on a single centered line), and the ripple effect now honors the control's `CornerRadius`. To restore the previous single-line behavior, override the new `AppBarButtonTextWrapping` resource via [Lightweight Styling](lightweight-styling.md):

```xml
<TextWrapping x:Key="AppBarButtonTextWrapping">NoWrap</TextWrapping>
```

#### Sizing resources are now design-token aliases

Material v2 sizing, spacing, and corner-radius resources are no longer hard-coded literals — they alias the new global design tokens. All values are numerically identical to 6.1 at the default settings, and per-key [Lightweight Styling](lightweight-styling.md) overrides keep working. Representative examples:

| Resource Key         | 6.1 value | Now aliases                   | Default value |
| -------------------- | --------- | ----------------------------- | ------------- |
| `ButtonMinHeight`    | `40`      | `ControlHeightMedium`         | `40`          |
| `ButtonPadding`      | `16,0`    | `Space200HorizontalThickness` | `16,0`        |
| `ButtonCornerRadius` | `20`      | `Radius500CornerRadius`       | `20`          |

Roughly forty keys across all Material v2 controls follow this pattern. Because the values are now derived, the new `DefaultDensity` (`Compact` / `Regular` / `Comfy`) and `DefaultCornerRadius` theme properties reshape every Material control globally. See [Design Tokens](design-tokens.md).

### `StringFormatConverter` is now culture-aware

`StringFormatConverter` now formats using the binding's `ConverterLanguage` (a BCP-47 tag), falling back to `CultureInfo.CurrentCulture` — previously it used the invariant culture. Culture-sensitive formats such as `{0:d}` now render localized; set `ConverterLanguage` on the binding to pin a specific culture.

## Upgrading to Uno Themes v5

The Uno Material v5 packages introduce a new dependency on the [Uno Themes](https://www.nuget.org/packages/Uno.Themes.WinUI) package. Uno Themes is the base library for all design system implementations going forward. As a result, the following changes have been made:

### Upgrading to Uno Themes 5.8

#### `Button` focus states resources removal

This update simplifies focus handling in Button style templates by removing redundant "Focused" and "PointerFocused" resource values:

| Removed Resource Key                                |
| --------------------------------------------------- |
| ElevatedButtonForegroundFocused                     |
| ElevatedButtonForegroundPointerFocused              |
| ElevatedButtonIconForegroundFocused                 |
| ElevatedButtonIconForegroundPointerFocused          |
| ElevatedButtonBackgroundFocused                     |
| ElevatedButtonBackgroundPointerFocused              |
| ElevatedButtonBorderBrushFocused                    |
| ElevatedButtonBorderBrushPointerFocused             |
| ElevatedButtonStateLayerBackgroundFocused           |
| ElevatedButtonStateLayerBackgroundPointerFocused    |
| FilledButtonForegroundPointerFocused                |
| FilledButtonForegroundFocused                       |
| FilledButtonIconForegroundFocused                   |
| FilledButtonIconForegroundPointerFocused            |
| FilledButtonBackgroundFocused                       |
| FilledButtonBackgroundPointerFocused                |
| FilledButtonBorderBrushFocused                      |
| FilledButtonBorderBrushPointerFocused               |
| FilledButtonStateLayerBackgroundFocused             |
| FilledButtonStateLayerBackgroundPointerFocused      |
| FilledTonalButtonForegroundFocused                  |
| FilledTonalButtonForegroundPointerFocused           |
| FilledTonalButtonIconForegroundFocused              |
| FilledTonalButtonIconForegroundPointerFocused       |
| FilledTonalButtonBackgroundFocused                  |
| FilledTonalButtonBackgroundPointerFocused           |
| FilledTonalButtonBorderBrushFocused                 |
| FilledTonalButtonBorderBrushPointerFocused          |
| FilledTonalButtonStateLayerBackgroundFocused        |
| FilledTonalButtonStateLayerBackgroundPointerFocused |
| OutlinedButtonForegroundFocused                     |
| OutlinedButtonForegroundPointerFocused              |
| OutlinedButtonIconForegroundFocused                 |
| OutlinedButtonIconForegroundPointerFocused          |
| OutlinedButtonBackgroundFocused                     |
| OutlinedButtonBackgroundPointerFocused              |
| OutlinedButtonBorderBrushFocused                    |
| OutlinedButtonBorderBrushPointerFocused             |
| OutlinedButtonStateLayerBackgroundFocused           |
| OutlinedButtonStateLayerBackgroundPointerFocused    |
| TextButtonForegroundFocused                         |
| TextButtonForegroundPointerFocused                  |
| TextButtonIconForegroundFocused                     |
| TextButtonIconForegroundPointerFocused              |
| TextButtonBackgroundFocused                         |
| TextButtonBackgroundPointerFocused                  |
| TextButtonBorderBrushFocused                        |
| TextButtonBorderBrushPointerFocused                 |
| TextButtonStateLayerBackgroundFocused               |
| TextButtonStateLayerBackgroundPointerFocused        |

### Upgrading to Uno Themes 5.4

We have standardized the naming of styles and resource keys. This change aims to simplify resource key usage and align the naming convention across Uno Themes.

#### Changes to Resource Keys

| Old Resource Key                                  | New Resource Key                          |
| ------------------------------------------------- | ----------------------------------------- |
| MaterialTextBoxClearGlyphWidth                    | TextBoxClearGlyphWidth                    |
| MaterialTextBoxClearGlyphHeight                   | TextBoxClearGlyphHeight                   |
| MaterialFilledTextBoxCornerRadius                 | FilledTextBoxCornerRadius                 |
| MaterialFilledTextBoxPadding                      | FilledTextBoxPadding                      |
| MaterialFilledTextBoxMinHeight                    | FilledTextBoxMinHeight                    |
| MaterialFilledTextBoxBorderHeightFocused          | FilledTextBoxBorderHeightFocused          |
| MaterialOutlinedTextBoxBorderThickness            | OutlinedTextBoxBorderThickness            |
| MaterialOutlinedTextBoxCornerRadius               | OutlinedTextBoxCornerRadius               |
| MaterialOutlinedTextBoxPadding                    | OutlinedTextBoxPadding                    |
| MaterialOutlinedTextBoxMinHeight                  | OutlinedTextBoxMinHeight                  |
| MaterialOutlinedTextBoxBorderThicknessFocused     | OutlinedTextBoxBorderThicknessFocused     |
| MaterialOutlinedTextBoxBorderThicknessPointerOver | OutlinedTextBoxBorderThicknessPointerOver |
| OutlinedPasswordBoxBorderPadding                  | **_REMOVED_**                             |
| OutlinedPasswordBoxBorderPaddingPointerOver       | **_REMOVED_**                             |
| OutlinedPasswordBoxBorderPaddingFocused           | **_REMOVED_**                             |

### Upgrading to Uno Themes 5.1

#### TextBox `PlaceholderText` and `Header`

Previously, the `PlaceholderText` property acted as a header, displaying in the normal state and animating upwards when the text is set or being entered. And, the `Header` property did nothing. Now, both `PlaceholderText` and `Header` are supported and their behaviors have changed.

##### New Behavior

- **PlaceholderText**: Displays inside the TextBox when it's empty. Disappears when text is entered.
- **Header**: Acts as a label. Animates upwards when text is entered.

##### Example

**Old Usage:**

```xml
<TextBox PlaceholderText="Enter your name" />
```

**New Usage:**

```xml
<TextBox PlaceholderText="Enter your name" Header="Name" />
```

Update your TextBox elements to use `Header` for labels and `PlaceholderText` for placeholders.

### Converters

All Converters were moved to the base `Uno.Themes` library, and the new `namespace` is `Uno.Themes`.

Before:

```xml
<Page xmlns:um="using:Uno.Material">
    <Page.Resources>
        <um:FromNullToValueConverter x:Key="NotNullVisibilityConverter">
    </Page.Resources>
</Page>
```

After:

```xml
<Page xmlns:ut="using:Uno.Themes">
    <Page.Resources>
        <ut:FromNullToValueConverter x:Key="NotNullVisibilityConverter">
    </Page.Resources>
</Page>
```

Some `Converters` have been renamed, you can find the `Old Name` and `New Name` in the table below:

| Old Name                                                               | New Name                        |
| ---------------------------------------------------------------------- | ------------------------------- |
| MaterialTrueToVisible                                                  | TrueToVisibleConverter          |
| MaterialTrueToCollapsed                                                | TrueToCollapsedConverter        |
| CheckBoxIsCheckedToFocusStateCircleVisible                             | FalseToCollapsedConverter       |
| CheckBoxIsCheckedToFocusStateCircleCollapsed                           | FalseToVisibleConverter         |
| MaterialEmptyToFalse/<br>CupertinoEmptyToFalse                         | EmptyToFalseConverter           |
| MaterialEmptyToTrue/<br>CupertinoEmptyToTrue                           | EmptyToTrueConverter            |
| MaterialEmptyToVisible                                                 | EmptyToVisibleConverter         |
| MaterialEmptyToCollapsed                                               | EmptyToCollapsedConverter       |
| MaterialNullToCollapsedConverter/<br>CupertinoNullToCollapsedConverter | NullToCollapsedConverter        |
| MaterialNullToVisibleConverter                                         | NullToVisibleConverter          |
| MaterialNullToTransparent                                              | NullToTransparentConverter      |
| MaterialEmptyOrNullToVisible                                           | EmptyOrNullToVisibleConverter   |
| MaterialEmptyOrNullToCollapsed                                         | EmptyOrNullToCollapsedConverter |
| StringFormatConverter                                                  | StringFormatConverter           |
| FirstCharacterConverter                                                | FirstCharacterConverter         |
| ToUpperConverter                                                       | ToUpperConverter                |

### Control Extensions

All Controls Extensions were moved to the `Uno.Themes` library, and the new namespace is `Uno.Themes`.

Before:

```xml
<Page xmlns:um="using:Uno.Material">
    <StackPanel>
        <Button Content="OUTLINED"
            Style="{StaticResource MaterialOutlinedButtonStyle}">
            <um:ControlExtensions.Icon>
                <FontIcon Glyph="&#xE946;" />
            </um:ControlExtensions.Icon>
        </Button>
    </StackPanel>
</Page>
```

After:

```xml
<Page xmlns:ut="using:Uno.Themes">
    <StackPanel>
        <Button Content="OUTLINED"
            Style="{StaticResource MaterialOutlinedButtonStyle}">
            <ut:ControlExtensions.Icon>
                <FontIcon Glyph="&#xE946;" />
            </ut:ControlExtensions.Icon>
        </Button>
    </StackPanel>
</Page>
```

### Opacity and brushes

The opacity values of certain brushes has been adjusted to better align with the Figma design file:

| Opacity variant | Old Value | New Value |
| --------------- | --------- | --------- |
| Medium          | 0.54      | 0.64      |
| Disabled        | 0.38      | 0.12      |
| DisabledLow     | 0.12      | _removed_ |

Existing explicit references to `-DisabledLow` resources should now be updated to use `-Disabled`.

### Resources

Certain Lightweight Styling resource keys have been edited to align with those coming from `Microsoft.UI.Xaml`.

#### RatingControl

| Old Key                                                 | New Key                                                 |
| ------------------------------------------------------- | ------------------------------------------------------- |
| `RatingControlForegroundUnselected`                     | `RatingControlUnselectedForeground`                     |
| `RatingControlForegroundSelected`                       | `RatingControlSelectedForeground`                       |
| `RatingControlForegroundPointerOverUnselected`          | `RatingControlUnselectedForegroundPointerOver`          |
| `RatingControlForegroundPointerOverSelected`            | `RatingControlSelectedForegroundPointerOver`            |
| `RatingControlForegroundDisabledSelected`               | `RatingControlSelectedForegroundDisabled`               |
| `SecondaryRatingControlForegroundUnselected`            | `SecondaryRatingControlUnselectedForeground`            |
| `SecondaryRatingControlForegroundSelected`              | `SecondaryRatingControlSelectedForeground`              |
| `SecondaryRatingControlForegroundPointerOverUnselected` | `SecondaryRatingControlUnselectedForegroundPointerOver` |
| `SecondaryRatingControlForegroundPointerOverSelected`   | `SecondaryRatingControlSelectedForegroundPointerOver`   |
| `SecondaryRatingControlForegroundDisabledSelected`      | `SecondaryRatingControlSelectedForegroundDisabled`      |

## Upgrading to Uno.Material v3

Uno.Material v3 (not to be confused with [Material Design 3](https://m3.material.io/) from Google) introduces support for [Lightweight Styling](lightweight-styling.md) as well as some breaking changes to the default style keys for some controls. Refer to the tables below for the changes that have been made within Uno.Material.

### Styles

#### Removed

| Key                                 | TargetType     |
| ----------------------------------- | -------------- |
| `DefaultMaterialCalendarViewStyle`  | `CalendarView` |
| `MaterialSecondaryCheckBoxStyle`    | `CheckBox`     |
| `MaterialSecondaryRadioButtonStyle` | `RadioButton`  |

#### Added

| Key                          | Aliased Key          | TargetType           | Implicit Style |
| ---------------------------- | -------------------- | -------------------- | -------------- |
| `MaterialRatingControlStyle` | `RatingControlStyle` | `muxc:RatingControl` | true           |
| `MaterialRippleStyle`        | `RippleStyle`        | `um:Ripple`          | true           |

#### Modified

| Key                                 | Aliased Key                 | TargetType             | Implicit Style |
| ----------------------------------- | --------------------------- | ---------------------- | -------------- |
| `MaterialToggleMenuFlyoutItemStyle` | `ToggleMenuFlyoutItemStyle` | `ToggleMenuFlyoutItem` | false -> true  |
| `MaterialMenuFlyoutSubItemStyle`    | `MenuFlyoutSubItemStyle`    | `MenuFlyoutSubItem`    | false -> true  |
| `MaterialMenuFlyoutSeparatorStyle`  | `MenuFlyoutSeparatorStyle`  | `MenuFlyoutSeparator`  | false -> true  |
| `MaterialFilledPasswordBoxStyle`    | `FilledPasswordBoxStyle`    | `PasswordBox`          | true -> false  |
| `MaterialOutlinedPasswordBoxStyle`  | `OutlinedPasswordBoxStyle`  | `PasswordBox`          | false -> true  |
| `MaterialFilledTextBoxStyle`        | `FilledTextBoxStyle`        | `TextBox`              | true -> false  |
| `MaterialOutlinedTextBoxStyle`      | `OutlinedTextBoxStyle`      | `TextBox`              | false -> true  |
| `MaterialTextToggleButtonStyle`     | `TextToggleButtonStyle`     | `ToggleButton`         | true -> false  |
| `MaterialIconToggleButtonStyle`     | `IconToggleButtonStyle`     | `ToggleButton`         | false -> true  |

### Resources

As a result of the Lightweight Styling support, many resource keys have been added as well as renamed. For a list of all the new resource keys, please refer to the [Lightweight Styling documentation](lightweight-styling.md#resource-keys).

Along with the above list of new resource keys, below is a list of the resource keys that have been removed or renamed.

> [!NOTE]
> Most resources, including those that have been added or renamed, have now been placed inside of a `ThemeDictionary`. This means that the resources should now be referenced using the `ThemeResource` markup extension instead of `StaticResource`. For more information on theme resources, see [XAML theme resources documentation](https://learn.microsoft.com/windows/apps/design/style/xaml-theme-resources).

#### Button

| Old Key                                    | New Key                            | Value          |
| ------------------------------------------ | ---------------------------------- | -------------- |
| `MaterialButtonHorizontalContentAlignment` | `ButtonHorizontalContentAlignment` | `Center`       |
| `MaterialButtonVerticalContentAlignment`   | `ButtonVerticalContentAlignment`   | `Center`       |
| `MaterialButtonCornerRadius`               | **_REMOVED_**                      | 20             |
| `MaterialOutlinedButtonBorderThickness`    | **_REMOVED_**                      | 1              |
| `MaterialButtonBorderThickness`            | **_REMOVED_**                      | 0              |
| `MaterialTextButtonPadding`                | **_REMOVED_**                      | 12,0           |
| `MaterialButtonPadding`                    | **_REMOVED_**                      | 16,0           |
| `MaterialButtonMinWidth`                   | **_REMOVED_**                      | 40             |
| `MaterialButtonMinHeight`                  | **_REMOVED_**                      | 40             |
| `MaterialOutlinedButtonBorderBrush`        | **_REMOVED_**                      | `OutlineBrush` |
| `MaterialNullToTextButtonMarginConverter`  | `NullToTextButtonMarginConverter`  |                |

#### CalendarDatePicker

| Old Key                                | New Key       | Value                |
| -------------------------------------- | ------------- | -------------------- |
| `MaterialCalendarDatePickerBackground` | **_REMOVED_** | OnSurfaceColor\*0.12 |

#### CheckBox

| Old Key                        | New Key       | Value                                                                                                |
| ------------------------------ | ------------- | ---------------------------------------------------------------------------------------------------- |
| `CheckAreaCornerRadius`        | **_REMOVED_** | 4                                                                                                    |
| `CheckAreaSize`                | **_REMOVED_** | 18                                                                                                   |
| `FocusAreaSize`                | **_REMOVED_** | 40                                                                                                   |
| `CheckAreaLength`              | **_REMOVED_** | 40                                                                                                   |
| `CheckBoxCheckGlyphPathStyle`  | **_REMOVED_** | `M28.718018,0L32,3.2819897 10.666016,24.616999 0,13.951997 3.2810059,10.670007 10.666016,18.055033z` |
| `CheckBoxHyphenGlyphPathStyle` | **_REMOVED_** | `M0,0L32,0 32,5.3 0,5.3z`                                                                            |

#### ComboBox

| Old Key                                 | New Key                     | Value                 |
| --------------------------------------- | --------------------------- | --------------------- |
| `MaterialComboBoxPadding`               | **_REMOVED_**               | 16,0                  |
| `MaterialComboBoxOpenedBorderThickness` | **_REMOVED_**               | 2                     |
| `MaterialComboBoxBorderThickness`       | **_REMOVED_**               | 1                     |
| `DownArrowPathData`                     | `ComboBoxDownArrowPathData` | `M0 0L5 5L10 0H0Z`    |
| `UpArrowPathData`                       | `ComboBoxUpArrowPathData`   | `M0 0L-5 -5L-10 0H0Z` |
| `MaterialComboBoxCornerRadius`          | **_REMOVED_**               | 4                     |

#### DatePicker

| Old Key                                            | New Key       | Value                 |
| -------------------------------------------------- | ------------- | --------------------- |
| `MaterialDatePickerBackgroundColorBrush`           | **_REMOVED_** | OnSurfaceColor\*0.12  |
| `MaterialDatePickerFlyoutPresenterSpacerFill`      | **_REMOVED_** | OnSurfaceFocusedBrush |
| `MaterialDatePickerFlyoutElevation`                | **_REMOVED_** | 8                     |
| `MaterialDatePickerFlyoutPresenterHighlightFill`   | **_REMOVED_** | PrimaryColor\*0.2     |
| `MaterialDatePickerFlyoutPresenterBorderBrush`     | **_REMOVED_** | OnSurfaceFocusedBrush |
| `MaterialDatePickerHostPadding`                    | **_REMOVED_** | 24,24,8,8             |
| `MaterialDatePickerFlyoutPresenterBackgroundBrush` | **_REMOVED_** | SurfaceBrush          |
| `MaterialDatePickerHeight`                         | **_REMOVED_** | 53                    |
| `MaterialDatePickerSpacerThemeWidth`               | **_REMOVED_** | 1                     |
| `MaterialDateTimeFlyoutBorderThickness`            | **_REMOVED_** | 1                     |

#### FloatingActionButton

| Old Key                                       | New Key       | Value                              |
| --------------------------------------------- | ------------- | ---------------------------------- |
| `MaterialFabIconTextPadding`                  | **_REMOVED_** | 12                                 |
| `MaterialLargeFabCornerRadius`                | **_REMOVED_** | 28                                 |
| `MaterialLargeFabContentWidthOrHeight`        | **_REMOVED_** | 24                                 |
| `MaterialLargeFabPadding`                     | **_REMOVED_** | 36                                 |
| `MaterialSmallFabCornerRadius`                | **_REMOVED_** | 12                                 |
| `MaterialSmallFabContentWidthOrHeight`        | **_REMOVED_** | 16                                 |
| `MaterialSmallFabPadding`                     | **_REMOVED_** | 12                                 |
| `MaterialFabCornerRadius`                     | **_REMOVED_** | 16                                 |
| `MaterialFabContentWidthOrHeight`             | **_REMOVED_** | 16                                 |
| `MaterialFabPadding`                          | **_REMOVED_** | 20                                 |
| `MaterialTertiaryFabDisabledStateOverlay`     | **_REMOVED_** | `OnSurfaceDisabledLowBrush`        |
| `MaterialTertiaryFabPressedStateOverlay`      | **_REMOVED_** | `OnTertiaryContainerFocusedBrush`  |
| `MaterialTertiaryFabFocusedStateOverlay`      | **_REMOVED_** | `OnTertiaryContainerFocusedBrush`  |
| `MaterialTertiaryFabPointerOverStateOverlay`  | **_REMOVED_** | `OnTertiaryContainerHoverBrush`    |
| `MaterialTertiaryFabDisabledForeground`       | **_REMOVED_** | `OnSurfaceDisabledBrush`           |
| `MaterialTertiaryFabDisabledBackground`       | **_REMOVED_** | `SystemControlTransparentBrush`    |
| `MaterialTertiaryFabBackground`               | **_REMOVED_** | `TertiaryContainerBrush`           |
| `MaterialTertiaryFabForeground`               | **_REMOVED_** | `OnTertiaryContainerBrush`         |
| `MaterialSecondaryFabDisabledStateOverlay`    | **_REMOVED_** | `OnSurfaceDisabledLowBrush`        |
| `MaterialSecondaryFabPressedStateOverlay`     | **_REMOVED_** | `OnSecondaryContainerPressedBrush` |
| `MaterialSecondaryFabFocusedStateOverlay`     | **_REMOVED_** | `OnSecondaryContainerFocusedBrush` |
| `MaterialSecondaryFabPointerOverStateOverlay` | **_REMOVED_** | `OnSecondaryContainerHoverBrush`   |
| `MaterialSecondaryFabDisabledForeground`      | **_REMOVED_** | `OnSurfaceDisabledBrush`           |
| `MaterialSecondaryFabDisabledBackground`      | **_REMOVED_** | `SystemControlTransparentBrush`    |
| `MaterialSecondaryFabBackground`              | **_REMOVED_** | `SecondaryContainerBrush`          |
| `MaterialSecondaryFabForeground`              | **_REMOVED_** | `OnSecondaryContainerBrush`        |
| `MaterialSurfaceFabDisabledStateOverlay`      | **_REMOVED_** | `OnSurfaceDisabledLowBrush`        |
| `MaterialSurfaceFabDisabledBackground`        | **_REMOVED_** | `SystemControlTransparentBrush`    |
| `MaterialSurfaceFabPressedStateOverlay`       | **_REMOVED_** | `PrimaryPressedBrush`              |
| `MaterialSurfaceFabFocusedStateOverlay`       | **_REMOVED_** | `PrimaryFocusedBrush`              |
| `MaterialSurfaceFabPointerOverStateOverlay`   | **_REMOVED_** | `PrimaryHoverBrush`                |
| `MaterialSurfaceFabDisabledForeground`        | **_REMOVED_** | `OnSurfaceDisabledBrush`           |
| `MaterialSurfaceFabBackground`                | **_REMOVED_** | SurfaceBrush                       |
| `MaterialSurfaceFabForeground`                | **_REMOVED_** | PrimaryBrush                       |
| `MaterialFabDisabledStateOverlay`             | **_REMOVED_** | `OnSurfaceDisabledLowBrush`        |
| `MaterialFabPressedStateOverlay`              | **_REMOVED_** | `OnPrimaryContainerPressedBrush`   |
| `MaterialFabFocusedStateOverlay`              | **_REMOVED_** | `OnPrimaryContainerFocusedBrush`   |
| `MaterialFabPointerOverStateOverlay`          | **_REMOVED_** | `OnPrimaryContainerHoverBrush`     |
| `MaterialFabDisabledForeground`               | **_REMOVED_** | `OnSurfaceDisabledBrush`           |
| `MaterialFabDisabledBackground`               | **_REMOVED_** | `SystemControlTransparentBrush`    |
| `MaterialFabBackground`                       | **_REMOVED_** | `PrimaryContainerBrush`            |
| `MaterialFabForeground`                       | **_REMOVED_** | `OnPrimaryContainerBrush`          |

#### NavigationView

| Old Key                                                       | New Key       | Value                       |
| ------------------------------------------------------------- | ------------- | --------------------------- |
| `NavigationViewItemExpandedGlyph`                             | **_REMOVED_** |                            |
| `NavigationViewItemExpandedGlyphFontSize`                     | **_REMOVED_** | 8                           |
| `NavigationViewItemChildrenMenuFlyoutPadding`                 | **_REMOVED_** | 0,8                         |
| `TopNavigationViewOverflowMenuPadding`                        | **_REMOVED_** | 0,8                         |
| `NavigationViewMinimalContentGridCornerRadius`                | **_REMOVED_** | 0                           |
| `TopNavigationViewContentGridCornerRadius`                    | **_REMOVED_** | 0                           |
| `NavigationViewContentGridCornerRadius`                       | **_REMOVED_** | 8,0,0,0                     |
| `TopNavigationViewItemOnOverflowExpandChevronPadding`         | **_REMOVED_** | 12,0                        |
| `TopNavigationViewItemOnOverflowExpandChevronMargin`          | **_REMOVED_** | -4,0,-8,0                   |
| `TopNavigationViewItemOnOverflowNoIconContentPresenterMargin` | **_REMOVED_** | 16,0,20,0                   |
| `TopNavigationViewItemOnOverflowContentPresenterMargin`       | **_REMOVED_** | 12,0,20,0                   |
| `TopNavigationViewItemContentOnlyExpandChevronMargin`         | **_REMOVED_** | -12,0,0,0                   |
| `TopNavigationViewItemIconOnlyExpandChevronMargin`            | **_REMOVED_** | 0                           |
| `TopNavigationViewItemExpandChevronMargin`                    | **_REMOVED_** | -16,0,0,0                   |
| `NavigationViewItemExpandChevronMargin`                       | **_REMOVED_** | 0,0,-14,0                   |
| `TopNavigationViewItemContentOnlyContentPresenterMargin`      | **_REMOVED_** | 12,0                        |
| `TopNavigationViewItemContentPresenterMargin`                 | **_REMOVED_** | 8,-1,12,-1                  |
| `NavigationViewCompactItemContentPresenterMargin`             | **_REMOVED_** | 0                           |
| `NavigationViewItemContentPresenterMargin`                    | **_REMOVED_** | 4,-1,8,-1                   |
| `TopNavigationViewOverflowButtonMargin`                       | **_REMOVED_** | 0                           |
| `TopNavigationViewItemSeparatorMargin`                        | **_REMOVED_** | 3,0,4,0                     |
| `NavigationViewCompactItemSeparatorMargin`                    | **_REMOVED_** | 0,3,0,4                     |
| `NavigationViewItemSeparatorMargin`                           | **_REMOVED_** | 0,3,0,4                     |
| `TopNavigationViewItemMargin`                                 | **_REMOVED_** | 0                           |
| `NavigationViewItemMargin`                                    | **_REMOVED_** | 0                           |
| `NavigationViewPaneTitlePresenterMargin`                      | **_REMOVED_** | 8,4,0,0                     |
| `TopNavigationViewContentMargin`                              | **_REMOVED_** | 0                           |
| `NavigationViewMinimalContentMargin`                          | **_REMOVED_** | 0                           |
| `NavigationViewContentMargin`                                 | **_REMOVED_** | 0                           |
| `NavigationViewContentPresenterMargin`                        | **_REMOVED_** | 0                           |
| `NavigationViewHeaderMargin`                                  | **_REMOVED_** | 56,44,0,0                   |
| `NavigationViewBorderThickness`                               | **_REMOVED_** | 1                           |
| `TopNavigationViewTopNavGridMargin`                           | **_REMOVED_** | 4,0                         |
| `TopNavigationViewContentGridBorderThickness`                 | **_REMOVED_** | 0,1,0,0                     |
| `NavigationViewMinimalContentGridBorderThickness`             | **_REMOVED_** | 0,1,0,0                     |
| `NavigationViewContentGridBorderThickness`                    | **_REMOVED_** | 1,1,0,0                     |
| `NavigationViewPaneContentGridMargin`                         | **_REMOVED_** | -1,3                        |
| `NavigationViewButtonHolderGridMargin`                        | **_REMOVED_** | 0                           |
| `NavigationViewMinimalHeaderMargin`                           | **_REMOVED_** | -24,44,0,0                  |
| `TopNavigationViewItemInnerHeaderMargin`                      | **_REMOVED_** | 12,0                        |
| `NavigationViewItemInnerHeaderMargin`                         | **_REMOVED_** | 16,0                        |
| `NavigationViewItemButtonMargin`                              | **_REMOVED_** | 12,0                        |
| `NavigationViewItemOnLeftIconBoxMargin`                       | **_REMOVED_** | 3                           |
| `NavigationViewItemBorderThickness`                           | **_REMOVED_** | 1                           |
| `NavigationViewToggleBorderThickness`                         | **_REMOVED_** | 0                           |
| `TopNavigationViewItemSeparatorWidth`                         | **_REMOVED_** | 1                           |
| `NavigationViewItemSeparatorHeight`                           | **_REMOVED_** | 1                           |
| `NavigationViewSelectionIndicatorRadius`                      | **_REMOVED_** | 2                           |
| `NavigationViewSelectionIndicatorHeight`                      | **_REMOVED_** | 24                          |
| `NavigationViewSelectionIndicatorWidth`                       | **_REMOVED_** | 3                           |
| `NavigationViewItemOnLeftIconBoxHeight`                       | **_REMOVED_** | 24                          |
| `NavigationViewPaneHeaderRowMinHeight`                        | **_REMOVED_** | 56                          |
| `NavigationViewItemOnLeftMinHeight`                           | **_REMOVED_** | 56                          |
| `TopNavigationViewSettingsButtonHeight`                       | **_REMOVED_** | 40                          |
| `TopNavigationViewSettingsButtonWidth`                        | **_REMOVED_** | 40                          |
| `TopNavigationViewOverflowButtonHeight`                       | **_REMOVED_** | 40                          |
| `TopNavigationViewOverflowButtonWidth`                        | **_REMOVED_** | 40                          |
| `TopNavigationViewPaneCustomContentMinWidth`                  | **_REMOVED_** | 80                          |
| `NavigationViewAutoSuggestAreaHeight`                         | **_REMOVED_** | 40                          |
| `NavigationViewTopPaneHeight`                                 | **_REMOVED_** | 48                          |
| `NavigationViewIconBoxWidth`                                  | **_REMOVED_** | 40                          |
| `NavigationViewCompactPaneLength`                             | **_REMOVED_** | 80                          |
| `PaneToggleButtonWidth`                                       | **_REMOVED_** | 80                          |
| `PaneToggleButtonHeight`                                      | **_REMOVED_** | 56                          |
| `TopNavigationViewAutoSuggestBoxMargin`                       | **_REMOVED_** | 4,0                         |
| `NavigationViewAutoSuggestBoxMargin`                          | **_REMOVED_** | 16,0                        |
| `MaterialNavigationViewItemRippleFeedback`                    | **_REMOVED_** | `PrimaryPressedBrush`       |
| `MaterialNavigationViewItemBackgroundDisabled`                | **_REMOVED_** | `OnSurfaceDisabledLowBrush` |
| `MaterialNavigationViewItemBackgroundPointerOver`             | **_REMOVED_** | `PrimaryHoverBrush`         |
| `MaterialNavigationViewItemBackgroundPressed`                 | **_REMOVED_** | `PrimaryPressedBrush`       |
| `MaterialNavigationViewItemBackgroundSelected`                | **_REMOVED_** | `PrimarySelectedBrush`      |
| `MaterialNavigationItemContentMarginWithoutIcon`              | **_REMOVED_** | 0                           |
| `MaterialNavigationItemContentMargin`                         | **_REMOVED_** | 12,0,0,0                    |
| `MaterialNavigationItemIconLength`                            | **_REMOVED_** | 24                          |
| `MaterialNavigationItemLeftMargin`                            | **_REMOVED_** | 12,0                        |
| `MaterialNavigationViewItemCornerRadiusLeftOnly`              | **_REMOVED_** | 28,0,0,28                   |
| `MaterialNavigationViewItemCornerRadius`                      | **_REMOVED_** | 28                          |
| `MaterialNavigationItemHeight`                                | **_REMOVED_** | 56                          |
| `MaterialNavigationViewButtonRippleFeedback`                  | **_REMOVED_** | `PrimaryPressedBrush`       |
| `MaterialNavigationViewButtonBackgroundPointerOver`           | **_REMOVED_** | `PrimaryHoverBrush`         |
| `MaterialNavigationViewButtonBackgroundPressed`               | **_REMOVED_** | `PrimaryPressedBrush`       |
| `MaterialNavigationViewButtonForegroundDisabled`              | **_REMOVED_** | `OnSurfaceDisabledLowBrush` |
| `MaterialNavigationViewButtonMarginWhenStackedVertically`     | **_REMOVED_** | 12,0                        |
| `MaterialNavigationViewButtonIconSymbolFontSize`              | **_REMOVED_** | 24                          |
| `MaterialNavigationViewButtonIconLength`                      | **_REMOVED_** | 24                          |
| `MaterialNavigationViewButtonCornerRadius`                    | **_REMOVED_** | 28                          |
| `MaterialNavigationViewButtonWidth`                           | **_REMOVED_** | 56                          |
| `MaterialNavigationViewContentGridCornerRadius`               | **_REMOVED_** | 14,0,0,14                   |
| `MaterialNavigationViewSplitViewCornerRadius`                 | **_REMOVED_** | 0,14,14,0                   |
| `MaterialNavigationViewPaneBackground`                        | **_REMOVED_** | `SurfaceBrush`              |
| `MaterialNavigationViewBackground`                            | **_REMOVED_** | `SurfaceBrush`              |

#### PasswordBox

| Old Key                                          | New Key       | Value                                                                                                                                                                                                                                                                                         |
| ------------------------------------------------ | ------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `MaterialDisabledOutlinedPasswordBoxBorderBrush` | **_REMOVED_** | OnSurfaceColor\*0.12                                                                                                                                                                                                                                                                          |
| `MaterialRevealGlyphPathData`                    | **_REMOVED_** | `M11 0.5C6 0.5 1.73 3.61 0 8C1.73 12.39 6 15.5 11 15.5C16 15.5 20.27 12.39 22 8C20.27 3.61 16 0.5 11 0.5ZM11 13C8.24 13 6 10.76 6 8C6 5.24 8.24 3 11 3C13.76 3 16 5.24 16 8C16 10.76 13.76 13 11 13ZM11 5C9.34 5 8 6.34 8 8C8 9.66 9.34 11 11 11C12.66 11 14 9.66 14 8C14 6.34 12.66 5 11 5Z` |

#### PipsPager

| Old Key                                                | New Key       | Value                                                                                                                                                                                                                                        |
| ------------------------------------------------------ | ------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `MaterialPipsPagerNormalEllipseSize`                   | **_REMOVED_** | 8                                                                                                                                                                                                                                            |
| `MaterialPipsPagerSelectedEllipseSize`                 | **_REMOVED_** | 8                                                                                                                                                                                                                                            |
| `MaterialPipsPagerNavigationVisualStatesEllipseHeight` | **_REMOVED_** | 12                                                                                                                                                                                                                                           |
| `MaterialPipsPagerNavigationVisualStatesEllipseWidth`  | **_REMOVED_** | 12                                                                                                                                                                                                                                           |
| `MaterialPipsPagerNavigationButtonWidth`               | **_REMOVED_** | 40                                                                                                                                                                                                                                           |
| `MaterialPipsPagerNavigationButtonHeight`              | **_REMOVED_** | 40                                                                                                                                                                                                                                           |
| `MaterialPipsPagerNextPageButtonData`                  | **_REMOVED_** | `M4.66319 5.67785C4.36844 6.10738 3.63156 6.10738 3.33681 5.67785L0.103738 0.966444C-0.191015 0.536913 0.177425 6.83871e-07 0.766931 6.32335e-07L7.23307 6.70473e-08C7.82257 1.55111e-08 8.19101 0.536912 7.89626 0.966443L4.66319 5.67785Z` |
| `MaterialPipsPagerPreviousPageButtonData`              | **_REMOVED_** | `M3.33681 0.322148C3.63156 -0.107383 4.36844 -0.107382 4.66319 0.322148L7.89626 5.03356C8.19101 5.46309 7.82257 6 7.23307 6L0.766932 6C0.177427 6 -0.191014 5.46309 0.103739 5.03356L3.33681 0.322148Z`                                      |
| `MaterialPipsPagerNavigationButtonBorderThickness`     | **_REMOVED_** | 0                                                                                                                                                                                                                                            |
| `MaterialPipsPagerButtonBorderThickness`               | **_REMOVED_** | 0                                                                                                                                                                                                                                            |
| `MaterialPipsPagerVerticalOrientationButtonHeight`     | **_REMOVED_** | 12                                                                                                                                                                                                                                           |
| `MaterialPipsPagerVerticalOrientationButtonWidth`      | **_REMOVED_** | 12                                                                                                                                                                                                                                           |
| `MaterialPipsPagerHorizontalOrientationButtonHeight`   | **_REMOVED_** | 12                                                                                                                                                                                                                                           |
| `MaterialPipsPagerHorizontalOrientationButtonWidth`    | **_REMOVED_** | 12                                                                                                                                                                                                                                           |

#### ProgressBar

| Old Key                       | New Key       | Value |
| ----------------------------- | ------------- | ----- |
| `MaterialProgressBarHeight`   | **_REMOVED_** | 4     |
| `MaterialProgressBarMinWidth` | **_REMOVED_** | 250   |

#### ProgressRing

| Old Key                                | New Key       | Value                                                                    |
| -------------------------------------- | ------------- | ------------------------------------------------------------------------ |
| `M3MaterialIndeterminateAnimation_Uno` | **_REMOVED_** | `embedded://Uno.Material/Uno.Material.Assets.MaterialIndeterminate.json` |
| `M3MaterialDeterminateAnimation_Uno`   | **_REMOVED_** | `embedded://Uno.Material/Uno.Material.Assets.MaterialDeterminate.json`   |
| `M3MaterialIndeterminateAnimation_Win` | **_REMOVED_** | `ms-appx:///Uno.Material/Assets/MaterialIndeterminate.json`              |
| `M3MaterialDeterminateAnimation_Win`   | **_REMOVED_** | `ms-appx:///Uno.Material/Assets/MaterialDeterminate.json`                |

#### RadioButton

| Old Key                 | New Key       | Value |
| ----------------------- | ------------- | ----- |
| `RadioBorderThickness`  | **_REMOVED_** | 2     |
| `RadioCheckAreaSize`    | **_REMOVED_** | 20    |
| `RadioStatesAreaSize`   | **_REMOVED_** | 40    |
| `RadioStatesAreaLength` | **_REMOVED_** | 40    |

#### Slider

| Old Key                                 | New Key       | Value                                          |
| --------------------------------------- | ------------- | ---------------------------------------------- |
| `MaterialSliderThumbBackgroundDisabled` | **_REMOVED_** | `SystemControlDisabledChromeDisabledHighBrush` |
| `MaterialSliderInlineTickBarFill`       | **_REMOVED_** | `SystemControlBackgroundAltHighBrush`          |
| `MaterialSliderTickBarFillDisabled`     | **_REMOVED_** | `SystemControlDisabledBaseMediumLowBrush`      |
| `MaterialSliderTickBarFill`             | **_REMOVED_** | `OnSecondaryLowBrush`                          |
| `MaterialSliderTrackBrush`              | **_REMOVED_** | `MaterialSliderTrackColor`                     |

#### TextBox

| Old Key                                      | New Key       | Value                                                                                                                                                                                                                                                                                                  |
| -------------------------------------------- | ------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| `MaterialDisabledOutlinedTextBoxBorderBrush` | **_REMOVED_** | OnSurfaceColor\*0.12                                                                                                                                                                                                                                                                                   |
| `M3ClearGlyphPathData`                       | **_REMOVED_** | `M10 0C4.47 0 0 4.47 0 10C0 15.53 4.47 20 10 20C15.53 20 20 15.53 20 10C20 4.47 15.53 0 10 0ZM10 18C5.59 18 2 14.41 2 10C2 5.59 5.59 2 10 2C14.41 2 18 5.59 18 10C18 14.41 14.41 18 10 18ZM10 8.59L13.59 5L15 6.41L11.41 10L15 13.59L13.59 15L10 11.41L6.41 15L5 13.59L8.59 10L5 6.41L6.41 5L10 8.59Z` |

#### ToggleButton

| Old Key                                    | New Key       | Value            |
| ------------------------------------------ | ------------- | ---------------- |
| `MaterialToggleButtonPadding`              | **_REMOVED_** | 16,8             |
| `MaterialToggleButtonBorderRadius`         | **_REMOVED_** | 4                |
| `MaterialToggleButtonForegroundThemeBrush` | **_REMOVED_** | `OnSurfaceBrush` |
| `MaterialToggleButtonTextLabelBrush`       | **_REMOVED_** | `PrimaryColor`   |

#### ToggleSwitch

| Old Key                                    | New Key       | Value                                 |
| ------------------------------------------ | ------------- | ------------------------------------- |
| `MaterialPrimaryVariantLowThumbColorBrush` | **_REMOVED_** | `MaterialPrimaryVariantLowThumbColor` |
| `MaterialToggleSwitchOnLowBackgroundBrush` | **_REMOVED_** | `OnSurfaceSelectedBrush`              |
| `MaterialToggleSwitchOnLowButtonBrush`     | **_REMOVED_** | `OnSurfaceSelectedBrush`              |
| `MaterialToggleSwitchOffBackgroundBrush`   | **_REMOVED_** | `OnSurfaceLowBrush`                   |
| `MaterialToggleSwitchOffButtonBrush`       | **_REMOVED_** | `OnPrimaryBrush`                      |
| `MaterialToggleSwitchOnBackgroundBrush`    | **_REMOVED_** | `PrimaryVariantLightBrush`            |
| `MaterialToggleSwitchOnButtonBrush`        | **_REMOVED_** | `PrimaryBrush`                        |
| `MaterialToggleSwitchHeaderMargin`         | **_REMOVED_** | 0,0,12,0                              |

## Upgrading to Uno.Material v2

Starting with version 2.0.0 of the [Uno.Material](https://www.nuget.org/packages/Uno.Material/2.0.0) and [Uno.Material.WinUI](https://www.nuget.org/packages/Uno.Material.WinUI/2.0.0) packages, users can now take advantage of the new [Material Design 3](https://m3.material.io/) design system from Google.
Along with the new Material Design 3 styles, our Uno.Material NuGet packages will continue to support the previous Material Design 2 styles. In order to achieve this backward compatibility, we have had to make some changes to the way Uno.Material is initialized within your `App.xaml`.

> [!NOTE]
> In order to avoid any confusion going forward in this article, we will be referring to the new collection of Material Design 3 styles as the "v2" styles and the previous collection of Material Design 2 styles will be referred to as the "v1" styles.

There are two available paths once you have updated to the new Uno.Material v2 package:

- Continue to keep using the v1 styles; or,
- Migrate app to reference the new v2 styles

### Continue Using v1 Styles

> [!WARNING]
> In order to continue using the v1 styles, some changes are required in your `App.xaml`.

The Uno.Material v2 NuGet package contains both sets of v1 and v2 styles. Within your `App.xaml`, you will need to replace the references to `MaterialColors` and `MaterialResources` with `MaterialColorsV1` and `MaterialResourcesV1`. `MaterialFonts` remains unchanged.

### Migrating to v2 Styles

Both `MaterialColors` and `MaterialResources` will now always initialize the latest version of the Material styles. It is also possible to directly reference the `MaterialColorsV2` and `MaterialResourcesV2` ResourceDictionaries if needed.

The v2 styles introduce a new naming system for its resource keys. Refer to the [Material Styles Matrix](xref:Uno.Themes.Material.Styles) for the updated style keys. In addition to the new style keys, the Uno.Material color palette and text resources have also been updated to align with the [Material Design 3 Color System](https://m3.material.io/styles/color/the-color-system/key-colors-tones) and the [Material Design 3 Typography Guidelines](https://m3.material.io/styles/typography/type-scale-tokens).

#### Color Update

A new color palette has been created for v2, meaning any color palette overrides ResourceDictionary in your app must be updated with the new resource keys. An example of the new color palette can be seen in the new [Uno.Material default palette](https://github.com/unoplatform/Uno.Themes/blob/master/src/library/Uno.Themes/Styles/Applications/Common/SharedColorPalette.xaml#L4). For more information on the updated colors, you can refer to the "Colors and Themes" section of the [Material 3 Migration Guide](https://material.io/blog/migrating-material-3).

> [!NOTE]
> As of v2, the Brush resources have been relocated to `ThemeDictionaries`. To reference these Brush resources, use the `ThemeResource` binding.
> More information on theme resources can be found in [XAML theme resources documentation](https://learn.microsoft.com/windows/apps/design/style/xaml-theme-resources).

#### Typography Updates

Text styles have also been modified in v2. There is no 1-to-1 mapping between v1 and v2 text styles in terms of font-sizes and usages. The "Typography" section of the [Material 3 Migration Guide](https://material.io/blog/migrating-material-3) can be helpful for choosing the right style.

Below is a table that is not a strict guideline, but, is provided to you as a suggestion of mapping text styles from v1 to v2:

| Previous Style       | New Style                 |
| -------------------- | ------------------------- |
| `MaterialHeadline1`  | `MaterialDisplaySmall`    |
| `MaterialHeadline2`  | `MaterialHeadlineLarge`   |
| `MaterialHeadline3`  | `MaterialHeadlineMedium`  |
| `MaterialHeadline4`  | `MaterialHeadlineSmall`   |
| `MaterialHeadline5`  | `MaterialTitleLarge`      |
| `MaterialSubtitle1`  | `MaterialTitleMedium`     |
| `MaterialSubtitle2`  | `MaterialTitleSmall`      |
| `MaterialBody1`      | `MaterialBodyLarge`       |
| `MaterialBody2`      | `MaterialBodyMedium`      |
| `MaterialCaption`    | `MaterialBodySmall`       |
| `MaterialButtonText` | `MaterialLabelLarge`      |
| `MaterialOverline`   | `MaterialLabelMedium`     |
| N/A                  | `MaterialLabelSmall`      |
| N/A                  | `MaterialLabelExtraSmall` |
| N/A                  | `MaterialCaptionLarge`    |
| N/A                  | `MaterialCaptionMedium`   |
| N/A                  | `MaterialCaptionSmall`    |
| N/A                  | `MaterialDisplayLarge`    |
| N/A                  | `MaterialDisplayMedium`   |

#### Notable Style Key Changes

| Control        | Previous Style Key              | New Style Key                   |
| -------------- | ------------------------------- | ------------------------------- |
| `Button`       | `MaterialButtonIconStyle`       | `MaterialIconButtonStyle`       |
| `Button`       | `MaterialContainedButtonStyle`  | `MaterialFilledButtonStyle`     |
| `ToggleButton` | `MaterialToggleButtonIconStyle` | `MaterialIconToggleButtonStyle` |

#### Notable Package Changes

| Namespace                | Previous Package          | New Package    |
| ------------------------ | ------------------------- | -------------- |
| `ControlExtensions.Icon` | `Uno.Material.Extensions` | `Uno.Material` |
| `Ripple`                 | `Uno.Material.Controls`   | `Uno.Material` |

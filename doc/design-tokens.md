---
uid: Uno.Themes.DesignTokens
---

# Design Tokens & Override Surface

Uno.Themes exposes **shared design tokens** — semantic XAML resources for typography, spacing, shape (corner radius), and density (control height / icon size). An override affects the templates that consume that token. Material and Simple consume many tokens directly or through control-specific resources. Fluent exposes the tokens for app content, but its built-in templates use native Fluent keys; only selected theme properties are translated to those keys. See [Semantic Styles](semantic-styles.md#override-compatibility) for current compatibility gaps.

## Token Categories

### Typography

A single theme property, `DefaultFontFamily`, generates all type-scale family keys. The corresponding resource token is:

| Key                 | Default                                                       | Role             |
|---------------------|---------------------------------------------------------------|------------------|
| `DefaultFontFamily` | Segoe UI (Material: Roboto, Simple: Inter, Cupertino: SF Pro, Fluent: the platform default via `ContentControlThemeFontFamily`) | Every type scale |

Per-scale variation is expressed through the `*FontWeight` tokens, not through separate font
families: the root points at a single family whose weights resolve from one reference (a variable
font, or a font with a [font manifest](https://platform.uno/docs/articles/features/custom-fonts.html#variable-fonts-and-font-manifest)
on platforms without variable-font support).

Cupertino has no semantic type scale: its control styles consume `CupertinoFontFamily`, an alias of the root, and that remains the key to override there — see [Change Default Font](cupertino-getting-started.md#change-default-font).

> [!IMPORTANT]
> **Breaking change**: the former `TypefacePlain` / `TypefaceBrand` token pair (and Simple's
> `SimpleFontFamily` and per-weight `SimpleRegular/Medium/SemiBold/BoldFontFamily` keys) have been removed. Override
> `DefaultFontFamily` instead; per-scale weight nuance is carried by the `*FontWeight` tokens.

The root token is also settable as a `DefaultFontFamily` property on the theme — see [Typography Font Swap](#typography-font-swap).

Per-scale keys follow the pattern `{Role}{Size}FontFamily`, `{Role}{Size}FontSize`, `{Role}{Size}FontWeight`, `{Role}{Size}CharacterSpacing` — for example `DisplayLargeFontFamily`, `BodyMediumFontSize`.

Character-spacing availability varies by slot; the portable keys are listed in [Semantic Typography](semantic-styles.md#typography). Family, size, and character-spacing resources have types `FontFamily`, `double`, and `int`. Weight resources are declared as strings such as `Normal` or `SemiBold`, converted when applied to `FontWeight` setters.

### Spacing

The spacing scale is linear, on an 8 px base: `Space100` = 8, and `Space{n}` is always `DefaultSpacing × n / 100`. Besides the whole steps from 0 to 9×, it has 0.25×, 0.5×, 0.75×, 1.25×, 1.5×, 2.5×, 12× and 20×.

Use spacing tokens for padding, gaps and margins only. Control sizes (boxes, thumbs, tracks, fixed-size buttons) use fixed tokens such as `IconSize*` and `ControlHeight*`, so they don't change with `DefaultSpacing`.

| Key         | Value (px) | Thickness Key        |
|-------------|------------|----------------------|
| `Space0`    | 0          | `Space0Thickness`    |
| `Space025`  | 2          | `Space025Thickness`  |
| `Space050`  | 4          | `Space050Thickness`  |
| `Space075`  | 6          | `Space075Thickness`  |
| `Space100`  | 8          | `Space100Thickness`  |
| `Space125`  | 10         | `Space125Thickness`  |
| `Space150`  | 12         | `Space150Thickness`  |
| `Space200`  | 16         | `Space200Thickness`  |
| `Space250`  | 20         | `Space250Thickness`  |
| `Space300`  | 24         | `Space300Thickness`  |
| `Space400`  | 32         | `Space400Thickness`  |
| `Space500`  | 40         | `Space500Thickness`  |
| `Space600`  | 48         | `Space600Thickness`  |
| `Space700`  | 56         | `Space700Thickness`  |
| `Space800`  | 64         | `Space800Thickness`  |
| `Space900`  | 72         | `Space900Thickness`  |
| `Space1200` | 96         | `Space1200Thickness` |
| `Space2000` | 160        | `Space2000Thickness` |

The steps `Space0` through `Space900` also have directional `Thickness` companions, named after the step:

| Suffix                | Value for step N |
|-----------------------|------------------|
| `HorizontalThickness` | `N,0,N,0`        |
| `VerticalThickness`   | `0,N,0,N`        |
| `TopThickness`        | `0,N,0,0`        |
| `BottomThickness`     | `0,0,0,N`        |
| `LeftThickness`       | `N,0,0,0`        |
| `RightThickness`      | `0,0,N,0`        |

For example, `Space200HorizontalThickness` is `16,0,16,0` at the default base. The larger steps (`Space1200` and `Space2000`) have only the uniform `Thickness` companion.

#### Migrating from the 4-based scale

The base used to be 4, so every `Space*` key had half its current value. To keep a value you used directly, use the key at half the number:

| Previous key | Value (px) | Current key |
|--------------|------------|-------------|
| `Space050`   | 2          | `Space025`  |
| `Space100`   | 4          | `Space050`  |
| `Space150`   | 6          | `Space075`  |
| `Space200`   | 8          | `Space100`  |
| `Space300`   | 12         | `Space150`  |
| `Space400`   | 16         | `Space200`  |
| `Space500`   | 20         | `Space250`  |
| `Space600`   | 24         | `Space300`  |
| `Space800`   | 32         | `Space400`  |
| `Space1200`  | 48         | `Space600`  |
| `Space1600`  | 64         | `Space800`  |
| `Space2400`  | 96         | `Space1200` |
| `Space4000`  | 160        | `Space2000` |

If you set `DefaultSpacing="4"` to get the default spacing, remove it or set `DefaultSpacing="8"`.

For variants `0`, `050`, `100`, `150`, `200`, `300`, `400`, `500`, `600`, and `800`, the generator also provides `HorizontalThickness`, `VerticalThickness`, `TopThickness`, `BottomThickness`, `LeftThickness`, and `RightThickness` companions. For example, `Space200HorizontalThickness` is `(8,0,8,0)` at default spacing. Larger variants provide only the uniform `Thickness` companion. A scalar override such as `Space200` does not recompute these separate resources; override each consumed companion or set the theme property to regenerate the scale.

### Shape (Corner Radius)

| Key          | Value (px) | CornerRadius Key         |
|--------------|------------|--------------------------|
| `Radius0`    | 0          | `Radius0CornerRadius`    |
| `Radius050`  | 2          | `Radius050CornerRadius`  |
| `Radius100`  | 4          | `Radius100CornerRadius`  |
| `Radius200`  | 8          | `Radius200CornerRadius`  |
| `Radius300`  | 12         | `Radius300CornerRadius`  |
| `Radius400`  | 16         | `Radius400CornerRadius`  |
| `Radius500`  | 20         | `Radius500CornerRadius`  |
| `Radius700`  | 28         | `Radius700CornerRadius`  |

Every step also has directional `CornerRadius` companions, for shapes rounded on one side only:

| Suffix                | Value     | Example                        |
|-----------------------|-----------|--------------------------------|
| `TopCornerRadius`     | `r,r,0,0` | `Radius100TopCornerRadius`     |
| `LeftCornerRadius`    | `r,0,0,r` | `Radius100LeftCornerRadius`    |
| `BottomCornerRadius`  | `0,0,r,r` | `Radius100BottomCornerRadius`  |
| `TopLeftCornerRadius` | `r,0,0,0` | `Radius200TopLeftCornerRadius` |

#### Pills and circles

A fully rounded shape needs a radius of half its shorter side, which a token can't know. Set it from the element's size:

- **Pill:** half the height. A 120 × 32 badge takes `CornerRadius="16"`.
- **Circle:** half the side. A 48 × 48 avatar takes `CornerRadius="24"`.

Don't use a very large radius instead. When a radius doesn't fit, WinUI and Uno shrink it along each edge separately, so a 9999 radius on a 120 × 32 element becomes 60 × 16, and the element is drawn as an ellipse. It is only a circle when the element is square.

> [!WARNING]
> `RadiusFull` (9999) and `RadiusFullCornerRadius` are deprecated, along with Simple's `SimpleRadiusFull` / `SimpleRadiusFullCornerRadius` aliases. They still resolve to 9999, so existing apps keep working, but they draw an ellipse on anything wider than it is tall. Use the radii above instead.

#### Size-capped radii

The shape scale grows with `DefaultCornerRadius`, but a control's size does not. A step that suits a 40px control at the default of 4 would pass half its height at 8 or 16 and turn it into an ellipse. So the default styles read the radius of a fixed-size control as `min(step, cap)`, where the cap comes from that size:

- **Pills** (Material `Button`, `NavigationViewItem`, switch tracks, Simple `AutoSuggestBox`): half the height.
- **Small controls with an identity** (`CheckBox`, square `PersonPicture`, FABs): about a quarter of the smallest side, so a `CheckBox` never looks like a `RadioButton`.
- **Other fixed-height controls** (Simple buttons, text inputs, pickers, list and menu items): a quarter of the height.
- **Containers** (`ContentDialog`, flyouts, menus, `CalendarView`): a fixed maximum that keeps the content inside the rounded corner.

Every cap is at least the value at the default of 4, so the default look is unchanged, and `DefaultCornerRadius="0"` still makes every one of these controls square.

The capped values are generated from `DefaultCornerRadius` as `SimpleShape*` and `MaterialShape*` resources, and the per-control keys (`SimpleButtonCornerRadius`, `MaterialFabCornerRadius`, `ButtonCornerRadius`, …) alias them. To give one of these controls a radius outside its cap, override its own key.

### Density

| Key                        | Default Value (px) |
|----------------------------|--------------------|
| `ControlHeightSmall`       | 32                 |
| `ControlHeightMedium`      | 40                 |
| `ControlHeightMediumLarge` | 44                 |
| `ControlHeightLarge`       | 48                 |
| `TouchTargetMinSize`       | 48                 |
| `IconSizeSmall`            | 16                 |
| `IconSizeMedium`           | 24                 |
| `IconSizeLarge`            | 32                 |

### Opacity

The state-overlay opacities (`HoverOpacity`, `FocusedOpacity`, `PressedOpacity`, `DraggedOpacity`, `SelectedOpacity`, `MediumOpacity`, `LowOpacity`, `DisabledOpacity`) are shared tokens too: they are declared once in the shared color palette (`SharedColorPalette.xaml`) that every theme merges, and the state brushes (`PrimaryHoverBrush`, `OnSurfacePressedBrush`, …) take their opacity from them. See [Opacities](material-colors.md#opacities) for the values.

## Overriding Tokens

### Via Scalar Properties

Set `DefaultCornerRadius` (shape) or `DefaultSpacing` (spacing) on the theme to generate an entire scale from a single base value:

```xml
<!-- App.xaml -->
<MaterialTheme DefaultCornerRadius="4" DefaultSpacing="6" />
```

This generates all `Radius*` / `Space*` tokens as multiples of the base value. The same properties are available on `SimpleTheme` and `FluentTheme`. Fluent's native templates do not consume `Space*`, so changing `DefaultSpacing` or `DefaultDensity` changes semantic resources and app content that uses them, but does not resize stock Fluent control padding.

Use finite, non-negative values. Invalid `DefaultSpacing` values fall back to 4. `DefaultCornerRadius` currently lacks that validation in the shared generator: invalid values can enter the semantic shape tokens, while Fluent's native-radius adapter ignores them.

For spacing, the [density mode](#density-modes) (`DefaultDensity`) composes with the base unit rather than replacing it: the effective spacing base is `DefaultSpacing × density factor` (`Compact` ×0.75, `Regular` ×1, `Comfy` ×1.25). With the default base of 8, the modes yield 6 / 8 / 10. A non-finite (`NaN`, infinity) or negative `DefaultSpacing` is treated as unset and falls back to the default base of 8.

> [!NOTE]
> `DefaultCornerRadius`, `DefaultSpacing`, and `DefaultDensity` are **runtime-settable**. Assigning one regenerates the `Radius*` / `Space*` token resources, and controls created afterwards pick the new scale up through their styles.
>
> Controls **already on screen** keep the values they resolved when they loaded: these tokens are `CornerRadius` / `Thickness` / `double` **values**, so unlike a seed color — whose brushes are live instances the theme rewrites in place, see [Runtime Seed Color Changes](seed-colors.md#runtime-seed-color-changes) — there is nothing to mutate. Their styles read the tokens through `{ThemeResource}`, so a theme-change pass re-resolves them: toggle the root element's `RequestedTheme` away from its `ActualTheme` and back, or recreate the root content.

To change a scale measure from code, get the application's theme and assign the property:

```csharp
using Uno.Themes;

if (Application.Current.GetTheme() is { } theme)
{
    theme.DefaultSpacing = 6;
    theme.DefaultDensity = Density.Compact;
}
```

`GetTheme()` returns the first `BaseTheme` (`MaterialTheme`, `SimpleTheme`, …) merged into the application's resources, or `null` when there is none.

### Via Lightweight Styling

To override individual tokens without changing the whole scale, use standard XAML resource overrides at any level:

```xml
<Page.Resources>
    <x:Double x:Key="Space200">12</x:Double>
    <Thickness x:Key="Space200Thickness">12</Thickness>
    <CornerRadius x:Key="Radius200CornerRadius">10</CornerRadius>
</Page.Resources>
```

> [!NOTE]
> Overriding a `Radius*` token does not reach the controls whose radius is [capped by their size](#size-capped-radii): those values are generated from `DefaultCornerRadius`. Override the control's own key instead, for example `SimpleButtonCornerRadius` or `MaterialFabCornerRadius`.

### Properties Reference

| Property              | Type         | Description                                                                                                                                 |
|-----------------------|--------------|---------------------------------------------------------------------------------------------------------------------------------------------|
| `DefaultCornerRadius` | `double`     | Base corner radius unit (default 4); generates the full `Radius*` scale. Invalid values fall back to 4. Runtime-settable. Under `FluentTheme` it also re-points the platform `ControlCornerRadius` / `OverlayCornerRadius` tokens the built-in templates read.                   |
| `DefaultSpacing`      | `double`     | Base spacing unit (default 8); generates the full `Space*` scale, scaled by the `DefaultDensity` mode. Runtime-settable.                    |
| `DefaultDensity`      | `Density`    | Density mode that scales the spacing base unit (`Compact` ×0.75, `Regular` ×1, `Comfy` ×1.25). Runtime-settable.                            |
| `DefaultFontFamily`   | `FontFamily` | The font the type scale is generated from: the `DefaultFontFamily` token and every `*FontFamily` key derived from it. Runtime-settable.     |

These properties are defined on `BaseTheme` and inherited by `MaterialTheme`, `SimpleTheme`, `FluentTheme`, and the Material/Simple toolkit wrappers (`MaterialToolkitTheme`, `SimpleToolkitTheme`). All four properties regenerate their tokens when assigned at runtime; content reading those tokens through `{ThemeResource}` re-resolves on a theme-change pass — see the note above and [Typography Font Swap](#typography-font-swap). Fluent maps an explicitly set `DefaultCornerRadius` to `ControlCornerRadius` and twice that value to `OverlayCornerRadius`, and maps `DefaultFontFamily` to `ContentControlThemeFontFamily`. Other platform-specific measurements remain native Fluent resources. The color configuration on the separate `Colors` property (`ThemeColors`) changes live - see [Seed Color Palette](seed-colors.md).

### Density Modes

The `DefaultDensity` property controls the density of spacing-token consumers.
It is a *mode*, not a value: it scales the `DefaultSpacing` base unit (effective base = `DefaultSpacing × factor`), adjusting padding and margins (Space* tokens) while keeping control heights and icon sizes constant. The two axes are orthogonal — a branded base unit and a density mode compose freely. The fixed tokens (`ControlHeight*`, `IconSize*`, `TouchTargetMinSize`) never change across density modes.

| DefaultDensity      | Factor | Base at default spacing (8) | Feel                               |
|---------------------|:------:|:---------------------------:|------------------------------------|
| `Compact`           | ×0.75  |              6              | Tighter padding for data-dense UIs |
| `Regular` (default) |   ×1   |              8              | Balanced spacing                   |
| `Comfy`             | ×1.25  |             10              | More generous padding              |

```xml
<!-- App.xaml — Material with compact density -->
<MaterialTheme xmlns="using:Uno.Material" DefaultDensity="Compact" />

<!-- App.xaml — Simple: branded 6px base unit in comfortable mode (effective base 7.5) -->
<SimpleTheme xmlns="using:Uno.Simple" DefaultSpacing="6" DefaultDensity="Comfy" />
```

Switching it at runtime regenerates the `Space*` tokens; controls created afterwards use them, and controls already on screen re-resolve on a theme-change pass — see [Via Scalar Properties](#via-scalar-properties).

### Typography Font Swap

To change the font for an entire app, set one property on the theme:

```xml
<!-- App.xaml -->
<MaterialTheme DefaultFontFamily="ms-appx:///Fonts/MyFont.ttf#MyFont" />
```

That one value generates the `DefaultFontFamily` token and every type-scale `FontFamily` key
derived from it (`DisplayLargeFontFamily`, `BodyMediumFontFamily`, …), so nothing has to be
overridden individually. Left unset, the design system's own typeface stands. Point it at a family
that resolves multiple weights — a variable font, or a font shipping a font manifest — so the
per-scale `*FontWeight` tokens (`DisplayLargeFontWeight`, …) render as designed.

Like the scale measures above, this is **runtime-settable**: assigning it regenerates the derived
family keys, and text laid out afterwards picks the new font up. Text **already on screen** keeps the
family it resolved when it loaded — a `FontFamily` is an immutable value, so unlike a seed color
(whose brushes are live instances the theme rewrites in place) there is nothing to mutate. To move
text that is already rendered, run a theme-change pass (toggle the root's `RequestedTheme` away from
its `ActualTheme` and back), recreate the root content, or trigger the application-wide resource
refresh a hot reload performs.

> [!NOTE]
> This covers text the design system styles. A `TextBlock` with no style resolves the framework's own
> default instead — `FeatureConfiguration.Font.DefaultTextFontFamily`, which the Uno.Sdk sets to Open
> Sans on non-Windows targets — and `DefaultFontFamily` does not touch it. Set both if an app mixes
> styled and unstyled text.

For Material or Simple merged at application scope, with the `DefaultFontFamily` property unset,
the root token can instead be overridden in a font dictionary:

```xml
<!-- MyTypography.xaml, referenced as FontOverrideSource on the theme -->
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
    <FontFamily x:Key="DefaultFontFamily">ms-appx:///Fonts/MyFont.ttf#MyFont</FontFamily>
</ResourceDictionary>
```

Reference the file as the theme's `FontOverrideSource` (`<MaterialTheme FontOverrideSource="ms-appx:///MyTypography.xaml" />`, likewise on `SimpleTheme`). Redefining only the root there cascades to every type-scale `FontFamily` key under two conditions:

- **The `DefaultFontFamily` property is unset.** When it is set, the theme generates every type-scale `*FontFamily` key as a concrete value rather than a reference to the root, so a root-only override has nothing to cascade through.
- **The theme is merged at the application level** (`App.xaml`). The type-scale keys reference the root through aliases that resolve against the application's resources, so a root override on a theme merged into a page or a control's `Resources` does not reach them.

Otherwise, redefine the individual `*FontFamily` keys (`DisplayLargeFontFamily`, `BodyMediumFontFamily`, …) in the override file.

For Fluent, use the `DefaultFontFamily` property for a whole-theme swap: its default slot aliases target `ContentControlThemeFontFamily` directly, so a dictionary redefining only `DefaultFontFamily` does not change the slots. To customize particular slots or appearances, declare concrete keys such as `BodyMediumFontFamily` in `FontOverrideDictionary` or `FontOverrideSource`. Native Fluent controls use `ContentControlThemeFontFamily`, not all of the semantic type slots.

A font override wins **for each key it declares**: a key present in both the override and the generated layer takes the override value. Once the `DefaultFontFamily` property generates concrete slot values, overriding only the root key does not replace those slot values; override the individual slot keys as well or keep the property unset. A source-backed font dictionary is cached across unrelated rebuilds and re-read when reassigned or invalidated by hot reload.

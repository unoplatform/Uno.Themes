---
uid: Uno.Themes.Styles.Button
---

# Button Control

<!-- BEGIN GENERATED -->
<!-- This region is generated from the Styles XAML by `dotnet run build/scripts/GenerateStyleDocs.cs`; do not edit it by hand. -->

## Styles

| Style Key                        | Semantic Alias           | IsDefaultStyle\* |
| -------------------------------- | ------------------------ | ---------------- |
| `MaterialElevatedButtonStyle`    | `ElevatedButtonStyle`    |                  |
| `MaterialFilledButtonStyle`      | `FilledButtonStyle`      | True             |
| `MaterialFilledTonalButtonStyle` | `FilledTonalButtonStyle` |                  |
| `MaterialOutlinedButtonStyle`    | `OutlinedButtonStyle`    |                  |
| `MaterialTextButtonStyle`        | `TextButtonStyle`        |                  |
| `MaterialIconButtonStyle`        | `IconButtonStyle`        |                  |
| `MaterialDefaultButtonStyle`     |                          | True             |

IsDefaultStyle\*: Styles in this column will be set as the default implicit style for the matching control

## Lightweight Styling

### Theme-agnostic

| Key                                    | Type     | Value   |
| -------------------------------------- | -------- | ------- |
| `ButtonHorizontalContentAlignment`     | `String` | Center  |
| `ButtonIconHorizontalAlignment`        | `String` | Stretch |
| `ButtonIconVerticalAlignment`          | `String` | Stretch |
| `ButtonVerticalContentAlignment`       | `String` | Center  |
| `IconButtonEllipseHorizontalAlignment` | `String` | Stretch |
| `IconButtonEllipseVerticalAlignment`   | `String` | Stretch |

### Themed

| Key                                                | Type              | Light                              |
| -------------------------------------------------- | ----------------- | ---------------------------------- |
| `ButtonBorderThickness`                            | `Thickness`       | 0                                  |
| `ButtonContentMargin`                              | `Thickness`       | `Space100HorizontalThickness`      |
| `ButtonCornerRadius`                               | `CornerRadius`    | `MaterialShapeButtonCornerRadius`  |
| `ButtonElevation`                                  | `Double`          | 0                                  |
| `ButtonIconMinWidth`                               | `Double`          | 18                                 |
| `ButtonMargin`                                     | `Thickness`       | 0                                  |
| `ButtonMinHeight`                                  | `Double`          | `ControlHeightMedium`              |
| `ButtonMinWidth`                                   | `Double`          | `ControlHeightMedium`              |
| `ButtonPadding`                                    | `Thickness`       | `Space200HorizontalThickness`      |
| `ElevatedButtonBackground`                         | `SolidColorBrush` | `SurfaceBrush`                     |
| `ElevatedButtonBackgroundDisabled`                 | `SolidColorBrush` | `OnSurfaceDisabledBrush`           |
| `ElevatedButtonBackgroundPointerOver`              | `SolidColorBrush` | `SurfaceBrush`                     |
| `ElevatedButtonBackgroundPressed`                  | `SolidColorBrush` | `SurfaceBrush`                     |
| `ElevatedButtonBorderBrush`                        | `SolidColorBrush` | `SystemControlTransparentBrush`    |
| `ElevatedButtonBorderBrushDisabled`                | `SolidColorBrush` | `SystemControlTransparentBrush`    |
| `ElevatedButtonBorderBrushPointerOver`             | `SolidColorBrush` | `SystemControlTransparentBrush`    |
| `ElevatedButtonBorderBrushPressed`                 | `SolidColorBrush` | `SystemControlTransparentBrush`    |
| `ElevatedButtonDisabledMargin`                     | `Thickness`       | 0                                  |
| `ElevatedButtonElevation`                          | `Double`          | 1                                  |
| `ElevatedButtonElevationDisabled`                  | `Double`          | 0                                  |
| `ElevatedButtonForeground`                         | `SolidColorBrush` | `PrimaryBrush`                     |
| `ElevatedButtonForegroundDisabled`                 | `SolidColorBrush` | `OnSurfaceDisabledBrush`           |
| `ElevatedButtonForegroundPointerOver`              | `SolidColorBrush` | `PrimaryBrush`                     |
| `ElevatedButtonForegroundPressed`                  | `SolidColorBrush` | `PrimaryBrush`                     |
| `ElevatedButtonIconForeground`                     | `SolidColorBrush` | `PrimaryBrush`                     |
| `ElevatedButtonIconForegroundDisabled`             | `SolidColorBrush` | `OnSurfaceDisabledBrush`           |
| `ElevatedButtonIconForegroundPointerOver`          | `SolidColorBrush` | `PrimaryBrush`                     |
| `ElevatedButtonIconForegroundPressed`              | `SolidColorBrush` | `PrimaryBrush`                     |
| `ElevatedButtonMargin`                             | `Thickness`       | 0,0,0,1                            |
| `ElevatedButtonStateLayerBackgroundPointerOver`    | `SolidColorBrush` | `PrimaryHoverBrush`                |
| `ElevatedButtonStateLayerBackgroundPressed`        | `SolidColorBrush` | `PrimaryPressedBrush`              |
| `FilledButtonBackground`                           | `SolidColorBrush` | `PrimaryBrush`                     |
| `FilledButtonBackgroundDisabled`                   | `SolidColorBrush` | `OnSurfaceDisabledBrush`           |
| `FilledButtonBackgroundPointerOver`                | `SolidColorBrush` | `PrimaryBrush`                     |
| `FilledButtonBackgroundPressed`                    | `SolidColorBrush` | `PrimaryBrush`                     |
| `FilledButtonBorderBrush`                          | `SolidColorBrush` | `SystemControlTransparentBrush`    |
| `FilledButtonBorderBrushDisabled`                  | `SolidColorBrush` | `SystemControlTransparentBrush`    |
| `FilledButtonBorderBrushPointerOver`               | `SolidColorBrush` | `SystemControlTransparentBrush`    |
| `FilledButtonBorderBrushPressed`                   | `SolidColorBrush` | `SystemControlTransparentBrush`    |
| `FilledButtonForeground`                           | `SolidColorBrush` | `OnPrimaryBrush`                   |
| `FilledButtonForegroundDisabled`                   | `SolidColorBrush` | `OnSurfaceDisabledBrush`           |
| `FilledButtonForegroundPointerOver`                | `SolidColorBrush` | `OnPrimaryBrush`                   |
| `FilledButtonForegroundPressed`                    | `SolidColorBrush` | `OnPrimaryBrush`                   |
| `FilledButtonIconForeground`                       | `SolidColorBrush` | `OnPrimaryBrush`                   |
| `FilledButtonIconForegroundDisabled`               | `SolidColorBrush` | `OnSurfaceDisabledBrush`           |
| `FilledButtonIconForegroundPointerOver`            | `SolidColorBrush` | `OnPrimaryBrush`                   |
| `FilledButtonIconForegroundPressed`                | `SolidColorBrush` | `OnPrimaryBrush`                   |
| `FilledButtonStateLayerBackgroundPointerOver`      | `SolidColorBrush` | `OnPrimaryHoverBrush`              |
| `FilledButtonStateLayerBackgroundPressed`          | `SolidColorBrush` | `OnPrimaryPressedBrush`            |
| `FilledTonalButtonBackground`                      | `SolidColorBrush` | `SecondaryContainerBrush`          |
| `FilledTonalButtonBackgroundDisabled`              | `SolidColorBrush` | `OnSurfaceDisabledBrush`           |
| `FilledTonalButtonBackgroundPointerOver`           | `SolidColorBrush` | `SecondaryContainerBrush`          |
| `FilledTonalButtonBackgroundPressed`               | `SolidColorBrush` | `SecondaryContainerBrush`          |
| `FilledTonalButtonBorderBrush`                     | `SolidColorBrush` | `SystemControlTransparentBrush`    |
| `FilledTonalButtonBorderBrushDisabled`             | `SolidColorBrush` | `SystemControlTransparentBrush`    |
| `FilledTonalButtonBorderBrushPointerOver`          | `SolidColorBrush` | `SystemControlTransparentBrush`    |
| `FilledTonalButtonBorderBrushPressed`              | `SolidColorBrush` | `SystemControlTransparentBrush`    |
| `FilledTonalButtonForeground`                      | `SolidColorBrush` | `OnSecondaryContainerBrush`        |
| `FilledTonalButtonForegroundDisabled`              | `SolidColorBrush` | `OnSurfaceDisabledBrush`           |
| `FilledTonalButtonForegroundPointerOver`           | `SolidColorBrush` | `OnSecondaryContainerBrush`        |
| `FilledTonalButtonForegroundPressed`               | `SolidColorBrush` | `OnSecondaryContainerBrush`        |
| `FilledTonalButtonIconForeground`                  | `SolidColorBrush` | `OnSecondaryContainerBrush`        |
| `FilledTonalButtonIconForegroundDisabled`          | `SolidColorBrush` | `OnSurfaceDisabledBrush`           |
| `FilledTonalButtonIconForegroundPointerOver`       | `SolidColorBrush` | `OnSecondaryContainerBrush`        |
| `FilledTonalButtonIconForegroundPressed`           | `SolidColorBrush` | `OnSecondaryContainerBrush`        |
| `FilledTonalButtonStateLayerBackgroundPointerOver` | `SolidColorBrush` | `OnSecondaryContainerHoverBrush`   |
| `FilledTonalButtonStateLayerBackgroundPressed`     | `SolidColorBrush` | `OnSecondaryContainerPressedBrush` |
| `IconButtonEllipseFillFocused`                     | `SolidColorBrush` | `PrimaryFocusedBrush`              |
| `IconButtonEllipseFillPointerOver`                 | `SolidColorBrush` | `PrimaryHoverBrush`                |
| `IconButtonEllipseFillPressed`                     | `SolidColorBrush` | `PrimaryPressedBrush`              |
| `IconButtonForeground`                             | `SolidColorBrush` | `OnSurfaceVariantBrush`            |
| `IconButtonForegroundDisabled`                     | `SolidColorBrush` | `OnSurfaceLowBrush`                |
| `IconButtonOpacityHiddenState`                     | `Double`          | 0                                  |
| `IconButtonOpacityVisibleState`                    | `Double`          | 1                                  |
| `OutlinedButtonBackground`                         | `SolidColorBrush` | `SystemControlTransparentBrush`    |
| `OutlinedButtonBackgroundDisabled`                 | `SolidColorBrush` | `OnSurfaceDisabledBrush`           |
| `OutlinedButtonBackgroundPointerOver`              | `SolidColorBrush` | `SystemControlTransparentBrush`    |
| `OutlinedButtonBackgroundPressed`                  | `SolidColorBrush` | `SystemControlTransparentBrush`    |
| `OutlinedButtonBorderBrush`                        | `SolidColorBrush` | `OutlineBrush`                     |
| `OutlinedButtonBorderBrushDisabled`                | `SolidColorBrush` | `OutlineDisabledBrush`             |
| `OutlinedButtonBorderBrushPointerOver`             | `SolidColorBrush` | `OutlineBrush`                     |
| `OutlinedButtonBorderBrushPressed`                 | `SolidColorBrush` | `OutlineBrush`                     |
| `OutlinedButtonBorderThickness`                    | `Thickness`       | 1                                  |
| `OutlinedButtonForeground`                         | `SolidColorBrush` | `PrimaryBrush`                     |
| `OutlinedButtonForegroundDisabled`                 | `SolidColorBrush` | `OnSurfaceDisabledBrush`           |
| `OutlinedButtonForegroundPointerOver`              | `SolidColorBrush` | `PrimaryBrush`                     |
| `OutlinedButtonForegroundPressed`                  | `SolidColorBrush` | `PrimaryBrush`                     |
| `OutlinedButtonIconForeground`                     | `SolidColorBrush` | `PrimaryBrush`                     |
| `OutlinedButtonIconForegroundDisabled`             | `SolidColorBrush` | `OnSurfaceDisabledBrush`           |
| `OutlinedButtonIconForegroundPointerOver`          | `SolidColorBrush` | `PrimaryBrush`                     |
| `OutlinedButtonIconForegroundPressed`              | `SolidColorBrush` | `PrimaryBrush`                     |
| `OutlinedButtonStateLayerBackgroundPointerOver`    | `SolidColorBrush` | `PrimaryHoverBrush`                |
| `OutlinedButtonStateLayerBackgroundPressed`        | `SolidColorBrush` | `PrimaryPressedBrush`              |
| `TextButtonBackground`                             | `SolidColorBrush` | `SystemControlTransparentBrush`    |
| `TextButtonBackgroundPointerOver`                  | `SolidColorBrush` | `SystemControlTransparentBrush`    |
| `TextButtonBackgroundPressed`                      | `SolidColorBrush` | `SystemControlTransparentBrush`    |
| `TextButtonBorderBrush`                            | `SolidColorBrush` | `SystemControlTransparentBrush`    |
| `TextButtonBorderBrushDisabled`                    | `SolidColorBrush` | `SystemControlTransparentBrush`    |
| `TextButtonBorderBrushPointerOver`                 | `SolidColorBrush` | `SystemControlTransparentBrush`    |
| `TextButtonBorderBrushPressed`                     | `SolidColorBrush` | `SystemControlTransparentBrush`    |
| `TextButtonForeground`                             | `SolidColorBrush` | `PrimaryBrush`                     |
| `TextButtonForegroundDisabled`                     | `SolidColorBrush` | `OnSurfaceDisabledBrush`           |
| `TextButtonForegroundPointerOver`                  | `SolidColorBrush` | `PrimaryBrush`                     |
| `TextButtonForegroundPressed`                      | `SolidColorBrush` | `PrimaryBrush`                     |
| `TextButtonIconForeground`                         | `SolidColorBrush` | `PrimaryBrush`                     |
| `TextButtonIconForegroundDisabled`                 | `SolidColorBrush` | `OnSurfaceDisabledBrush`           |
| `TextButtonIconForegroundPointerOver`              | `SolidColorBrush` | `PrimaryBrush`                     |
| `TextButtonIconForegroundPressed`                  | `SolidColorBrush` | `PrimaryBrush`                     |
| `TextButtonIconMargin`                             | `Thickness`       | `Space100RightThickness`           |
| `TextButtonPadding`                                | `Thickness`       | `Space150HorizontalThickness`      |
| `TextButtonStateLayerBackgroundPointerOver`        | `SolidColorBrush` | `PrimaryHoverBrush`                |
| `TextButtonStateLayerBackgroundPressed`            | `SolidColorBrush` | `PrimaryPressedBrush`              |

The Dark theme uses the same values as Light.

<!-- END GENERATED -->

> [!NOTE]
> The disabled border of `MaterialOutlinedButtonStyle` (`OutlinedButtonStyle`) is drawn with `OutlinedButtonBackgroundDisabled`, not `OutlinedButtonBorderBrushDisabled`: the template does not read `OutlinedButtonBorderBrushDisabled`, so overriding it has no effect. To change the border color of a disabled outlined button, override `OutlinedButtonBackgroundDisabled`. The disabled state does not change the button's background, so this key affects only the border.

## Material v3 (preview): sizes and shapes

With `MaterialExpressiveTheme`, every button kind (`Elevated`, `Filled`, `FilledTonal`, `Outlined`, `Text`) comes in the five Material 3 Expressive sizes, as `Material{Kind}Button{Size}Style`:

| Size     | Height | Padding | Icon | Icon spacing | Label type role |
|----------|--------|---------|------|--------------|-----------------|
| `XSmall` | 32     | 12      | 20   | 4            | Label Large     |
| `Small`  | 40     | 16      | 20   | 8            | Label Large     |
| `Medium` | 56     | 24      | 24   | 8            | Title Medium    |
| `Large`  | 96     | 48      | 32   | 12           | Headline Small  |
| `XLarge` | 136    | 64      | 40   | 16           | Headline Large  |

`Small` is the default size, so `Material{Kind}ButtonSmallStyle` matches `Material{Kind}ButtonStyle` and follows the density and spacing tokens. The other sizes read `MaterialButton{Size}MinHeight`, `MaterialButton{Size}Padding`, `MaterialButton{Size}IconSize`, `MaterialButton{Size}IconSpacing` and, for outlined buttons, `MaterialOutlinedButton{Size}BorderThickness`.

Buttons are round (a pill) by default. For the square shape, set `CornerRadius` to the size's square radius:

```xml
<Button Content="Save"
        Style="{StaticResource MaterialFilledButtonMediumStyle}"
        CornerRadius="{ThemeResource MaterialShapeButtonMediumSquareCornerRadius}" />
```

The round and square radii scale with `DefaultCornerRadius` like the rest of the shape scale, capped at the Material values. The space between a button's icon and its label is `ut:ControlExtensions.IconSpacing`, and the icon size is `ut:ControlExtensions.IconWidth` / `IconHeight`.

In v3 the outlined button's disabled border reads `OutlinedButtonBorderBrushDisabled`, and its background reads `OutlinedButtonBackgroundDisabled`.

### Icon buttons

v3 has four icon button kinds: `MaterialIconButtonStyle` (standard, `IconButtonStyle`), `MaterialFilledIconButtonStyle`, `MaterialFilledTonalIconButtonStyle` and `MaterialOutlinedIconButtonStyle`, each in the same five sizes as `Material{Kind}IconButton{Size}Style`. Put the icon in `Content`; it is scaled to the size's icon box:

| Size     | Container | Icon |
|----------|-----------|------|
| `XSmall` | 32        | 20   |
| `Small`  | 40        | 24   |
| `Medium` | 56        | 24   |
| `Large`  | 96        | 32   |
| `XLarge` | 136       | 40   |

They are round by default and take the button's square radii (`MaterialShapeButton{Size}SquareCornerRadius`). The hover, pressed and focus layers use the icon color at the state opacities. Each kind has `{Kind}IconButtonForeground`, `Background` and `BorderBrush` keys, with `Disabled` variants (for example `FilledIconButtonBackgroundDisabled`); `IconButtonIconSize` sets the default icon size. The v2 `IconButtonEllipse*` and `IconButtonOpacity*` keys are not used in v3.

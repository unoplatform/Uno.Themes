---
uid: Uno.Themes.Simple.Styles.CheckBox
---

# CheckBox Control

> [!NOTE]
> Current implementation limitation: the label uses `CheckBoxForegroundUnchecked` at rest in all three check states. Hover, pressed, and disabled labels also use the corresponding `CheckBoxForegroundUnchecked*` keys, including when checked or indeterminate. The declared `CheckBoxForegroundChecked*` and `CheckBoxForegroundIndeterminate*` keys do not currently affect the label. Glyph, background, and border overrides still use their matching check-state keys. See [semantic styles](../../semantic-styles.md) for cross-theme mappings.

<!-- BEGIN GENERATED -->
<!-- This region is generated from the Styles XAML by `dotnet run build/scripts/GenerateStyleDocs.cs`; do not edit it by hand. -->

## Styles

| Style Key             | Semantic Alias  | IsDefaultStyle\* |
| --------------------- | --------------- | ---------------- |
| `SimpleCheckBoxStyle` | `CheckBoxStyle` | True             |

IsDefaultStyle\*: Styles in this column will be set as the default implicit style for the matching control

## Lightweight Styling

### Theme-agnostic

| Key                                 | Type           | Value                                                                                              |
| ----------------------------------- | -------------- | -------------------------------------------------------------------------------------------------- |
| `SimpleCheckBoxCheckGlyphPathData`  | `String`       | M28.718018,0L32,3.2819897 10.666016,24.616999 0,13.951997 3.2810059,10.670007 10.666016,18.055033z |
| `SimpleCheckBoxColumnWidth`         | `GridLength`   | Auto                                                                                               |
| `SimpleCheckBoxContentMargin`       | `Thickness`    | `Space200LeftThickness`                                                                            |
| `SimpleCheckBoxCornerRadius`        | `CornerRadius` | `SimpleShapeCheckBoxCornerRadius`                                                                  |
| `SimpleCheckBoxGlyphSize`           | `Double`       | 10                                                                                                 |
| `SimpleCheckBoxHyphenGlyphPathData` | `String`       | M0,0L32,0 32,5.3 0,5.3z                                                                            |
| `SimpleCheckBoxSize`                | `Double`       | `SimpleIconExtraSmall`                                                                             |
| `SimpleCheckBoxStrokeThickness`     | `Double`       | `SimpleStrokeBorder`                                                                               |

### Themed

| Key                                                    | Type              | Light                    |
| ------------------------------------------------------ | ----------------- | ------------------------ |
| `CheckBoxBackgroundChecked`                            | `SolidColorBrush` | `PrimaryBrush`           |
| `CheckBoxBackgroundCheckedDisabled`                    | `SolidColorBrush` | `OnSurfaceDisabledBrush` |
| `CheckBoxBackgroundCheckedPointerOver`                 | `SolidColorBrush` | `PrimaryBrush`           |
| `CheckBoxBackgroundCheckedPressed`                     | `SolidColorBrush` | `PrimaryBrush`           |
| `CheckBoxBackgroundIndeterminate`                      | `SolidColorBrush` | `PrimaryBrush`           |
| `CheckBoxBackgroundIndeterminateDisabled`              | `SolidColorBrush` | `OnSurfaceDisabledBrush` |
| `CheckBoxBackgroundIndeterminatePointerOver`           | `SolidColorBrush` | `PrimaryBrush`           |
| `CheckBoxBackgroundIndeterminatePressed`               | `SolidColorBrush` | `PrimaryBrush`           |
| `CheckBoxBackgroundUnchecked`                          | `SolidColorBrush` | `SurfaceBrush`           |
| `CheckBoxBackgroundUncheckedDisabled`                  | `SolidColorBrush` | `OnSurfaceDisabledBrush` |
| `CheckBoxBackgroundUncheckedPointerOver`               | `SolidColorBrush` | `SurfaceBrush`           |
| `CheckBoxBackgroundUncheckedPressed`                   | `SolidColorBrush` | `SurfaceBrush`           |
| `CheckBoxBorderBrushChecked`                           | `SolidColorBrush` | `PrimaryBrush`           |
| `CheckBoxBorderBrushCheckedDisabled`                   | `SolidColorBrush` | `OutlineDisabledBrush`   |
| `CheckBoxBorderBrushCheckedPointerOver`                | `SolidColorBrush` | `PrimaryBrush`           |
| `CheckBoxBorderBrushCheckedPressed`                    | `SolidColorBrush` | `PrimaryBrush`           |
| `CheckBoxBorderBrushIndeterminate`                     | `SolidColorBrush` | `PrimaryBrush`           |
| `CheckBoxBorderBrushIndeterminateDisabled`             | `SolidColorBrush` | `OutlineDisabledBrush`   |
| `CheckBoxBorderBrushIndeterminatePointerOver`          | `SolidColorBrush` | `PrimaryBrush`           |
| `CheckBoxBorderBrushIndeterminatePressed`              | `SolidColorBrush` | `PrimaryBrush`           |
| `CheckBoxBorderBrushUnchecked`                         | `SolidColorBrush` | `OutlineBrush`           |
| `CheckBoxBorderBrushUncheckedDisabled`                 | `SolidColorBrush` | `OutlineDisabledBrush`   |
| `CheckBoxBorderBrushUncheckedPointerOver`              | `SolidColorBrush` | `OutlineBrush`           |
| `CheckBoxBorderBrushUncheckedPressed`                  | `SolidColorBrush` | `OutlineBrush`           |
| `CheckBoxForegroundChecked`                            | `SolidColorBrush` | `OnSurfaceBrush`         |
| `CheckBoxForegroundCheckedDisabled`                    | `SolidColorBrush` | `OnSurfaceDisabledBrush` |
| `CheckBoxForegroundCheckedPointerOver`                 | `SolidColorBrush` | `OnSurfaceBrush`         |
| `CheckBoxForegroundCheckedPressed`                     | `SolidColorBrush` | `OnSurfaceBrush`         |
| `CheckBoxForegroundIndeterminate`                      | `SolidColorBrush` | `OnSurfaceBrush`         |
| `CheckBoxForegroundIndeterminateDisabled`              | `SolidColorBrush` | `OnSurfaceDisabledBrush` |
| `CheckBoxForegroundIndeterminatePointerOver`           | `SolidColorBrush` | `OnSurfaceBrush`         |
| `CheckBoxForegroundIndeterminatePressed`               | `SolidColorBrush` | `OnSurfaceBrush`         |
| `CheckBoxForegroundUnchecked`                          | `SolidColorBrush` | `OnSurfaceBrush`         |
| `CheckBoxForegroundUncheckedDisabled`                  | `SolidColorBrush` | `OnSurfaceDisabledBrush` |
| `CheckBoxForegroundUncheckedPointerOver`               | `SolidColorBrush` | `OnSurfaceBrush`         |
| `CheckBoxForegroundUncheckedPressed`                   | `SolidColorBrush` | `OnSurfaceBrush`         |
| `CheckBoxGlyphForegroundChecked`                       | `SolidColorBrush` | `OnPrimaryBrush`         |
| `CheckBoxGlyphForegroundCheckedDisabled`               | `SolidColorBrush` | `OnSurfaceDisabledBrush` |
| `CheckBoxGlyphForegroundCheckedPointerOver`            | `SolidColorBrush` | `OnPrimaryBrush`         |
| `CheckBoxGlyphForegroundCheckedPressed`                | `SolidColorBrush` | `OnPrimaryBrush`         |
| `CheckBoxGlyphForegroundIndeterminate`                 | `SolidColorBrush` | `OnPrimaryBrush`         |
| `CheckBoxGlyphForegroundIndeterminateDisabled`         | `SolidColorBrush` | `OnSurfaceDisabledBrush` |
| `CheckBoxGlyphForegroundIndeterminatePointerOver`      | `SolidColorBrush` | `OnPrimaryBrush`         |
| `CheckBoxGlyphForegroundIndeterminatePressed`          | `SolidColorBrush` | `OnPrimaryBrush`         |
| `CheckBoxStateLayerBackgroundCheckedPointerOver`       | `SolidColorBrush` | `OnPrimaryHoverBrush`    |
| `CheckBoxStateLayerBackgroundCheckedPressed`           | `SolidColorBrush` | `OnPrimaryPressedBrush`  |
| `CheckBoxStateLayerBackgroundIndeterminatePointerOver` | `SolidColorBrush` | `OnPrimaryHoverBrush`    |
| `CheckBoxStateLayerBackgroundIndeterminatePressed`     | `SolidColorBrush` | `OnPrimaryPressedBrush`  |
| `CheckBoxStateLayerBackgroundUncheckedPointerOver`     | `SolidColorBrush` | `OnSurfaceHoverBrush`    |
| `CheckBoxStateLayerBackgroundUncheckedPressed`         | `SolidColorBrush` | `OnSurfacePressedBrush`  |

The Dark theme uses the same values as Light.

<!-- END GENERATED -->

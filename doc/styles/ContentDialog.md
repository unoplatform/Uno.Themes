---
uid: Uno.Themes.Styles.ContentDialog
---

# ContentDialog Control

<!-- BEGIN GENERATED -->
<!-- This region is generated from the Styles XAML by `dotnet run build/scripts/GenerateStyleDocs.cs`; do not edit it by hand. -->

## Styles

| Style Key                           | Semantic Alias       | IsDefaultStyle\* |
| ----------------------------------- | -------------------- | ---------------- |
| `MaterialContentDialogStyle`        | `ContentDialogStyle` | True             |
| `MaterialDefaultContentDialogStyle` |                      | True             |

IsDefaultStyle\*: Styles in this column will be set as the default implicit style for the matching control

## Lightweight Styling

### Theme-agnostic

| Key                                                | Type              | Value                             |
| -------------------------------------------------- | ----------------- | --------------------------------- |
| `MaterialContentDialogBackground`                  | `SolidColorBrush` | `SurfaceBrush`                    |
| `MaterialContentDialogButtonSpacing`               | `GridLength`      | 8                                 |
| `MaterialContentDialogCommandSpaceToContentMargin` | `Thickness`       | `Space300TopThickness`            |
| `MaterialContentDialogContentForeground`           | `SolidColorBrush` | `OnSurfaceVariantBrush`           |
| `MaterialContentDialogCornerRadius`                | `CornerRadius`    | `MaterialShapeDialogCornerRadius` |
| `MaterialContentDialogEdgeMargin`                  | `Thickness`       | 56                                |
| `MaterialContentDialogMaxHeight`                   | `Double`          | 560                               |
| `MaterialContentDialogMaxWidth`                    | `Double`          | 560                               |
| `MaterialContentDialogMinHeight`                   | `Double`          | 132                               |
| `MaterialContentDialogMinWidth`                    | `Double`          | 288                               |
| `MaterialContentDialogPanelPadding`                | `Thickness`       | 24                                |
| `MaterialContentDialogSmokeLayerBackground`        | `SolidColorBrush` | `OnSurfaceLowBrush`               |
| `MaterialContentDialogTitleForeground`             | `SolidColorBrush` | `OnSurfaceBrush`                  |
| `MaterialContentDialogTitleToContentMargin`        | `Thickness`       | `Space200BottomThickness`         |

<!-- END GENERATED -->

## Material v3 (preview)

With `MaterialExpressiveTheme`, the dialog uses `SurfaceContainerHighBrush` and dims the page with the scrim at 32% (`MaterialContentDialogSmokeLayerBackground` is `ScrimBrush`, `MaterialContentDialogSmokeLayerOpacity` is 0.32), as in Material 3.

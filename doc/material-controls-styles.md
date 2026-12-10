---
uid: Uno.Themes.Material.Styles
---

# Material Controls Styles

> [!IMPORTANT]
> UnoFeatures: **Material** — add `<UnoFeatures>Material</UnoFeatures>` to your app's `.csproj` to include Uno Material resources.

These are the style keys exposed by `MaterialTheme` (Material v2). Use the unprefixed [semantic style keys](semantic-styles.md) when sharing XAML with Simple or Fluent; that page records the mappings and differences between themes. Resource overrides are described in [Lightweight Styling](lightweight-styling.md).

| Control                   | Style Key                       | IsDefaultStyle\* |
|---------------------------|---------------------------------|------------------|
| `AppBarButton`            | `AppBarButtonStyle`             | True             |
| `Button`                  | `ElevatedButtonStyle`           |                  |
| `Button`                  | `FilledButtonStyle`             | True             |
| `Button`                  | `FilledTonalButtonStyle`        |                  |
| `Button`                  | `OutlinedButtonStyle`           |                  |
| `Button`                  | `TextButtonStyle`               |                  |
| `Button`                  | `IconButtonStyle`               |                  |
| `Button`                  | `FabStyle`                      |                  |
| `Button`                  | `SurfaceFabStyle`               |                  |
| `Button`                  | `SecondaryFabStyle`             |                  |
| `Button`                  | `TertiaryFabStyle`              |                  |
| `Button`                  | `SmallFabStyle`                 |                  |
| `Button`                  | `SurfaceSmallFabStyle`          |                  |
| `Button`                  | `SecondarySmallFabStyle`        |                  |
| `Button`                  | `TertiarySmallFabStyle`         |                  |
| `Button`                  | `LargeFabStyle`                 |                  |
| `Button`                  | `SurfaceLargeFabStyle`          |                  |
| `Button`                  | `SecondaryLargeFabStyle`        |                  |
| `Button`                  | `TertiaryLargeFabStyle`         |                  |
| `CalendarDatePicker`      | `CalendarDatePickerStyle`       | True             |
| `CalendarView`            | `CalendarViewStyle`             | True             |
| `CheckBox`                | `CheckBoxStyle`                 | True             |
| `ComboBox`                | `ComboBoxStyle`                 | True             |
| `ComboBoxItem`            | `ComboBoxItemStyle`             |                  |
| `CommandBar`              | `CommandBarStyle`               | True             |
| `ContentDialog`           | `ContentDialogStyle`            | True             |
| `DatePicker`              | `DatePickerStyle`               | True             |
| `DatePickerFlyoutPresenter` | `DatePickerFlyoutPresenterStyle` | True            |
| `FlyoutPresenter`         | `FlyoutPresenterStyle`          | True             |
| `HyperlinkButton`         | `HyperlinkButtonStyle`          | True             |
| `HyperlinkButton`         | `SecondaryHyperlinkButtonStyle` |                  |
| `ListView`                | `ListViewStyle`                 | True             |
| `ListViewItem`            | `ListViewItemStyle`             | True             |
| `MediaTransportControls`  | `MediaTransportControlsStyle`   | True             |
| `MenuFlyoutItem`          | `MenuFlyoutItemStyle`           | True             |
| `MenuFlyoutPresenter`     | `MenuFlyoutPresenterStyle`      | True             |
| `MenuFlyoutSeparator`     | `MenuFlyoutSeparatorStyle`      | True             |
| `MenuFlyoutSubItem`       | `MenuFlyoutSubItemStyle`        | True             |
| `muxc:NavigationView`     | `NavigationViewStyle`           | True             |
| `muxc:NavigationViewItem` | `NavigationViewItemStyle`       | True             |
| `muxc:ProgressBar`        | `ProgressBarStyle`              | True             |
| `muxc:ProgressRing`       | `ProgressRingStyle`             | True             |
| `PasswordBox`             | `FilledPasswordBoxStyle`        |                  |
| `PasswordBox`             | `OutlinedPasswordBoxStyle`      | True             |
| `muxc:PipsPager`          | `PipsPagerStyle`                | True             |
| `RadioButton`             | `RadioButtonStyle`              | True             |
| `muxc:RadioMenuFlyoutItem` | `RadioMenuFlyoutItemStyle`     | True             |
| `RatingControl`           | `RatingControlStyle`            | True             |
| `RatingControl`           | `SecondaryRatingControlStyle`   |                  |
| `Uno.Material.Ripple`     | `RippleStyle`                   | True             |
| `Slider`                  | `SliderStyle`                   | True             |
| `TextBlock`               | `DisplayLarge`                  |                  |
| `TextBlock`               | `DisplayMedium`                 |                  |
| `TextBlock`               | `DisplaySmall`                  |                  |
| `TextBlock`               | `HeadlineLarge`                 |                  |
| `TextBlock`               | `HeadlineMedium`                |                  |
| `TextBlock`               | `HeadlineSmall`                 |                  |
| `TextBlock`               | `TitleLarge`                    |                  |
| `TextBlock`               | `TitleMedium`                   |                  |
| `TextBlock`               | `TitleSmall`                    |                  |
| `TextBlock`               | `LabelLarge`                    |                  |
| `TextBlock`               | `LabelMedium`                   |                  |
| `TextBlock`               | `LabelSmall`                    |                  |
| `TextBlock`               | `LabelExtraSmall`               |                  |
| `TextBlock`               | `BodyLarge`                     |                  |
| `TextBlock`               | `BodyMedium`                    | True             |
| `TextBlock`               | `BodySmall`                     |                  |
| `TextBlock`               | `CaptionLarge`                  |                  |
| `TextBlock`               | `CaptionMedium`                 |                  |
| `TextBlock`               | `CaptionSmall`                  |                  |
| `TextBox`                 | `FilledTextBoxStyle`            |                  |
| `TextBox`                 | `OutlinedTextBoxStyle`          | True             |
| `ToggleButton`            | `TextToggleButtonStyle`         |                  |
| `ToggleButton`            | `IconToggleButtonStyle`         | True             |
| `ToggleMenuFlyoutItem`    | `ToggleMenuFlyoutItemStyle`     | True             |
| `ToggleSwitch`            | `ToggleSwitchStyle`             | True             |

IsDefaultStyle\*: Styles in this column will be set as the default implicit style for the matching control

`RippleStyle` and `SecondaryRatingControlStyle` are Material-specific additions. The compatibility key `DefaultMaterialCalendarViewStyle` also resolves to `MaterialDefaultCalendarViewStyle`; prefer `CalendarViewStyle` in new semantic XAML.

## Input Validation

The Material input styles present the errors of Uno Platform's [input validation](xref:Uno.Features.InputValidation) (`Uno.UI.Xaml.Controls.Validation`), so an `INotifyDataErrorInfo` view model can report errors without any app-side error UI. Following Material Design 3's error state, a field in error draws its outline (Outlined styles) or its active indicator (Filled styles) in the error color, at its focused thickness, plus either:

- **Compact** (default): the Material error icon beside the field, listing the errors in its tooltip.
- **Inline**: the errors listed under the field as supporting text (Body Small).

| Control       | Validated property | Style Keys                                                                                                                                                     |
|---------------|--------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `TextBox`     | `Text`             | `OutlinedTextBoxStyle`, `FilledTextBoxStyle` (`MaterialOutlinedTextBoxStyle`, `MaterialFilledTextBoxStyle`, `MaterialDefaultTextBoxStyle`)                     |
| `PasswordBox` | `Password`         | `OutlinedPasswordBoxStyle`, `FilledPasswordBoxStyle` (`MaterialOutlinedPasswordBoxStyle`, `MaterialFilledPasswordBoxStyle`, `MaterialDefaultPasswordBoxStyle`) |
| `ComboBox`    | `SelectedItem`     | `ComboBoxStyle` (`MaterialComboBoxStyle`, `MaterialDefaultComboBoxStyle`)                                                                                      |

Styles of your own based on these keys get the same error presentation. The Material v1 styles don't take part in input validation.

Validation is opt-in, both app-wide and per control:

```csharp
// App constructor, before InitializeComponent(): input validation is off by default.
Uno.UI.FeatureConfiguration.InputValidation.IsEnabled = true;
```

```xml
<Page xmlns:input="using:Uno.UI.Xaml.Controls">

    <TextBox input:Validation.Mode="Auto"
             input:Validation.Kind="Inline"
             Text="{Binding UserName, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}" />
```

The error presentation comes from two templates the theme provides:

| Resource Key                           | Description                                                                                                                                                                    |
|----------------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `MaterialInputValidationErrorTemplate` | The error list, set as each style's `Validation.ErrorTemplate`. The styles take it from the theme itself, so redefining this key in the app's resources has no effect on them. |
| `DefaultCompactErrorIconTemplate`      | The Compact error icon. The framework looks this key up in the application's resources only.                                                                                   |

To list the errors your own way, set `input:Validation.ErrorTemplate` on the control, or in a style based on the Material one. The template's `DataContext` is the validated control:

```xml
<TextBox Style="{StaticResource OutlinedTextBoxStyle}"
         input:Validation.Mode="Auto"
         input:Validation.Kind="Inline"
         Text="{Binding UserName, Mode=TwoWay}">
    <input:Validation.ErrorTemplate>
        <DataTemplate>
            <ItemsControl ItemsSource="{Binding (input:Validation.Errors)}">
                <ItemsControl.ItemTemplate>
                    <DataTemplate>
                        <TextBlock Text="{Binding ErrorMessage}"
                                   Foreground="{ThemeResource ErrorBrush}" />
                    </DataTemplate>
                </ItemsControl.ItemTemplate>
            </ItemsControl>
        </DataTemplate>
    </input:Validation.ErrorTemplate>
</TextBox>
```

Set the text's `Foreground` in the template itself: the field doesn't pass one on to its errors, so text without one takes the field's text color.

The template needs no margin of its own: in Inline mode the field insets it by `MaterialInputValidationInlineErrorsMargin`, and in Compact mode the same content fills the error icon's tooltip, where an inline inset would be out of place.

`DefaultCompactErrorIconTemplate` is app-wide:

- It replaces the framework's icon only when `MaterialTheme` is merged into `Application.Resources`. Merged lower, for example in a page's resources, it is ignored and the framework's icon shows.
- Merged there, it is the Compact icon of every validated control in the app, whichever design system styles it.
- `SimpleTheme` defines the key too: with both themes merged into `Application.Resources`, the one merged last provides the icon.
- To use your own icon, define the key in `Application.Resources` itself, which takes precedence over the merged theme. The Material styles keep `MaterialInputValidationErrorIconColumnWidth` (28px) beside the field for it, which fits the Material icon: 24px wide with a 4px left margin. Override that key too for a larger icon.

The error visuals' sizes are [lightweight styling](lightweight-styling.md) keys, which an app or a page can override:

| Resource Key                                   | Default     | Description                                                                 |
|------------------------------------------------|-------------|-----------------------------------------------------------------------------|
| `MaterialInputValidationErrorIconColumnWidth`  | `28`        | Width of the column beside the field that holds the Compact error icon.     |
| `MaterialInputValidationInlineErrorsMinHeight` | `20`        | Height of the Inline error row, reserved even when the field has no errors. |
| `MaterialInputValidationInlineErrorsMargin`    | `16,4,16,0` | Inset of the Inline errors from the field, any `ErrorTemplate` included.    |

The error outline takes its thickness from each control's focused-border key, such as `OutlinedTextBoxBorderThicknessFocused`, `FilledTextBoxBorderThicknessFocused` or `ComboBoxOpenedBorderThickness`, so it matches the control's focus state.

The Inline error row adds to the control's `MinHeight` rather than taking from the field, so an Inline control needs room to grow. With a fixed `Height`, or a parent that caps it, the row comes out of the field instead and the field is clipped: leave `Height` unset on Inline controls.

The error outline, the Compact icon and the inline error text all use the theme's `ErrorBrush`. No key sets the error color of these styles alone.

Each error's `ErrorMessage` is shown as written, under the field or in the Compact tooltip. Keep the entered value out of it, especially for a `PasswordBox`.

Turning `Validation.Mode` to `Disabled` on a control in error doesn't clear its error look: the error outline stays until validation is turned back on, and on Uno the errors stay listed too ([unoplatform/uno#26758](https://github.com/unoplatform/uno/issues/26758)).

> [!NOTE]
> Input validation is an Uno Platform feature. On WinAppSDK the `Validation` properties have no effect, and these styles render as they do without validation.

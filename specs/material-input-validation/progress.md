# Material theme — input validation visuals

## Context

The Simple input styles gained input validation visuals in unoplatform/Uno.Themes#1744 (see
`specs/simple-input-validation/progress.md`), on top of Uno's `Uno.UI.Xaml.Controls.Validation`. This brings the same
support to the Material v2 input styles, with the same template contract (state groups, `ErrorPresenter`,
`DefaultCompactErrorIconTemplate`) and the same rules learned there: the error states only write properties no other
group writes, the error parts are `x:Load` deferred, and a clean control renders as before.

## Design

Styles: `MaterialOutlinedTextBoxStyle`, `MaterialFilledTextBoxStyle`, `MaterialOutlinedPasswordBoxStyle`,
`MaterialFilledPasswordBoxStyle`, `MaterialComboBoxStyle` (and the `MaterialDefault*` / semantic keys based on them).
Material has no AutoSuggestBox style, so there is no counterpart to the Simple AutoSuggestBox work (and no need for
`ControlExtensions.IsInError` here). The Material v1 styles are out of scope.

Each template gets:

1. `Validation.ErrorTemplate` setter → `MaterialInputValidationErrorTemplate`.
2. An outer `ErrorIconColumn` (MaxWidth 0 → `MaterialInputValidationErrorIconColumnWidth`) and `ErrorPresenterRow`
   (MinHeight 0 → `MaterialInputValidationInlineErrorsMinHeight` in `InlineValidationEnabled`). The Filled templates'
   `Root` (the field, which carries the background and corner radius) is wrapped in a new template root for this; the
   other templates' root Grid already was a bare container.
3. `ErrorPresenter` (`x:Load="False"`, Collapsed).
4. `ErrorBorderElement` (`x:Load="False"`): an `ErrorBrush` outline at the focused thickness on the Outlined styles and
   the ComboBox, an `ErrorBrush` active indicator at the focused height on the Filled styles. The field's own stroke
   (`BorderBorder` / `NormalBorder`) is collapsed while in error.
5. `InputValidationEnabledStates` / `InputValidationErrorStates`.

Material-specific choices (M3 text field error state):

- No error tint: M3 colors the outline / indicator, not the container. Hence no opacity key.
- Inline errors are M3 supporting text: Body Small, `ErrorBrush`, 4px under the field and 16px from its sides
  (`MaterialInputValidationInlineErrorsMargin`), set on the `ErrorPresenter` by the `InlineErrors` states so it insets
  any `ErrorTemplate` and stays out of the Compact tooltip (the framework reuses the template content there).
- The compact icon is the M3 "error" glyph (filled circle with an exclamation mark) as a `Path` in `ErrorBrush`, so it
  doesn't depend on a symbol font. M3 places that icon inside the field as a trailing icon; here it sits in a column
  beside the field, like Simple, because the framework moves the single `ErrorPresenter` between the Compact and Inline
  positions, and the Inline one has to be outside the field.
- The field takes the control's `MinHeight` (`{TemplateBinding MinHeight}` on the field part). The Material fields are
  naturally shorter than their `MinHeight` (e.g. Filled: 54 vs 56) and relied on the control's `MinHeight` to stretch;
  without this the Inline error row would have eaten into the field.
- `OutlinedTextBoxBorderThicknessFocused` is an `x:Double`, so the outlined TextBox's error outline gets its thickness
  from the error states' setters, as the Focused state does, not from an attribute.

Not done (open points):

- M3 also colors the label (header) in error. `HeaderElement.Foreground` is written by the common states, so an error
  color there would be overwritten on hover/focus; it needs a separate part and was left out.
- While in error, hover/focus don't change the outline (the error outline replaces the field's own), as in Simple.

## Plan

- [x] `Styles/Controls/v2/InputValidation.xaml`: error list, compact icon, three lightweight keys
- [x] TextBox (Outlined + Filled), PasswordBox (Outlined + Filled), ComboBox templates
- [x] Sample — Material (M3) template on the Input Validation page
- [x] Runtime tests — `MaterialSampleApp/RuntimeTests/Given_InputValidation.cs` (the Simple head doesn't reference Material)
- [x] Docs — `doc/material-controls-styles.md` "Input Validation" section
- [x] Verify (below)

## Review

Verified on desktop (Skia, Windows host), Debug:

- MaterialSampleApp builds for `net10.0-desktop` with no new warnings.
- `Given_InputValidation` (45 cases) and `Given_AllSamplePages` pass. Full MaterialSampleApp suite: 199 pass, 0 fail.
- `check-xaml-resource-keys.ps1`: all references resolve. `GenerateStyleDocs.cs --check`: up to date. XAML Styler and
  `dotnet format whitespace` verify clean; cSpell and markdownlint clean on the new doc section (markdownlint's MD060
  flags two pre-existing rows of the page's first table).

- The Material WinAppSDK head builds with MSBuild (`net10.0-windows10.0.19041`, x64, Debug): 0 errors, no warnings
  from the changed files.

Not verified: the packaged WinAppSDK head was not run, Release (merged dictionaries) was not run, and the
clean-state rendering was not pixel-compared against master (the existing Material tests and the size assertions
pass).

## Review panel follow-up (unoplatform/Uno.Themes#1794)

Verdict fix-first; no blocker. Addressed:

- Release: `mergedpages.v2.xaml` references `MaterialInputValidationErrorTemplate` from the ComboBox style before
  `InputValidation.xaml` defines it, as Simple does. The Release desktop build runs `Given_InputValidation` and
  `Given_AllSamplePages` clean (46/46 before the test changes).
- Packaged WinAppSDK head (Debug, x64): registered from its build output and launched; it starts and stays up with
  the Material theme merged. In its in-app runner `Given_AllSamplePages` passes, and the Input Validation page opens
  and stays responsive while typing and switching Inline / Compact. As expected there, the fields render as plain
  Material fields (WinAppSDK ignores the `Validation` properties) while the view model's errors still update.
- Tests: the helpers duplicated from the Simple tests moved to `SamplesApp.Shared/RuntimeTests/InputValidationTestHelpers.cs`
  (both heads use it). The clean-state tests now assert absolute sizes (the style's `*MinHeight` key, the container
  width) instead of only comparing with an unvalidated control on the same template. New: Inline with a fixed
  `Height` (the error row comes out of the field cell, the documented limitation), the error stroke following an
  overridden focused-thickness key, and `ErrorPresenter` staying unloaded on a clean control.
- Docs: Inline needs room to grow; `ErrorMessage` is shown as written; `Mode=Disabled` keeps the error look
  (unoplatform/uno#26758); with Simple and Material both merged, the last one provides
  `DefaultCompactErrorIconTemplate` (also noted in the Simple doc).
- Sample page: page instances count themselves, so a second instance no longer leaves the switch on.
- Filled PasswordBox: the error indicator keeps `FilledPasswordBoxBorderHeightFocused` (the style's own focused key,
  which the Focused state also uses), and after review `FocusedBorder` takes it too instead of
  `TextBoxFocusStrokeWidth`, as the Filled TextBox does: with the key overridden below 2, the focus bar no longer
  shows around the error indicator. Both default to 2.

Desktop Debug after the changes: Material 209/209, Simple 851 passed + 1 skipped (pre-existing `[Ignore]`).

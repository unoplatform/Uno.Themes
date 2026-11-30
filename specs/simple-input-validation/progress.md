# Simple theme — input validation visuals

## Context

Uno's input validation (`Uno.UI.Xaml.Controls.Validation`: `Mode`, `Kind`, `ErrorTemplate`, `Errors`,
`HasErrors`, plus `FeatureConfiguration.InputValidation.IsEnabled`) was added to the framework in
unoplatform/uno#24838 (merged 2026-10-21; shipped in Uno 7.1.0-dev.477, which master uses). Controls that declare a validation property (TextBox, PasswordBox,
AutoSuggestBox, ComboBox) drive two visual-state groups and fill an `ErrorPresenter` template part.
For that to show anything, the theme's templates have to declare them.

This work adds those groups and parts to the Simple theme's input styles, so that a validated
control shows an error ring, a tint, and either a compact icon (errors in its tooltip) or an
inline error list under the field. With no errors the additions cost nothing: a zero-width icon
column, a zero-height inline row, and parts that stay Collapsed. A clean control renders exactly
as before.

The visuals were first prototyped as app-side style copies (up2384_InputValidation,
`Themes/SimpleInputTemplates.xaml`, taken at `faeacea7`). The template bodies have not changed
since then, so the additions port onto HEAD directly.

## Design

Each participating template gets the same five additions:

1. `Validation.ErrorTemplate` setter → `SimpleInputValidationErrorTemplate`.
2. `ErrorIconColumn` (MaxWidth 0 → 28 in `CompactErrors`) and `ErrorPresenterRow`
   (MinHeight 0 → 20 in `InlineValidationEnabled`).
3. `ErrorPresenter` part (`x:Load="False"`, Collapsed by default). The framework fills it: the
   error template for Inline, `DefaultCompactErrorIconTemplate` for Compact.
4. `ErrorBorderElement` (ring) and `ErrorBackgroundElement` (ErrorBrush tint at 0.12 opacity).
5. `InputValidationEnabledStates` / `InputValidationErrorStates` groups.

Why the ring and tint are separate parts: every VisualState setter writes one shared slot per
property, and a group leaving a state clears that slot. If a validation state wrote
`BorderElement.BorderBrush`, which CommonStates also writes, the error brush would be overwritten on
hover and then cleared. So the validation states only write parts that no other group touches.

Per-control shape:

- TextBox / PasswordBox (Outlined + Filled): `BorderElement` is a bare overlay, so it is
  collapsed while in error and the ring takes its place.
- ComboBox: `BorderElement` carries the content, so the ring covers it at the theme's
  heaviest stroke instead of replacing it.
- AutoSuggestBox: the field is drawn by the inner TextBox's template, a separate namescope. The
  outer error states set `ControlExtensions.IsInError` (new in `Uno.Themes`) on the inner TextBox.
  The inner style (`SimpleAutoSuggestBoxTextBoxStyle`, changed in place) swaps its stroke for the
  ring and tint while it is true, so they always cover exactly the field. (Until review item RP3
  the signal was the inner `TextBox.Tag`, so any app `Tag` on that public style drew the error
  look.) The inner TextBox fills the first column, with no `Width` of its own, so a fixed-width box
  makes room for the icon (RP4). The outer template only centers the compact icon on the field,
  with row 0 sized by an invisible `HeaderSpacer` `TextBlock` bound to the header's text. (It was
  a `ContentPresenter` presenting `Header` itself until review item RP1: on WinUI it took an
  element header from the inner TextBox, which then disappeared.)

On `net10.0-windows` the `Validation` properties exist (`Uno.UI.Extras.dll` registers the same attached properties)
but have no effect, so the ErrorTemplate setters and the two DataTemplates load there unused, and every key exists
on every platform. The added parts and states are inert there. (Until Phase C they were `not_win:`-gated, since
the stand-in namespace only existed on Uno.)

### Resource keys

| Key | Kind | Notes |
| --- | ---- | ----- |
| `SimpleInputValidationErrorTemplate` | DataTemplate | New. Error list; set via each style's `Validation.ErrorTemplate` setter |
| `DefaultCompactErrorIconTemplate` | DataTemplate | Framework-defined name, overridden at app level by the theme. InfoSolid glyph, empty tooltip the framework fills |

## Plan

Branch: `dev/xygu/20261005/simple-input-validation`

### Phase A — against the local validation build (Uno 7.0.0-dev.701 override)

Local only, never committed: Composition `HintPath` references in `src/samples/Directory.Build.props`.

- [x] Error templates — `Styles/Controls/InputValidation.xaml`
- [x] TextBox — `SimpleOutlinedTextBoxStyle`, `SimpleFilledTextBoxStyle`
- [x] PasswordBox — `SimpleOutlinedPasswordBoxStyle`, `SimpleFilledPasswordBoxStyle`
- [x] AutoSuggestBox — `SimpleAutoSuggestBoxTextBoxStyle`, `SimpleAutoSuggestBoxStyle`
- [x] ComboBox — `SimpleComboBoxStyle`
- [x] Sample — `IndeiStateViewer` control
- [x] Sample — `InputValidationSamplePage` + `InputValidationSampleViewModel` (INDEI), Compact and Inline sections
- [x] SimpleSampleApp — `FeatureConfiguration.InputValidation.IsEnabled = true`
- [x] Runtime tests — `Given_InputValidation`
- [x] Docs — `doc/simple-controls-styles.md` "Input validation" section
- [x] Verify
  - [x] Library builds for `windows` (not_win gating)
  - [x] SimpleSampleApp builds and runs on `net10.0-desktop`
  - [x] Sample page checked in Light/Dark × Compact/Inline; existing input pages unchanged
  - [x] `Given_InputValidation` + full runtime suite pass
  - [x] XAML Styler + `dotnet format whitespace` verify clean
- [x] ⛔ **Checkpoint — human review before Phase B**

### Phase B — against Uno 7.0.0-dev.703 (no validation), temporary shim

Local only, never committed: the `Uno.Sdk.Private` 7.0.0-dev.703 pin in both `global.json`.

- [x] Temporary `Uno.Extras.Input.Validation` shim drives the same states and fills `ErrorPresenter`
      (`src/library/Uno.Themes/InputValidation/`, Uno-only via `HAS_UNO`; in Uno.Themes.WinUI because the
      shared sample page also compiles into the Material and Cupertino heads)
- [x] SimpleSampleApp — drop the `FeatureConfiguration.InputValidation` line (absent on 703), left as a TODO comment
- [x] Verify — desktop + windows builds, sample page matches Phase A, runtime suite passes

### Phase C — the framework implementation (rebased onto master, Uno 7.1.0-dev.477)

No bump needed: master's Uno already ships unoplatform/uno#24838. The framework's namespace is
`Uno.UI.Xaml.Controls`, not the `Uno.Extras.Input` the shim had copied; the template contract (state groups,
`ErrorPresenter`, `DefaultCompactErrorIconTemplate`) is unchanged.

- [x] Styles, sample page and `Given_InputValidation` → `Uno.UI.Xaml.Controls` (the test aliases the types:
      that namespace also declares a `ComboBox`)
- [x] Delete the temporary shim (`src/library/Uno.Themes/InputValidation/`)
- [x] Enable `FeatureConfiguration.InputValidation.IsEnabled` in SimpleSampleApp (`HAS_UNO`)
- [x] Docs — namespace, app-wide switch, link to the framework's input validation page
- [x] Accept the framework's states when validation is disabled: on `Mode` → `Disabled` it goes to
      `ValidationDisabled` but leaves `InputValidationErrorStates` where it was (`UpdateValidationStatesInternal`),
      so the ring and `ErrorPresenter` stay visible while `HasErrors` is false; the shim cleared both groups.
      The state groups match WinUI, whose `CControl::EnsureValidationVisuals` only goes to `ValidationDisabled`.
      The presenter does not: WinUI's `DeferErrors` unloads the `x:Load` `ErrorPresenter` (`TryDefer`), which
      Uno cannot do, so it stays visible on Uno (a framework gap, not worked around here). The test, renamed
      `When_ModeDisabledThenAuto_Then_ValidationDisablesAndReturns`, now asserts the state groups, not the
      presenter (theme-side and framework-side alternatives declined)
- [x] WinAppSDK heads: the sample page resolves `Uno.UI.Xaml.Controls` from `Uno.UI.Extras.dll`;
      `Given_InputValidation` is gated to `HAS_UNO` (the properties are a no-op there); the sample view model's
      `IReadOnlyList<string>` collection expression is an array (CsWinRT1032). Simple and Material heads build
- [x] Drop the `not_win:` gating: `Uno.UI.Extras.dll` defines the same `Validation` attached properties on Windows,
      so the ErrorTemplate setters and the two DataTemplates load there unused, and `SimpleInputValidationErrorTemplate`
      exists on every platform

### Review panel fixes (2026-11-27)

- [x] RP1 — AutoSuggestBox element header: the outer `HeaderSpacer` was a `ContentPresenter` bound to `Header`, so an
      element header had two presenters. On WinUI the spacer kept it and the header vanished (invisible spacer);
      on Uno the inner TextBox kept it. The spacer is now a `TextBlock` bound to the header's text, and the error
      ring moved into `SimpleAutoSuggestBoxTextBoxStyle` next to the tint (same `Tag` signal), so it always covers
      exactly the field. Guarded by `Given_AutoSuggestBox.When_HeaderIsAnElement_Then_InnerTextBoxPresentsIt` (all
      targets) and `Given_InputValidation.When_AutoSuggestBoxWithHeaderInError_Then_ErrorRingFitsTheField` (Uno)
- [x] RP3 — the AutoSuggestBox error states signalled the inner TextBox through `Tag`, so an app `Tag` on the public
      `SimpleAutoSuggestBoxTextBoxStyle` drew the error look. New attached property `ControlExtensions.IsInError`
      (`Uno.Themes`, bool) replaces it, documented in `doc/themes-control-extensions.md`. Guarded by
      `Given_AutoSuggestBox.When_TextBoxStyleUsedWithTag_Then_NoErrorLook` (red before) and
      `When_IsInErrorSetThenCleared_Then_ErrorLookFollows`
- [x] RP4 — a fixed-`Width` AutoSuggestBox kept its inner TextBox at that width when the compact icon column opened,
      so the field ran under the icon. The inner TextBox no longer takes the `Width`. Guarded by
      `When_SizedAutoSuggestBoxInCompactError_Then_FieldFitsBesideTheIcon` (`FixedWidth`, red before)
- [x] RP5 — a vertically stretched AutoSuggestBox drew the ring over the whole row while the field stayed centered.
      Fixed by RP1 (the ring is in the field's own row); `When_SizedAutoSuggestBoxInCompactError_...`
      (`StretchedVertically`) fails on the pre-RP1 template (ring top 0, field top 59) and passes now
- [x] RP6 — the doc said `SimpleInputValidationErrorTemplate` can be overridden in app resources. It can't: the
      styles take it from the theme dictionary (a temporary probe confirmed an `Application.Resources` entry doesn't
      reach the setter). The doc now points to `input:Validation.ErrorTemplate` on the control or a based-on style,
      guarded by `When_ControlSetsItsOwnErrorTemplate_Then_InlineErrorsUseIt`
- [x] RP7 — doc: `DefaultCompactErrorIconTemplate` is looked up in `Application.Resources` only
      (`ResourceResolver.ResolveTopLevelResource`), so it applies app-wide when the theme is merged there, is ignored
      when merged lower, and has at most 28px beside the field
- [x] RP8 — tests now check the visuals rather than states only: the field reaches the control's edges when clean
      (with a header, Compact and Inline), the tint and the field's own stroke in and out of error, the Simple
      compact icon, and the ring and tint through focus, disabled and a Light → Dark switch. The pixel comparison
      against master was rerun (below)
- [x] RP9 — stale `not_win` comment in `Given_InputValidation`
- [x] RP10 — the 28 / 20 / 0.12 literals repeated in the six templates are now lightweight keys in
      `InputValidation.xaml` (`SimpleInputValidationErrorIconColumnWidth`, `SimpleInputValidationInlineErrorsMinHeight`,
      `SimpleInputValidationErrorBackgroundOpacity`), read with `{ThemeResource}` and documented. Ring thickness keeps
      each control's focused-border key, the repo's convention (per-control keys aliasing `SimpleStroke*`); the filled
      TextBox ring moved from the raw token to `SimpleTextBoxFocusedBorderThickness`. ComboBox keeps
      `{StaticResource SimpleComboBoxFocusedBorderThickness}`, matching its own focused states, which the ring must cover.
      Guarded by `When_ValidationResourcesOverridden_Then_TemplatesUseThem` and the resolution test
- [x] RP12 — the error ring and tint of the TextBox, PasswordBox and ComboBox styles are `x:Load="False"`, like the
      `ErrorPresenter`: the error states' setters load them (Uno's `Setter` materializes the stub), so a control that is
      never in error doesn't build them, and on WinAppSDK, where validation is inert, they never load. On Uno the stub
      is itself a `FrameworkElement`, so the gain there is the Border's brushes and bindings, not the element. The
      AutoSuggestBox's inner TextBox keeps its pair loaded: a binding drives them, and only a state setter loads a
      deferred part. Guarded by `When_FirstErrorAfterThemeSwitch_Then_ErrorPartsLoadInTheCurrentTheme` (red before)
- [x] RP11 — deferred to unoplatform/uno#26881: in Inline mode the ComboBox's reserved error row shifts its drop-down
      (20px gap with `Below`, 10px off with `Centered`), because Uno places the drop-down against the whole control
      where WinUI uses the template's `Background` part. A `Header` or `Description` shifts the Fluent ComboBox the
      same way, so the fix is the framework's; the Simple ComboBox will then need a `Background` part. Noted in the PR
- [x] RP13 — the six templates' `ErrorPresenter.Foreground="{ThemeResource ErrorBrush}"` is removed: a probe showed
      the framework's loaded error content doesn't inherit it (a custom `ErrorTemplate` with no `Foreground` took the
      control's), so it did nothing; the Simple list and icon set `ErrorBrush` themselves. The doc's custom
      `ErrorTemplate` example now sets its own `Foreground`. Guarded by an inline error text color assertion in
      `When_SourceReportsErrors_Then_ErrorStateShowsAndClears`
- [x] RP14 — no change, by design: in error, hover and focus don't change the field's look, because the common states
      restyle the field's own outline and the error ring (at the focused thickness) replaces it; only the Filled
      TextBox's hover fill shows. Keyboard focus keeps the system focus visual (`UseSystemFocusVisuals`) and the text
      fields their caret. Noted in the PR's open design points
- [x] RP15 — docs: the validated-styles table names every key (one convention for all rows), the error visuals are
      said to use `ErrorBrush` with no per-style color key, and `SimpleTextBoxErrorStyle` / `SimpleComboBoxErrorStyle`
      are related to validation (a manual error look; a validation error's outline replaces their red one). Per-control
      error-brush keys were not added
- [x] RP16 — `FeatureConfiguration.InputValidation` is no longer turned on for the whole process by SimpleSampleApp's
      `App` (under ThemesSampleApp it stayed on for the other hosted heads). The Input Validation sample page turns it
      on before `InitializeComponent` and on `Loaded`, and puts the previous value back on `Unloaded`;
      `Given_AllSamplePages` clears its content at the end so that restore can't land in the next test. The tests
      scope it themselves (`EnableInputValidation()` / `PreserveInputValidationFlag()`, `IDisposable`), and
      `When_FeatureDisabled_Then_StylesRenderAsWithoutValidation` covers the default, switched-off path: no errors,
      no validation state, no error parts, the size of a control without validation
- [x] RP17 — `HeaderSpacer`'s `Header` → `Visibility` binding gets `FallbackValue=Collapsed, TargetNullValue=Collapsed`,
      like every other `NullToCollapsedConverter` binding in Simple; an unresolved binding no longer leaves the
      invisible spacer `Visible`. The `Tag` bindings it also named were removed by RP3, and the `IsInError` ones
      already had fallbacks. Input validation, AutoSuggestBox and sample page tests: 62 pass

## Known limitations

- Commits between Phase A and the Phase B shim don't build on CI (the published 701 has no `Uno.Extras.Input`).
- The WinAppSDK heads (added on master by #1740 after this branch was cut) don't build at the Phase B commits:
  the test's `Uno.Extras.Input` is Uno-only.

## Review

### Phase A (2026-10-05)

Verified against the local validation build (Uno 7.0.0-dev.701 override):

- Library builds for `net10.0` and `net10.0-windows10.0.19041` (MSBuild), Debug and Release; the Release
  XamlMerge output keeps the `input` / `not_win` namespaces.
- `Given_InputValidation`: 20/20 pass, Debug and Release (merged dictionaries). Full SimpleSampleApp
  suite: 298 pass, 1 skipped (pre-existing `[Ignore]`), Debug and Release. MaterialSampleApp and
  CupertinoSampleApp (which also compile the shared page) build with no new warnings.
- Existing TextBox / PasswordBox / AutoSuggestBox / ComboBox sample pages render pixel-identical to the
  master styles (RenderTargetBitmap comparison), in Light and Dark, resting and with the first input in
  its Focused state. This caught two AutoSuggestBox regressions from splitting the stroke off the fill: the
  fill extended under the translucent disabled and focus strokes. Both fixed (`fix(simple): keep the
  AutoSuggestBox fill inset ...`).
- XAML Styler and `dotnet format whitespace` verify clean; markdownlint and cSpell clean on the doc.

Local-only environment workarounds (never committed): the local framework build left empty
`ref/net10.0` folders in the cached `uno.foundation` / `uno.winrt` 7.0.0-dev.701 packages, which hide
their compile assets on any fresh restore, and split `Uno.UI.Composition.*` out of `Uno.UI`. Both are
patched with `Reference`/`HintPath` items in `Directory.Build.props` and `src/samples/Directory.Build.props`.

Open points for review:

- The inline error text inherits the field's font size (BodyLarge), larger than typical helper text.
- An inline-validated field reserves its 20px error row even when clean, by design (no jump on first error).

### Phase B (2026-10-05)

Verified against Uno 7.0.0-dev.703 (no framework validation) with the temporary shim:

- Library builds for `net10.0` and `net10.0-windows10.0.19041`; Simple, Material and Cupertino heads build
  for desktop with no new warnings.
- `Given_InputValidation`: 24/24 pass, including the attached-property set/clear scenario
  (`When_ModeDisabledThenAuto_...`) and the teardown-leak guard (`When_ControlRemoved_Then_LongLivedSourceDoesNotKeepItAlive`,
  confirmed red with the Unloaded unsubscribe removed). Full SimpleSampleApp suite, Debug and Release: 302 pass,
  1 skipped (pre-existing `[Ignore]`). ThemesSampleApp `--smoke` was not run.
- The sample page renders the same visuals as in Phase A (Light/Dark × Inline/Compact; pixel comparison across
  the two framework builds is not meaningful, as text rendering differs). The existing input sample pages render
  pixel-identical between master and branch styles on 703.
- Found and fixed while verifying: controls loaded inside a collapsed section never got their error states
  (no template yet when the shim first ran). Guarded by `When_ShownAfterBeingCollapsed_Then_ErrorStateShows`,
  confirmed red without the fix and green with it.

### Phase C (2026-11-25)

Verified on master's Uno 7.1.0-dev.477 with the framework implementation, shim removed:

- SimpleSampleApp builds for `net10.0-desktop` (Debug). Simple and Material WinAppSDK heads build with
  MSBuild (`net10.0-windows10.0.19041`, x64, Debug): 0 errors, no warnings from the input validation files.
  Before this phase the Simple head failed on the test's Uno-only `Uno.Extras.Input` (17 errors).
- `check-xaml-resource-keys.ps1`: all references resolve.
- Full SimpleSampleApp suite, Debug: 380 pass, 1 fail, 1 skipped (pre-existing `[Ignore]`). The failure was
  `When_ModeDisabledThenAuto_Then_ErrorStateClearsAndReturns` ("ErrorPresenter should hide": still Visible after
  `Mode` → `Disabled`), the disabled-state difference above. With the test rewritten, `Given_InputValidation`: 24/24.
- `When_ShownAfterBeingCollapsed_Then_ErrorStateShows` passes: the framework re-applies the states on template
  application, which the shim had to emulate.
- Without the `not_win:` gating (2026-11-26): the Simple WinAppSDK head builds (MSBuild, x64, Debug) with no XAML
  compiler diagnostics, and the library's `XamlTypeInfo.g.cs` registers `Validation.ErrorTemplate`.
  `check-xaml-resource-keys.ps1` resolves every key. In the packaged app, `Given_AllSamplePages` passes (1/1), and
  the Input Validation page survives switching Compact/Inline and entering invalid input, with no visuals (inert,
  as expected). The desktop head builds.

### Review panel (2026-11-27)

Seven-reviewer panel on `f8b439ed..433866e2`, verdict fix-first; the items are tracked outside the repo. After
rebasing onto master `45b8e2ab` (#1787, no conflicts):

- RP1 (fixed, above): `When_HeaderIsAnElement_Then_InnerTextBoxPresentsIt` failed on the packaged Simple WinAppSDK
  head (Debug) before the fix ("The header element should be shown by the inner TextBox") and passes after it, with
  `Given_AllSamplePages`. On desktop both new tests already passed before the fix: Uno lets the inner TextBox keep
  the element.
- RP2 (no change): the Release XamlMerge output orders files alphabetically, so the AutoSuggestBox and ComboBox
  setters reference `SimpleInputValidationErrorTemplate` before its definition. WinUI resolves this: a temporary
  probe (an AutoSuggestBox setter referencing a `DataTemplate` defined at the end of the same file) resolved to the
  probe template on the packaged WinAppSDK head, and `Given_AllSamplePages` passed with it. Master already ships the
  same pattern (`CalendarDatePicker.xaml` → `SimpleCalendarViewStyle`; Material v2 controls → `Styles/Application`
  keys). The Release WinAppSDK package itself could not be checked: it fails at startup on `System.Runtime`
  (`FileNotFoundException`), before any XAML loads.
- Full SimpleSampleApp suite, desktop Debug: 446 pass, 1 skipped (pre-existing `[Ignore]`). XAML Styler,
  `dotnet format whitespace`, `GenerateStyleDocs.cs --check` and `check-xaml-resource-keys.ps1` are clean.

After the P1 items (RP3–RP9):

- Full SimpleSampleApp suite, desktop Debug: 463 pass, 1 skipped (pre-existing `[Ignore]`).
- Packaged Simple WinAppSDK head (Debug): `Given_AutoSuggestBox` (3 tests, including `IsInError` set/clear) and
  `Given_AllSamplePages` pass.
- Pixel parity with master `45b8e2ab`, rerun after the framework migration and these fixes: a temporary in-process test
  loaded master's TextBox / PasswordBox / AutoSuggestBox / ComboBox dictionaries with `XamlReader` (their identical
  `<StaticResource/>` aliases stripped, as `XamlReader` can't load them) and rendered each of the six styles next to
  the branch's with `RenderTargetBitmap`, in Light and Dark, with and without a header, not in error: 0 differing bytes
  in all 24 cases (about 16,000 drawn pixels each). Resting state only; focus was not compared this time.
- XAML Styler, `dotnet format whitespace`, `GenerateStyleDocs.cs --check`, `check-xaml-resource-keys.ps1`, and cSpell +
  markdownlint on the two changed docs are clean.

After RP10:

- In-error renders (6 styles × Light/Dark × Compact/Inline, with a header) are byte-identical before and after the
  change (a temporary test saved a baseline first; a rerun with no change also gave 0 differences). Not in error, all
  24 renders still match master `45b8e2ab`.
- Packaged Simple WinAppSDK head (Debug): `Given_AutoSuggestBox` and `Given_AllSamplePages` pass.
- Full SimpleSampleApp suite, desktop Debug: 467 pass, 1 skipped (pre-existing `[Ignore]`). XAML Styler,
  `dotnet format whitespace`, `GenerateStyleDocs.cs --check`, `check-xaml-resource-keys.ps1`, cSpell and markdownlint
  are clean.

After RP12:

- The new test failed on all 5 styles with the previous templates (the parts were loaded up front) and passes now.
- Full SimpleSampleApp suite, desktop Debug: 472 pass, 1 skipped (pre-existing `[Ignore]`).
- Simple WinAppSDK head (MSBuild, x64 Debug) builds with no warnings from the styles; packaged, `Given_AllSamplePages`
  and `Given_AutoSuggestBox` pass. XAML Styler, `dotnet format whitespace`, `GenerateStyleDocs.cs --check` and
  `check-xaml-resource-keys.ps1` are clean.
- Renders were not compared again: the change only defers parts that are collapsed until an error state shows them,
  and the size and error-look tests pass unchanged.

After RP11 and RP13:

- RP11: a temporary runtime-test probe measured the drop-down against the field (Simple Inline: 20 / 10 / 20px for
  `Below` / `Centered` / `Auto` with the last item; Fluent with a `Header`: 28px up with `Auto`, covering the header,
  13px with `Centered`). A throwaway app on stock Uno.Sdk 7.0.22 reproduces it, `Description` included (20px gap).
- RP13: a temporary probe (Inline, TextBox and ComboBox, own `ErrorTemplate` with no `Foreground`) found the
  presenter's `Foreground` at `ErrorBrush` and the error text at the control's `Foreground`. The new assertion passes
  without the setter, as expected.
- Full SimpleSampleApp suite, desktop Debug: 472 pass, 1 skipped. XAML Styler, `dotnet format whitespace`,
  `GenerateStyleDocs.cs --check` and cSpell are clean. The WinAppSDK head was not rebuilt for RP13 (attribute
  removals only).

After RP16:

- The switched-off test fails on all six styles when it sets the switch on instead (first assert: the errors reach
  the control), and passes as written.
- Full SimpleSampleApp suite, desktop Debug, one process with `Given_AllSamplePages`: 478 pass, 1 skipped.
- The Input Validation page, opened in the running app, still shows the error outline, tint and inline errors.
- Material desktop head and the Simple WinAppSDK head (MSBuild x64 Debug) build; `dotnet format whitespace` is
  clean on the test file.

# Move the Fluent runtime tests to the Fluent head (#1785)

Issue: https://github.com/unoplatform/Uno.Themes/issues/1785 (follow-up to #1695, parent #1694).
Branch: `dev/xygu/20261202/fluent-tests-to-fluent-head`, off `master` at `720cc899`.

The `FluentTheme` library tests were hosted in `SimpleSampleApp` while there was no Fluent head
(`specs/05-fluent-theme/spec.md` D14). `FluentSampleApp` now exists, has `XamlControlsResources` +
`FluentTheme` in `App.xaml`, reads `UNO_RUNTIME_TESTS_THEME`, and already has `Fluent` / `FluentDark`
legs in `build/stage-runtimetests-desktop.yml`. So the issue's "copy the theme hook / add a FluentDark
leg" items are already done on master; what is left is the move itself.

Three test cleanups parked by the #1695 review ride on the move (#1695 review N2, T2, T3 below).

**Scope (2026-12-02): a test-only move, no library change.** Anything built around the per-theme
system-accent observer (`FluentTheme._uiSettings`) waits for the observer redesign (a
shared app-lifetime observer or detach-on-teardown), which would redo it. So T2 keeps the `_uiSettings`
reflection, and T3 leaves out the lifecycle / observer cases (two `FluentTheme` instances, a real OS
accent change).

## Plan

### The move

- [x] Baseline on master `720cc899` (Release net10.0-desktop, filter `Given_`), identical Light and Dark:
      Simple 851 passed + 1 skipped, of which `Given_Fluent*` 229; Fluent head 8 passed.
      Expected after the move: Simple 851 − 229 − 4 (`Given_ColorOverridePrecedence` Fluent cases) = 618
      + 1 skipped; Fluent head 8 + 229 + 4 + 5 (Fluent half of `Given_DesignTokens`) = 246, before T3.
- [x] `git mv` the seven `Given_Fluent*.cs` classes, `FluentColorOverride.xaml` and
      `FluentSpike/FluentAliasSpikeDictionary.xaml` to `src/samples/FluentSampleApp/RuntimeTests/`
      (same `ms-appx:///RuntimeTests/...` URIs, so the sources keep resolving).
- [x] Fluent cases that live in shared Simple test classes move too, so Simple can drop the reference:
  - `Given_ColorOverridePrecedence`: the two `fluent: true` rows of
    `When_ColorOverridesAreNested_SharedBrushesPreserveBothAppearances`,
    `When_FluentThemeSeedSet_Then_SeedWinsOverFluentPalette` and
    `When_FluentThemeSeedAndOverrideBothSet_Then_OverrideWins` → new
    `Given_FluentColorOverridePrecedence` in the Fluent head. The Fluent-vs-Simple seed parity
    assertion cannot compare with a `SimpleTheme` there; it asserts the seeded `PrimaryColor` against
    the shared generator's output instead (public `HctColor` / `TonalPalette`, as `Given_FluentSeedAccent`
    already does).
  - `Given_DesignTokens.When_CornerRadiusIsInvalid_SemanticAndNativeTokensUseValidDefaults` loops over
    `SimpleTheme` and `FluentTheme`: Simple keeps the `SimpleTheme` half, the `FluentTheme` half
    (incl. `ControlCornerRadius`) moves to `Given_FluentDesignTokens` with the same five rows.
- [x] Remove the `Uno.Fluent.WinUI` `ProjectReference` from `SimpleSampleApp.csproj`.
- [x] Check the moved tests still hold with `FluentTheme` (not `SimpleTheme`) as the app theme:
      tests that read `Application.Current.Resources` for a platform baseline now see the app-level
      `FluentTheme` first. Fix the test (not the library) where an assertion only held because the
      app theme was Simple. Anything that looks like a library bug is reported, not fixed here
      (test-only scope); it gets its own red/fix/green change.
- [x] Other consumers of the old location: `check-xaml-resource-keys.ps1` (it skips `RuntimeTests/`, so the
      two test dictionaries are not checked in either head; run it anyway), WinAppSDK job (see decision below),
      `linux-skia-desktop-runtime-tests.sh` (head-agnostic), ThemesSampleApp guest payload.
- [x] Docs: `AGENTS.md` (repository layout + §5), `.claude/skills/uno-themes-runtime-tests/SKILL.md`,
      D14 and the test-plan table in `specs/05-fluent-theme/spec.md`.

**Decided 2026-12-02: option 1** (add the Fluent WinAppSDK head). Today the Simple WinAppSDK CI job compiles the Fluent
tests on WinUI (their `#if HAS_UNO` gates and WinUI-only branches). `FluentSampleApp` has no WinAppSDK
TFM, so after the move nothing compiles them for WinUI. The library itself is still built for
`net9.0-windows10.0.19041` by the packages job. Options:
  1. Add the WinAppSDK TFM to `FluentSampleApp` (as #1740 did for Simple/Material: TFM lines,
     `UnoDisableHotDesign`, `LinkSharedUnoIcon`) and a `Fluent` row to `stage-build-winappsdk.yml`.
  2. Accept the loss and note it in D14.

Update 2026-12-21: the two per-head workarounds of option 1 now live once, for every sample head with a
WinAppSDK target: `UnoDisableHotDesign` in `src/samples/Directory.Build.props`, `LinkSharedUnoIcon` in
`src/samples/Directory.Build.targets` (#1798).

### N2: name the spike scaffolding after what it guards

- [x] `RuntimeTests/FluentSpike/FluentAliasSpikeDictionary.xaml` →
      `RuntimeTests/FluentAliasResolution.xaml` (it backs `Given_FluentAliasResolution` only).
- [x] `Spike*` keys → names of the alias shape they exercise (e.g. `SpikeFilledButtonStyle` →
      `AliasToAccentButtonStyle`, `SpikeAliasOfAlias` → `AliasOfAliasButtonStyle`, `SpikeTextButtonStyle` →
      `BridgeBasedOnDefaultButtonStyle`); the comments keep "spike S1" only as the origin of a finding.

### T2: reflection in `Given_FluentThemeLifecycle`

- [x] `FluentTheme._uiSettings`: deferred to the observer redesign, which replaces the field. The leak guard and the
      no-dispatcher test move as they are; a short comment on the reflection says the redesign removes it.
- [x] Uno's private `UISettings.OnColorValuesChanged`: no public seam in the pinned Uno
      (7.1.0-dev.477). Uno master has `FeatureConfiguration.AccentColor.OverrideAccentColor`
      (unoplatform/uno `6b8365c400`, 2026-11-21), which raises the real accent-change path; it is not in
      dev.477. Keep the reflection, label the test as Uno-coupled with a pointer to that API.

### T3: coverage gaps

- [x] Clearing a `Colors.OverrideDictionary` / `Colors.OverrideSource` `PrimaryColor` override restores
      the platform accent (semantic `PrimaryColor` and the rendered accent fill on the same button).
- [x] App theme flip at runtime with a seed set: flip the window root's `RequestedTheme` (what the
      sample shell's toggle does) with the app `FluentTheme` seeded. `specs/lessons.md` says an element's
      `RequestedTheme` does not re-branch built-in templates on Uno; if that holds for the window root
      too, report it and guard the resource graph instead of the rendered fill.
- [x] HighContrast: with a seed or override, the theme's `HighContrast` branches hold none of the accent
      keys (the platform's high-contrast accent stays), while Light/Default do.
- [ ] Two `FluentTheme` instances: deferred to the observer redesign (observer lifecycle). Partly covered already:
      the app-scope tests that add a `FluentTheme` to `Application.Current.Resources` (`Given_FluentSeedAccent`,
      the seed-change and override-clear tests of `Given_FluentThemeLifecycle`) now run next to the App.xaml one.
      They pass because the last merged theme wins (the unseeded App.xaml theme's accent branches were empty then; since
      `specs/16-fluent-first-seed-on-screen` they hold the platform accent);
      the redesign has to keep them green.
      Also since spec 16: an unconfigured `FluentTheme` nested under a seeded or overridden one (merged at page
      scope, say only to set `DefaultCornerRadius`) gives its subtree the platform accent, where its empty branches
      used to let the outer accent through. Accepted: the nested theme already gives that subtree its own semantic
      palette (`PrimaryColor` from the platform accent), so the built-in controls now agree with it. The redesign
      should keep or revisit this deliberately.
- [ ] A real OS accent change: deferred to the observer redesign. Also not feasible headless on the pinned Uno (no public
      accent override; see T2) until the SDK bump that brings `FeatureConfiguration.AccentColor`.

### Verification

- [x] Fluent head: every moved test present and passing, Light and Dark; counts = baseline Simple Fluent
      share + baseline Fluent head (+ the new T3 tests).
- [x] Simple head: Light and Dark pass, count = baseline minus the moved tests.
- [x] `dotnet format whitespace --verify-no-changes`, `xstyler --passive` on changed XAML,
      `check-xaml-resource-keys.ps1`.

## Results

2026-12-02, Release net10.0-desktop, filter `Given_`, Windows:

| Head | Before (master `720cc899`) | After the move | After N2, T2, T3 |
|---|---|---|---|
| Simple, Light / Dark | 851 passed + 1 skipped | 618 passed + 1 skipped | unchanged |
| Fluent, Light / Dark | 8 passed | 246 passed | 251 passed |

- The 229 `Given_Fluent*` tests, the 4 Fluent cases of `Given_ColorOverridePrecedence` and the 5 Fluent
  rows of `Given_DesignTokens` all run in the Fluent head; none was dropped. No assertion needed a change
  for `FluentTheme` (rather than `SimpleTheme`) being the app theme.
- T3 added 5 tests: override cleared (2 rows), HighContrast (2 rows), theme flip with a seed (1).
  HighContrast proven red by removing the accent layer's empty `HighContrast` branch (both rows fail).
- The Fluent WinAppSDK head builds locally (VS 18 MSBuild, Release x64); not run (needs the in-app runner).
- `dotnet format whitespace --verify-no-changes`, `xstyler --passive` on the renamed dictionary and
  `check-xaml-resource-keys.ps1` pass (the key check does not cover `RuntimeTests/`).

**Finding (not fixed here, test-only scope):** an accent button already on screen when an app-level seed is
first set (`SemanticThemeHelper.PrimarySeed` on the App.xaml `FluentTheme`, previously unseeded) keeps the
platform fill (`#FF005A9E` in Light); a button created afterwards gets the seed (`#FF860016`). A flip of the
window root before seeding makes no difference. Likely cause: with no seed or override the accent layer's
branches are empty, so existing controls hold XamlControlsResources' own brushes, and seeding adds new
brush instances they never re-resolve. `Given_FluentThemeLifecycle.When_SeedChangesAndClears_...` does not
catch it because its theme starts seeded. The theme-flip test creates its button after the seed. **Fixed in
`specs/16-fluent-first-seed-on-screen`** (the cause above confirmed; guarded by
`Given_FluentAppTheme.When_FirstColorSetOnUnconfiguredAppTheme_TheAccentButtonOnScreenFollows`).

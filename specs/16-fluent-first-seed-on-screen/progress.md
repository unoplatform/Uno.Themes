# Fluent: accent controls on screen follow the first seed or override

Parent campaign: #1694 (Fluent semantic). No GitHub issue (decided 2026-12-02).
Branch: `dev/xygu/20261202/fluent-first-seed-on-screen`, stacked on #1793
(`dev/xygu/20261202/fluent-tests-to-fluent-head`, `d44c880e`). Found during that move
(`specs/15-fluent-tests-move/progress.md`, "Finding").

## Bug

On an App.xaml `FluentTheme` with nothing configured (no seed, no override), an accent button already on
screen keeps the platform fill (Light `#FF005A9E`, Dark `#FF76B9ED`) when the first app-level seed,
`Colors.OverrideDictionary` or `Colors.OverrideSource` is set. A button created afterwards gets the new
color (e.g. `#FF860016`).

## Root cause

`FluentAccentPalette.Build` returned `null` when nothing drove the accent, so `FluentAccentLayer` left its
Light/Default branches empty. Built-in controls then resolved XamlControlsResources' own accent brushes.
The first seed or override wrote the layer's stable brushes into the branches, but a control resolves its
`ThemeResource`s at load and on a theme change only, so the controls already on screen kept the XCR
instances. Once a layer brush is held, later changes reach it in place, which is why the lifecycle tests
(their theme starts seeded) never saw it.

## Fix

- [x] Red: `Given_FluentAppTheme.When_FirstColorSetOnUnconfiguredAppTheme_TheAccentButtonOnScreenFollows`
      (seed / `OverrideDictionary` / `OverrideSource` × Light / Dark host). Shows an accent button, sets the
      first color on the App.xaml theme, asserts the same button's fill becomes the theme's branch fill, then
      that restoring the theme's `Colors` returns it to the platform fill. 6/6 rows fail, app theme Light
      and Dark (on-screen fill stays `#FF005A9E` / `#FF76B9ED`).
- [x] `Build` takes the platform shades and, when nothing drives the accent, writes the platform accent
      (`WritePlatformAccent`, the structure `BuildPlatform` already restored to on clear). The layer's
      branches are never empty, so controls hold its brushes from the start and follow the first color in
      place. `FluentTheme` reads the platform accent at most once per rebuild, only when the layer needs it
      (nothing drives the accent, or a brush an override took over goes back to the platform value).
      Rebuilds only: a Light/Dark switch does not run this path.
- [x] The written values match XCR on Uno: fills / accent text per the S4 closure table
      (`specs/05-fluent-theme/spike-results.md`), the legacy `SystemControl*Accent*` brushes are
      `SystemAccentColor` in both Uno branches (Uno `Generic.xaml`). `When_Started_AccentButtonUsesTheSystemAccent`
      and the override-clear tests (baseline = an unconfigured button) still pass, so an unconfigured app
      looks the same.
- [x] `Given_FluentSeedAccent.When_DarkBranchLacksPrimary_TheDefaultBranchDoesNotFillIt` asserted "the
      platform accent stands" as "the Default branch holds no `AccentFillColorDefault`". Same intent, now
      asserted as the platform value (`UISettings` AccentLight2; since f52c5f89, where FluentTheme reads it:
      XamlControlsResources' `SystemAccentColorLight2`, else `UISettings`).

## Results

2026-12-02, Release net10.0-desktop, Windows, filter `Given_`:

| Head | Before (`d44c880e`) | After |
|---|---|---|
| Fluent, Light / Dark | 251 passed | 257 passed (+6 new rows) |
| Simple, Light / Dark | 618 passed + 1 skipped | unchanged (does not reference `Uno.Fluent.WinUI`) |

- The new test is `HAS_UNO` only, like the other rendered-accent tests: on WinUI the built-in controls bind
  XCR's brushes regardless (spec 05 §9.2). The WinAppSDK head was not run (needs the in-app runner).
- `dotnet format whitespace --verify-no-changes` clean on the changed projects.

## Review follow-up (2026-12-04)

The review panel on #1795 came back fix-first. Its main finding: writing the platform accent into the layer
shadowed XamlControlsResources' fills, which on Uno re-resolve against the `SystemAccentColor*` shades in the
ambient scope (S4 cascade experiment). An unconfigured app that customized its accent through the shades lost
that customization.

- [x] Red: `Given_FluentAppTheme.When_AppRedefinesTheAccentShadesOverUnconfiguredAppTheme_TheAccentButtonFollowsThem`
      (shades in a merged dictionary, flat or per theme, × Light / Dark host; the theme re-reads the accent as it
      does after the App.xaml parse) and `When_UnconfiguredAppThemeOverridesOnlyTheAccentShades_TheAccentButtonFollowsThem`
      (an override declaring only the shades). All 6 rows pass on the `d44c880e` library and fail on the first fix,
      app theme Light and Dark: a regression of that fix.
- [x] `GetPlatformAccent` replaces `GetPlatformShades`: per appearance, the app's shades resolved in Uno's lookup
      precedence (own entries, then merged dictionaries last first, then the theme dictionary for the appearance,
      falling back to `Default`). Themes and XamlControlsResources are skipped. Read key by key: enumerating a
      dictionary materializes every lazy resource in it (Uno's `GetEnumerator` calls `TryMaterializeAll`).
- [x] `Build` writes the platform fills and accent text under the shades an override declares.
- [x] The semantic palette (`FluentColorPalette.TryPopulate`) reads the same per-appearance accent, so the palette and
      the built-in controls agree; the V1 test checks `PrimaryColor` too.
- [x] Docs: the three lines that still described the first-seed bug (c4b010de); `fluent-getting-started.md` now says
      merged, per-theme and override-declared shades are followed.

Results, Release net10.0-desktop, Windows, filter `Given_`: Fluent 263 passed, Light and Dark (257 + the 6 new rows).
Simple not rerun: it does not reference `Uno.Fluent.WinUI`, and `Uno.Themes` did not change.

Also from the review (2026-12-07): `Build` and `FluentAccentLayer.Update` share one lazy platform-accent read per
rebuild (it was read for every unseeded rebuild and again per branch for restores); `lightweight-styling.md` says
where an app-scope override of the shared accent resources wins; spec 15 records that a nested unconfigured theme now
gives its subtree the platform accent. Fluent 263 passed, Light and Dark.

Last review items (2026-12-07):

- Startup order (Fluent head, desktop, temporary probe): App.xaml has merged only XamlControlsResources when
  `FluentTheme` is built, and XamlControlsResources is found then. The queued re-read runs after `Activate`, before
  the first render. So an App.xaml shade redefinition is applied before the first frame there.
  `When_AppRedefinesTheAccentShadesWhileTheAccentButtonIsOnScreen_ItFollowsThemInPlace` guards the case where
  controls load first: the same button follows the redefined shades, then returns to the platform accent.
- XamlControlsResources vs `UISettings` on Uno (same probe): six shades agree; the base accent does not
  (XamlControlsResources and Uno's system resources `#FF0078D7`, `UISettings` `#FF3399FF`). Without
  XamlControlsResources in the application resources (merged next to a scoped theme instead), the layer took
  `UISettings`' base accent and shadowed the scoped XamlControlsResources' in `SystemAccentColor`, the legacy
  `SystemControl*Accent*` brushes and the selected-text background. Red:
  `Given_FluentSeedAccent.When_XamlControlsResourcesIsNotMergedInTheApp_TheLayerKeepsTheFrameworkAccent`
  (`#FF3399FF`). Fix: on Uno, `GetPlatformAccent` reads the framework's shades (an empty dictionary resolves only
  the system resources) before `UISettings`; WinUI keeps `UISettings`.
- `RefreshSystemAccent` tracks the platform accent itself and rebuilds when it changes; the semantic palette is
  rebuilt best-effort, so a palette failure no longer also leaves the built-in controls on the old accent. No red
  test: nothing can make the embedded neutrals fail to load.
- `When_FirstColorSetOnUnconfiguredAppTheme_TheAccentButtonOnScreenFollows` also checks the on-accent text (and
  its restore), and, for the `OverrideDictionary` row, the overridden `PrimaryColor` as the fill verbatim and
  `OnPrimaryColor` as the text.

Results, Release net10.0-desktop, Windows, filter `Given_`: Fluent 266 passed, Light and Dark (263 + the V3 test and the
two on-screen rows); `dotnet format whitespace --verify-no-changes` clean on the Fluent library and head.

Still open (tracked outside the repo): an OS accent change on an unconfigured app is untested until the Uno SDK
bump with `FeatureConfiguration.AccentColor`; the WinAppSDK head was not run for these changes.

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
      place. `FluentTheme` reads the platform shades once per rebuild, only when there is no seed.
      Rebuilds only: a Light/Dark switch does not run this path.
- [x] The written values match XCR on Uno: fills / accent text per the S4 closure table
      (`specs/05-fluent-theme/spike-results.md`), the legacy `SystemControl*Accent*` brushes are
      `SystemAccentColor` in both Uno branches (Uno `Generic.xaml`). `When_Started_AccentButtonUsesTheSystemAccent`
      and the override-clear tests (baseline = an unconfigured button) still pass, so an unconfigured app
      looks the same.
- [x] `Given_FluentSeedAccent.When_DarkBranchLacksPrimary_TheDefaultBranchDoesNotFillIt` asserted "the
      platform accent stands" as "the Default branch holds no `AccentFillColorDefault`". Same intent, now
      asserted as the platform value (`UISettings` AccentLight2).

## Results

2026-12-02, Release net10.0-desktop, Windows, filter `Given_`:

| Head | Before (`d44c880e`) | After |
|---|---|---|
| Fluent, Light / Dark | 251 passed | 257 passed (+6 new rows) |
| Simple, Light / Dark | 618 passed + 1 skipped | unchanged (does not reference `Uno.Fluent.WinUI`) |

- The new test is `HAS_UNO` only, like the other rendered-accent tests: on WinUI the built-in controls bind
  XCR's brushes regardless (spec 05 §9.2). The WinAppSDK head was not run (needs the in-app runner).
- `dotnet format whitespace --verify-no-changes` clean on the changed projects.

# Material v3 — progress

Plan: [plan.md](plan.md). Research: [research.md](research.md).

Branch: `dev/doti/temp-material-v3` (temporary; it carries working notes like this file).

## Phase 0 — v3 scaffolding

### Uno.Themes

- [x] `MaterialConstants.ResourcePaths.Version3` (`MergedPages`, `SemanticStyles`)
- [x] `material-common.props`: `mergedpages.v3.xaml` output and inputs (`Styles/Controls/v3`, `Styles/Application/v3`, `Styles/Application/Common`); `v3/SemanticStyles.xaml` kept out of the merge; `v3/_Resources.xaml` removed from `None`
- [x] `Styles/Controls/v3/` and `Styles/Application/v3/`: copies of v2 (only comments differ)
- [x] `MaterialExpressiveTheme : MaterialTheme` (D1): overrides `DefaultStylesSource` and `SemanticStylesSource`; inherits `CappedRadii` and `FontFamilyAliasKeys` while the v3 keys match v2
- [x] Colour hooks (plan step 7): no new `BaseTheme` virtual — see Deviations
- [x] Sample head: `MaterialThemeVersion` selects v2/v3 from `UNO_THEMES_MATERIAL_VERSION` (`3` = v3) at startup; the shell shows a "Material v3" toggle (via `SampleThemeHelper.VariantSwitch`, shared, hidden in the other heads) that swaps the app theme and rebuilds the shell, keeping the open sample, light/dark choice and `ThemeColors`
- [x] Runtime tests: every Material test builds its scoped theme with `MaterialThemeVersion.Create()`, so the whole suite runs on either version; new `Given_MaterialExpressiveTheme` (version wiring, and a guard that the app theme matches the selected version)
- [x] CI: `MaterialV3` leg in `build/stage-runtimetests-desktop.yml` (same head, `UNO_THEMES_MATERIAL_VERSION=3`)
- [x] `check-xaml-resource-keys.ps1`: separate `Material v2` / `Material v3` scopes; the Material head's pages are checked against both
- [x] Docs: preview section in `doc/material-getting-started.md`; `AGENTS.md` and the runtime-tests skill mention v3
- [ ] `GenerateStyleDocs.cs`: deferred to Phase 6 — it reads `Styles/Controls/v2` explicitly, so the v3 copies do not affect it, and v3 pages would duplicate v2's until v3 diverges
- [ ] C# Markup (`Uno.Material.WinUI.Markup`): no v3 entry point yet (follow-up)

### Uno.Toolkit.UI

- [x] Done on unoplatform/uno.toolkit.ui `dev/doti/temp-material-v3`: `Styles/Controls/v3`, `mergedpages.v3.xaml`, `Themes/MaterialExpressiveToolkitStyles.xaml`, `MaterialExpressiveToolkitTheme : MaterialExpressiveTheme`, sample toggle, runtime tests on both versions (`MaterialV3` CI leg). Details and results in that branch's `specs/material-v3/progress.md`.
- [ ] That branch only compiles against a Uno.Themes package containing `MaterialExpressiveTheme` (plan step 9). It was validated against this branch packed locally (`9.1.0-local.mv3.1`); its CI stays red until a Uno.Themes dev build with v3 is published and `UnoThemesVersion` is bumped.

## v3 resource graph (plan step 8)

`MaterialExpressiveTheme` is built by `BaseTheme` exactly like `MaterialTheme`; only the two URIs differ. Lookup order, highest precedence first:

| Layer | Owner (file / code) | Rebuilt |
|---|---|---|
| Consumer font override | `FontOverrideSource` / `FontOverrideDictionary` | on change |
| Theme-specific additions | `AddThemeSpecificResources` (none for Material) | every pass |
| Typeface aliases, typefaces | `BaseTheme.GenerateFontFamilyAliases` / `GenerateFontFamilyScale` (only when `DefaultFontFamily` is set) | on change |
| Colours: consumer override → semantic brushes → seed palette → base palette (`colorOverride` ctor arg) → `SharedColorPalette.xaml` | `BaseTheme.BuildColorLayer` | every pass |
| Density, capped radii, shape, spacing | `BaseTheme.ScaleGeneration` | on change |
| Semantic aliases and portable lightweight resources | `Styles/Controls/v3/SemanticStyles.xaml` (`SemanticResources`, merged once) | never |
| Static styles (own keys) | `Generated/mergedpages.v3.xaml` ← `Styles/Controls/v3/**`, `Styles/Application/v3/**`, `Styles/Application/Common/**` | never |
| Converters, fonts | merged by `Styles/Application/Common/BaseDictionaries.xaml` | never |
| Shared typography | `Uno.Themes/.../SharedTypography.xaml` (`SemanticResources`, inserted first) | never |

One owner per key: in Phase 0 every key has the same owner as in v2. When the generator lands (Phase 1 / S), each generated key is emitted into exactly one file, the copied declaration is removed from the v3 files, and `SemanticStyles.xaml` stops declaring values the generator owns (it currently also declares sizes, padding, corners and colours, lines 136-144 and 209-226).

## Deviations from the plan

- **D1:** `MaterialExpressiveTheme` derives from `MaterialTheme` rather than `BaseTheme` (or a new `MaterialThemeBase`). It is a Material theme, so `GetTheme() is MaterialTheme` keeps working, and nothing in `MaterialTheme` had to move.
- **Step 7 (colour hooks):** no new virtual. The constructor's `colorOverride` already becomes `_baseColorOverride`, a layer `BuildColorLayer` passes to `SemanticBrushUpdater`, below the seed palette and the consumer override. That is how `SimpleTheme` injects its palette. v3 will pass its palette (state opacities, default colours) the same way, merging the consumer's `colorOverride` into it, in Phase S with the first v3 value. The generator hook comes with the `DynamicScheme` port in Phase 2.
- **Step 1:** no `Version3.Typography` constant. `Version2.Typography` points at a file that does not exist and nothing reads it.

## Validation

Machine: Windows 11, .NET SDK 10.0.401, Skia desktop head (Win32). Baseline: `master` `3d3bcb43`.

- **Compile:**
  - `dotnet build Uno.Themes.sln -c Debug -p:TargetFrameworkOverride=desktop`: succeeded.
  - `MaterialSampleApp` and `SimpleSampleApp`, `net10.0-desktop`, Debug and Release: succeeded. The new files add no warnings (an obsolete-API warning from the first draft of `MaterialThemeVersion` was fixed).
- **Runtime (desktop, `--runtime-tests`):**

  | Head | Build | Version | Result |
  |---|---|---|---|
  | Material | Debug | baseline `master` | 143 / 143 passed |
  | Material | Debug | v2 | 145 / 145 passed |
  | Material | Debug | v3 | 145 / 145 passed |
  | Material | Release (real merge) | v2 | 146 / 146 passed |
  | Material | Release (real merge) | v3 | 146 / 146 passed |
  | Simple | Release | — | 423 passed, 0 failed, 1 skipped (`When_BaseThemeIsCollected_…`, pre-existing `[Ignore]`) |

  The Debug counts include an earlier draft of the new tests; the Release counts are the final code.
  The window must not be minimized: a minimized window never lays out and every `WaitForLoaded` times out.
- **Runtime (rendering):** every Material sample page (33) rendered to a bitmap in Light and Dark, on v2, on v3, and on v2 again for run-to-run noise. 55 of 66 v2/v3 pairs are pixel-identical. Of the 11 others:
  - 9 also differ between the two v2 runs: progress animations, flyouts, button and FAB hover and shadow anti-aliasing.
  - `DesignTokensSamplePage` (Light and Dark, 544 px): the page prints the active theme type, `MaterialTheme` vs `MaterialExpressiveTheme`.
  - `ToggleButtonSamplePage` Dark (1573 px): the sample chrome's own "See Xaml" button in a hover state.

  Conclusion: v3 renders identically to v2 on desktop. The capture harness is a temporary runtime test and is not committed.
- **Runtime (toggle):** with a temporary hook, the Material head started on v2 and on v3 (environment variable), then flipped the toggle twice. Each pass logged the app theme type, a rebuilt `Shell`, the open sample kept (`DesignTokensSamplePage`) and the toggle state, all as expected; the pane shows "Material v3" next to the switch.
- **Checks:** `check-xaml-resource-keys.ps1` passes. A bogus key injected into a v3 file was reported under `[Material v3]`, then removed. `dotnet xstyler --passive` (34 touched XAML files), `dotnet format whitespace --verify-no-changes` and `GenerateStyleDocs.cs --check` pass.
- **Not run:** WASM, WinAppSDK, Android, iOS.

## Review

- v3 doubles the shipped Material XAML (Release `mergedpages.v2.xaml` and `mergedpages.v3.xaml` are both ~700 KB). An app only loads the one it merges; `UnoXamlResourcesTrimming` applies to both. Removing v1 (Phase 9) gives back ~435 KB.
- Toolkit Phase 0 is done on its branch but cannot pass CI until a Uno.Themes package with `MaterialExpressiveTheme` is published; see the Toolkit checklist.

## Phase 1 — token pipeline

Design, sources, merge rules and mapping forms: [token-pipeline.md](token-pipeline.md).

- [x] `build/material-tokens/MaterialTokens` (console) and `MaterialTokens.Tests` (MSTest), isolated from the repo-root props
- [x] `upstream.lock.json`: Compose `androidx/androidx@76990c6` (41.1.19) and Flutter `flutter/packages@8dd3f95` (38.2.83), with per-file SHA-256 hashes (132 + 162 files)
- [x] Parsers for both sources (one expression grammar), with unknown forms reported as `issues`
- [x] `tokens.json`: 4,667 tokens, md names with `@context`, Compose/Flutter alignment, precedence by token version and outdated markers, 0 issues; the 18 disagreements reviewed (list in token-pipeline.md)
- [x] `token-map.json` and the XAML emitter (`Double`, `Int32`, `Duration`, `KeySpline`, `CornerRadius`, `String`, `FontWeight`, `CharacterSpacing`, `BrushAlias`, `ColorAlias`; top-level or per-theme with contexts); a missing token, a wrong type or a key generated twice fails the run
- [x] First slice: `Styles/Application/v3/Tokens/Motion.xaml`, 50 new v3 keys (durations, easings, standard and expressive springs); nothing consumes them yet, so v3 visuals are unchanged
- [x] Commands: `build`, `generate`, `check`, `check --upstream`, `bump <id> <commit>` (prints the token diff)
- [x] CI (`build/stage-code-style.yml`): tool formatting, `dotnet test`, offline `check`
- [x] Attribution: `THIRD-PARTY-NOTICES.md`; license and version in each generated file's header
- [x] `AGENTS.md`: generated token resources section
- [ ] `--verify-dsdb`: not implemented (see token-pipeline.md, deviations)
- [ ] Toolkit: consumes the same pipeline when its first generated output lands (Phase S)

### Notes for Phase S

- Component spring tokens: in Flutter 38.2.83 they reference the *standard* scheme's springs (0.9 / 1400); 38.2.50 referenced the expressive ones (0.6 / 800), and Compose resolves them through `MotionSchemeKeyTokens` at runtime. Map component springs to the scheme-relative keys (`fast.spatial`, …) of the active scheme, not to the literal numbers.
- The Uno default palette is not the M3 baseline (`#5946D2` vs `#6750A4`), so `md.sys.color.*@light/@dark` values are a reference only; v3 colours come from the palette generator (Phase 2), and component colours map through `BrushAlias`.
- `md.sys.motion.easing.emphasized` is Compose's cubic approximation; Flutter's true value is an SVG path (`otherValue`).

### Validation (Phase 1)

- **Unit tests:** `dotnet test build/material-tokens/MaterialTokens.Tests`, 38 passed. Covers:
  - parsers on excerpts of the real files
  - precedence (newer, outdated, stale-file)
  - contexts
  - reference resolution
  - loose member pairing
  - typescale comparison
  - emitter forms, themed output, map errors
  - `tokens.json` round-trip
- **Pipeline:**
  - `build` gives 0 issues.
  - `check` and `check --upstream` pass.
  - A bump to the previous Flutter tokens (38.2.50) failed loudly, because the mapped motion tokens do not exist there, and listed every key.
  - Bumping back printed the token diff (27 added, 104 removed, 40 changed) and restored the pins.
- **Generated XAML:** passes `xstyler --passive` as emitted; `check-xaml-resource-keys.ps1` passes.
- **Runtime:** Material head, Release, desktop, 147/147 passed on both v2 and v3. The new test is `When_ExpressiveThemeCreated_Then_GeneratedMotionTokensResolve`.
- **Docs:** cSpell and markdownlint pass on `THIRD-PARTY-NOTICES.md`, `AGENTS.md` and `doc/material-getting-started.md`.
- **Code review:** an agent review found 5 issues; all are fixed, each with a regression test that was seen failing without its fix:
  1. Generated files were compared byte-for-byte, so CI's LF checkout would have failed `check` on every run. Now the tool generates LF, writes with the file's own line endings, and compares regardless of them. Verified on an LF-only checkout of the branch: `check` passes, 38/38 tests.
  2. A `ref` could describe the losing value; 5 tokens were affected, such as the light `on-*-container` tones and a button shape. Now the ref travels with the winning value; 0 mismatched refs remain.
  3. The Kotlin parser dropped trailing text after a value (`2.0.dp * 2`, `1e-3`). It is now an error.
  4. A Flutter token without its `/// md.*` line vanished. It is now an issue, and extra `///` lines are tolerated.
  5. A failed `bump` left the lock half-updated. The lock and `tokens.json` are now written only after the upstream read succeeds.
- Totals after the fixes: 38 unit tests; `tokens.json` unchanged except the 5 refs; 0 issues.

## Phase S — spike

Goal: prove the v3 approach end to end on foundations plus seven components, then decide go/no-go.

### Foundations: M3 color roles

- [x] 20 new roles in the shared palette, in both themes:
  - `SurfaceDim`, `SurfaceBright`, `SurfaceContainer{Lowest,Low,,High,Highest}`
  - `{Primary,Secondary,Tertiary}Fixed`, `…FixedDim`, `On…Fixed`, `On…FixedVariant`
  - `Scrim`
- [x] Default values come from Uno's own palette at the M3 tones (not the M3 baseline): the neutral palette is taken from `OnSurface` (`#1C1B1F`), the fixed roles from each key color. Simple uses neutral grays.
- [x] The new roles are **stateless**: base brush only. `ThemesConstants.StatelessBrushColorKey` became the set `StatelessBrushColorKeys`, and the brush key table now holds one key for those roles, so `Apply` does no extra lookups.
- [x] `SharedColors.xaml` declares the 20 brushes in all three theme dictionaries (the key-equality test enforces it).
- [x] Seed generation: containers at neutral tones 87/98/100/96/94/92/90 (light) and 6/24/4/10/12/17/22 (dark); fixed roles at 90/80/10/30 in both themes. Scrim is pinned like Error, so the base value survives a seed.
- [x] C# Markup: `Theme.Colors` / `Theme.Brushes` accessors (`Surface.ContainerHigh`, `Primary.Fixed`, `OnPrimary.FixedVariant`, `Scrim.Default`, …).
- [x] Docs: `material-colors.md` (colors, stateless brushes), `seed-colors.md` (Scrim not seeded).
- Naming: Uno keeps `PrimaryInverse` (M3 `inverse-primary`) and `SurfaceInverse` (M3 `inverse-surface`).

Validation:

- **Runtime, Simple head** (Release, desktop): 435 passed, 0 failed, out of 436 cases. New: `When_SeedIsSet_Then_SurfaceContainersUseTheM3Tones` (7 rows), `When_SeedIsSet_Then_FixedRolesAreTheLightContainerPairInBothThemes` (3 rows), `When_NoSeedIsSet_Then_SimpleSurfaceContainersAndFixedRolesFollowM3`, and `When_SeedIsSet_Then_PinnedRoleBrushesKeepTheBasePalette` (Error, Scrim). The existing role sweep and brush key-equality tests now cover the 20 roles.
- **Runtime, Material head** (Release, desktop): 148/148 on both v2 and v3. New: `When_NoSeedConfigured_Then_SurfaceContainersAndFixedRolesFollowM3`.
- **Checks:** `xstyler --passive` and `check-xaml-resource-keys.ps1` pass; markdownlint and cSpell pass on the docs; the Markup project builds.

### Foundations: Expressive corner radii

- [x] `Radius800` (32, *extra-large increased*) and `Radius1200` (48, *extra-extra-large*) in the shared shape scale, multipliers 8 and 12, with the usual `CornerRadius` and directional companions. Values match `md.sys.shape.corner-value.*` in `tokens.json`. They scale with `DefaultCornerRadius` like every other step; nothing consumes them yet.
- [x] Docs: `design-tokens.md` shape table.
- Validation: Material head (Release, desktop, v2), 151/151, with new rows in `When_CornerRadiusSet_Then_RadiusTokenHasCorrectValue` and companion asserts.

### Foundations: v3 palette layer (state-layer opacities)

- [x] Generated `Styles/Application/v3/Tokens/StateLayers.xaml` from `md.sys.state.*`: `HoverOpacity` 0.08, `FocusedOpacity` 0.10, `PressedOpacity` 0.10, `DraggedOpacity` 0.16, and `LowOpacity` 0.38 (`md.sys.state.disabled.state-layer-opacity`).
- [x] `BaseTheme.PaletteSource` (internal virtual, like `CappedRadii`): a color/opacity layer over the shared palette and under the constructor override, seed and `Colors.OverrideDictionary`. `MaterialExpressiveTheme` points it at `StateLayers.xaml`; the file is excluded from the v3 XamlMerge.
- Deviation from the plan, which said the v3 palette could ride on the constructor `colorOverride` like `SimpleTheme`: `SafeMerge` nests the consumer override *under* the palette, so the palette's own opacities would beat the consumer's, and the consumer's themed colors would fall to the plain lookup that resolves against the app theme. A separate layer keeps the precedence right; a test pins it.
- Decision, disabled opacities in v3:
  - Disabled **content** is 0.38 in 87 component tokens. v2 splits it: CheckBox, RadioButton, IconButton, text inputs and pickers use `OnSurfaceLowBrush` (0.32), buttons and FABs `OnSurfaceDisabledBrush` (0.12). v3 maps M3's 0.38 to `LowOpacity`, which fixes the first group now; the Button/FAB refresh moves their disabled labels to the Low brush.
  - `LowOpacity` has 19 non-disabled uses in v3 (placeholders, date-picker borders, the dialog smoke layer, rating). They are v2 stand-ins for M3 roles (`OnSurfaceVariant`, `Outline`, `Scrim`) and move to those roles in their component phase; until then they render at 0.38 instead of 0.32.
  - Disabled **containers** stay at `DisabledOpacity` 0.12, the value of chips, cards' outlines and text-field outlines. The Expressive buttons and icon buttons use 0.10; that difference is left as a recorded approximation.
  - `SelectedOpacity` and `MediumOpacity` have no M3 counterpart and keep their v2 values.
- [x] Docs: `material-colors.md` opacity table with the v3 column; the v3 preview note in `material-getting-started.md`; `token-pipeline.md`.

Validation:

- **Runtime, Material head** (Release, desktop): 155/155 on v2 and on v3. New in `Given_MaterialExpressiveTheme`: `When_ThemeCreated_Then_StateOpacitiesFollowItsVersion` (v2 and v3 rows; resources and brushes), `When_ExpressiveThemeHasColorOverride_Then_ItBeatsTheV3Opacities`, and `When_CheckBoxIsDisabled_Then_ItsLabelUsesTheVersionDisabledContentOpacity` (rendered; asserts the version the head runs, since the alias resolves against the app theme).
- **Negative check:** with `PaletteSource` returning `null`, the v3 run of `Given_MaterialExpressiveTheme` failed exactly those 3 tests (8 cases, 5 passed).
- **Runtime, Simple head:** 435 passed, 0 failed (unchanged).
- **Checks:** `MaterialTokens check`, `xstyler --passive`, `check-xaml-resource-keys.ps1`, `dotnet format whitespace`, markdownlint and cSpell pass. The merged `mergedpages.v3.xaml` does not contain the opacities.

### Foundations: elevation levels and emphasized type scale

- [x] Generated `v3/Tokens/Elevation.xaml`: `MaterialElevationLevel0`–`5` (0, 1, 3, 6, 8, 12 dp, `md.sys.elevation.level*`), for `ElevatedView.Elevation`. Top-level, like the motion tokens. Unoplatform/Uno.Themes#936 (surface tint) stays superseded: v3 expresses tonal elevation with the surface-container roles.
- [x] Generated `v3/Tokens/EmphasizedTypography.xaml`: 15 `{Role}EmphasizedFontWeight` keys in the Default/Light/HighContrast theme dictionaries, like `v3/Typography.xaml`. Emphasized differs from the baseline only in weight (400→500; Title Medium/Small and the Labels 500→700); Roboto is a variable font, so both render.
- [x] `Material{Role}Emphasized` TextBlock styles in v3 `TextBlock.xaml`, `BasedOn` the baseline style.
- Decision: no `{Role}Emphasized` semantic aliases yet. The semantic keys are shared with Simple and Cupertino, which have no emphasized scale; a Material-only alias would break switching design systems. Revisit with the Phase 2 typography work.
- [x] Docs: the v3 preview note in `material-getting-started.md`.

Validation:

- **Runtime, Material head** (Release, desktop): 158/158 on v2 and on v3. New: `When_ExpressiveThemeCreated_Then_GeneratedElevationLevelsResolve` and `When_EmphasizedTextStyleApplied_Then_ItKeepsTheRoleSizeAtTheHeavierWeight` (rendered `TextBlock`; Title Medium 16/700, Body Large 16/500). The rendered test uses a container-scoped theme and passes under the v2 app theme too, since the weight is a `ThemeResource` setter in the same theme rather than an app-scope alias.
- **Checks:** `MaterialTokens generate`/`check`, `xstyler --passive`, `check-xaml-resource-keys.ps1`.

### Foundations review

A code-review agent read `36645a1d..5f48b671` (the foundations above). It found no bug in the stateless brush keys, the role lists, the palette layering, hot reload or the toolkit inheritance. It found one design issue, fixed below: the dark surface containers clashed with v2's background and surface tones (`SurfaceContainerLow` equal to `Background`, and `Surface` above `SurfaceContainer`), and the ladder tests did not compare the containers with the page.

### Foundations: v3 background and secondary-text tones

- [x] v3 `BackgroundColor` at Material 3's surface tone: neutral 98 (`#FDF8FD`) light, 6 (`#141317`) dark. The ladder is now Lowest < Background < Low < … < Highest in both themes.
- [x] v3 light `OnSurfaceVariantColor` at neutral variant 30 (`#47464F`). v2's `#8A8494` is tone 56, about 3.6:1 on white, below WCAG AA for text; it showed up on the v3 outlined button labels. Dark `#C9C5D0` is already neutral variant 80.
- [x] Seeded: `SeedColorPaletteGenerator.Generate(…, material3Background)`, switched on by `BaseTheme.UsesMaterial3BackgroundTones` (`MaterialExpressiveTheme` returns true). The flag is part of the single-entry cache key.
- [x] The hook became `BaseTheme.PaletteSources` (a list). v3 layers the hand-written `v3/ColorPalette.xaml`, then the generated `Tokens/StateLayers.xaml`, both excluded from the v3 merge.
- Deferred to Phase 2: v3 `SurfaceColor` stays at v2's tone (light 100, dark ~19), so containers on `Surface` still read as sunk in dark mode. Moving `Surface` to 98 / 6 now would flatten every v3 control that still sits on `Surface` (menus, dialogs, cards); it moves once those controls use the container roles.
- Validation: `When_ExpressiveTheme_Then_BackgroundSitsBetweenTheLowestAndLowContainers` (unseeded and seeded; also asserts OnSurfaceVariant tone 30) and `When_MaterialTheme_Then_BackgroundKeepsItsV2Tones` (v2 unseeded and seeded). Material 178/178 on v2 and v3; Simple 435 passed, 0 failed.

### Component: Button

- [x] **Sizes:** `Material{Kind}Button{Size}Style` for the five kinds (`Elevated`, `Filled`, `FilledTonal`, `Outlined`, `Text`) and the sizes `XSmall` (32), `Small` (40, the default), `Medium` (56), `Large` (96) and `XLarge` (136). Height, padding (leading = trailing, checked when mapping), icon size, icon-label space and outline width come from `md.comp.button.{size}.*`, generated into `v3/Tokens/ButtonSizes.xaml` as `MaterialButton{Size}*` keys. The label uses the token's type role (Label Large, Title Medium, Headline Small, Headline Large). `Small` is an empty `BasedOn` of the kind style, so the default keeps following density and spacing.
- [x] **Shapes:** round by default (half the height); square via `CornerRadius="{ThemeResource MaterialShapeButton{Size}SquareCornerRadius}"`. Both are capped radii in `MaterialExpressiveTheme.CappedRadii` (v2's list plus 9 entries), so they scale with `DefaultCornerRadius` and `0` still squares them.
- [x] **Template (v3 only):** the icon sits in a `Viewbox` sized by `ControlExtensions.IconWidth`/`IconHeight`; a spacer bound to the new `ControlExtensions.IconSpacing` attached property separates it from the label, only when both are present. `ButtonContentMargin` is 0 in v3. Removed from v3 as dead: `ButtonIconMinWidth`, `ButtonIconHorizontalAlignment`, `ButtonIconVerticalAlignment`, `TextButtonIconMargin`, the text-button margin converter. New: `ButtonIconSize` (20), `ButtonIconSpacing` (`Space100`).
- [x] **Colors (Expressive tokens):** Elevated on `SurfaceContainerLow`; Outlined label and icon `OnSurfaceVariant` on an `OutlineVariant` border (state layers follow), no disabled container; disabled labels and icons on the Low brush (0.38) for every kind; Text button padding 16 like the others.
- [x] **Bug carried from v2, fixed in v3:** the outlined `Disabled` state set `Root.BorderBrush` from `OutlinedButtonBackgroundDisabled` (documented as a quirk in `doc/styles/Button.md`). v3 now sets background and border from their own keys; v2 is unchanged.
- [x] Token tool: `Thickness` and `HorizontalThickness` forms, with unit tests.
- [x] Docs: v3 section in `doc/styles/Button.md` (outside the generated region); preview note in `material-getting-started.md`.
- New public API (preview, to confirm at the gate): `ControlExtensions.IconSpacing`. A shared template has no other per-instance way to vary the icon gap by size.
- Deferred, with reasons:
  - **Pressed shape morph** (8 / 8 / 12 / 16 / 16 corner while pressed, spring). A shared template cannot read a per-size value in a visual state (no bindings in `Setter.Value` on WinUI), so it needs code: proposal is an attached `PressedCornerRadius` plus a small behavior that drives an effective radius from `ButtonBase.IsPressed`, which also allows the spring later.
  - **Focus ring** (3 dp, 2 dp outset, `Secondary`). The focus state layer stays; the ring is a template addition for the Button and IconButton pass.
  - **Disabled container 0.10** (Expressive buttons) vs `DisabledOpacity` 0.12, shared with chips and outlines.
  - **Toggle (selected) shapes and colors** belong with IconButton/toggle buttons.
  - **Semantic aliases for sizes:** none, like the emphasized type scale; sizes are Material-only.

Validation:

- **Runtime, Material head** (Release, desktop): 178/178 on v2 and on v3. New `Given_MaterialExpressiveButton`: `When_SizeStyleApplied_Then_TheButtonRendersThatSize` (5 sizes; realized height, padding, corner, label size, icon box and spacer width), `When_SquareShapeRequested_Then_EachSizeHasItsM3Corner` (5), `When_ButtonRendered_Then_ItUsesTheVersionColors` (4, version-aware against the app theme), `When_OutlinedButtonIsDisabled_Then_ItKeepsItsOutline`, `When_FilledButtonIsDisabled_Then_ItsLabelUsesTheVersionDisabledContentOpacity`. `Given_SemanticResources.When_LightweightBrushesResolve_Then_ButtonStateValuesArePreserved` now expects the Low brush for v3 disabled labels.
- **Runtime, Simple head:** 435 passed, 0 failed.
- **Token tool:** 38 unit tests pass; `check` up to date.
- **Comparison sheets:** v2 defaults and the v3 defaults, XS–XL rows per kind and square row, Light and Dark, rendered with `RenderTargetBitmap` by a temporary harness (not committed). The first sheet showed the outlined label contrast and the missing disabled outline, both fixed above.
- **Checks:** `xstyler --passive`, `check-xaml-resource-keys.ps1`, `GenerateStyleDocs --check`, markdownlint, cSpell.

### Component: IconButton (Uno.Themes#807)

- [x] Four kinds: `MaterialIconButtonStyle` (standard; the `IconButtonStyle` alias is unchanged), `MaterialFilledIconButtonStyle` (Primary / OnPrimary), `MaterialFilledTonalIconButtonStyle` (SecondaryContainer / OnSecondaryContainer) and `MaterialOutlinedIconButtonStyle` (OutlineVariant border, OnSurfaceVariant icon). Disabled icons on the Low brush (0.38); filled and tonal disabled containers on `OnSurfaceDisabledBrush`.
- [x] New template: a container `Grid` with the control's corner radius, hover/pressed and focus state layers in the icon color at the state opacities (M3; v2 drew Primary ellipses), and the icon content in a `Viewbox` sized by `IconWidth`/`IconHeight` (24 by default, `IconButtonIconSize`).
- [x] Sizes: `Material{Kind}IconButton{Size}Style`, XSmall to XLarge; generated `MaterialIconButton{Size}ContainerSize`, `IconSize` and `MaterialOutlinedIconButton{Size}BorderThickness`. The default width equals the height for every size (icon + 2 × default leading space, asserted when mapping). Radii reuse the button's round and square capped radii (same tokens).
- [x] Removed from v3 as dead: `IconButtonEllipse*` (fills and alignments) and `IconButtonOpacity*`. The toolkit does not reference them.
- [x] Docs: icon-button subsection in `doc/styles/Button.md`.
- Deferred: narrow and wide widths (`md.comp.icon-button.*.{narrow,wide}.leading-space`), toggle (selected) icon buttons with their shape and color changes (they need `ToggleButton` styles), and the pressed morph and focus ring, as for Button.
- No semantic aliases for the new kinds; they are Material-only.

Validation:

- **Runtime, Material head:** 187/187 on v2 and on v3. New: `When_IconButtonSizeApplied_Then_ItRendersThatSize` (5 sizes; realized width, height, corner and icon box) and `When_IconButtonKindRendered_Then_ItUsesItsM3Colors` (filled, tonal, outlined; container-scoped, roles identical in v2 and v3).
- **Comparison sheet:** the four kinds XS–XL plus disabled, Light and Dark.
- **Checks:** `xstyler --passive`, `check-xaml-resource-keys.ps1`, `MaterialTokens check`.

### Components: ToggleSwitch and CheckBox

Both were already close to `md.comp.switch` / `md.comp.checkbox` in v2 (52 × 32 track, 16 / 24 / 28 handle, 16 icon, 40 state layer; 18 px box, 2 px stroke, radius 2, 40 state circle), so v3 only changes colors:

- [x] ToggleSwitch: unselected track `SurfaceVariant` → `SurfaceContainerHighest`; unselected handle `OnSurfaceVariant` → `Outline` (hover, focus and pressed stay `OnSurfaceVariant`). Disabled already matches (track at 0.12, handle on the Low brush, now 0.38).
- [x] CheckBox: disabled checked and indeterminate glyph `OnPrimary` → `Surface`. Disabled box and outline get 0.38 from the v3 Low brush.
- [x] Docs: v3 notes in `doc/styles/ToggleSwitch.md` and `doc/styles/CheckBox.md`.
- Known gap, from the deferred `Surface` re-tone: in dark mode the disabled selected switch handle (`Surface`, about tone 19) has little contrast against its disabled track, in v2 and v3 alike.
- Not in scope: the Expressive switch has no new sizes; the checkbox error state has no WinUI counterpart.

Validation:

- **Runtime, Material head:** 188/188 on v2 and on v3. New `Given_MaterialExpressiveSelectionControls` (rendered, version-aware against the app theme): `When_ToggleSwitchIsOff_Then_ItUsesTheVersionTrackAndHandle` (colors and the M3 sizes) and `When_CheckedCheckBoxIsDisabled_Then_ItsGlyphUsesTheVersionColor` (glyph color, 18 px box, radius 2).
- **Comparison sheet:** switches (off, on, disabled) and check boxes (unchecked, checked, indeterminate, disabled) for v2 and v3, Light and Dark.

### Component: TextBox and PasswordBox (Uno.Themes#1400)

- [x] **Supporting text** from the built-in `TextBox.Description` / `PasswordBox.Description` (the issue's suggestion; no new API). The filled and outlined templates gain a `DescriptionPresenter` part below the field: Uno and WinUI show and hide it by name when `Description` changes. Body Small, `OnSurfaceVariant`, 16 px start and 4 px top (`md.comp.*-text-field.supporting-text`); disabled on the Low brush (0.38).
- [x] Template change: a new `LayoutRoot` grid (rows `*` and `Auto`, as in WinUI's own TextBox template) carries the visual states; the field container keeps `x:Name="Root"` (or its first grid) with `MinHeight` bound to the control's, so the field stays 56 / 58 px when supporting text appears.
- [x] Filled container `SurfaceVariant` → `SurfaceContainerHighest`, also on hover: v2's hover brush is a translucent `OnSurfaceVariant` that would read lighter than the v3 container. The M3 hover state layer (on-surface 0.08) is deferred.
- [x] Outlined focus outline 2 → 3 px (`md.comp.outlined-text-field.focus.outline.width`, both sources agree); TextBox hover outline 2 → 1 px (M3 hover keeps 1 px in `OnSurface`). The filled focus indicator stays 2 px (both sources: height 2; Flutter's extra `thickness 3` is not used).
- [x] Docs: v3 sections in `doc/styles/TextBox.md` and `doc/styles/PasswordBox.md`.
- Known: like WinUI's template, the field row is `*`, so a text box stretched taller than its content (for example next to a taller sibling in a horizontal `StackPanel`) grows its field; set `VerticalAlignment="Top"` to prevent it. v2 behaves the same.
- Deferred: error and counter text (no WinUI property), disabled filled container at 0.04 (v3 keeps `OnSurfaceDisabledBrush`, 0.12).

Validation:

- **Runtime, Material head:** 195/195 on v2 and on v3. New `Given_MaterialExpressiveTextField`: `When_DescriptionIsSet_Then_SupportingTextShowsBelowTheField` (filled and outlined TextBox and PasswordBox: presenter visible, Body Small, 4 px below an unchanged field, collapsed without `Description`), `When_FilledTextBoxRendered_Then_ItsContainerIsSurfaceContainerHighest`, `When_OutlinedTextBoxIsFocused_Then_ItsOutlineIs3pxWide`.
- **Comparison sheet:** filled and outlined fields with label, placeholder, password and disabled, with supporting text, v2 and v3, Light and Dark.

## Phase 2 — remaining controls (started)

The spike controls are done (toolkit runtime validation pending, see the toolkit progress file). Phase 2 continues on the same branches; the go/no-go record is pending.

### Surfaces on container roles

- [x] v3 lightweight keys moved off `Surface` / `SurfaceVariant` to the Material 3 container roles: `MaterialContentDialogBackground`, `DatePickerFlyoutPresenterBackground`, `FabSurfaceBackground*` → `SurfaceContainerHigh`; `ComboBoxDropDownBackground*` and the flyout, menu and menu item styles → `SurfaceContainer`; `NavigationViewPaneBackground`, `NavigationViewDefaultPaneBackground` → `SurfaceContainerLow` (the modal drawer's role; the standard drawer's `Surface` would be flush with the page); `CalendarDatePickerBackground*`, `DatePickerButtonBackground*` → `SurfaceContainerHighest` (filled fields); `ProgressBarBackground`, `SliderTrackFill` → `SecondaryContainer` (Expressive tracks); the switch's unselected icon → `SurfaceContainerHighest`; the menu separator → `OutlineVariant`.
- [x] Dialog scrim: `ScrimBrush` at 0.32 (`MaterialContentDialogSmokeLayerOpacity`). v2 used `OnSurfaceLowBrush`, a light veil in dark mode.
- [x] Toolkit: `CardContentControl` filled / elevated and the elevated chip moved to `SurfaceContainerHighest` / `SurfaceContainerLow`, like `Card`.
- What stays on `Surface` is where M3 puts it: the top app bar (`CommandBar`, toolkit `NavigationBar`), the NavigationView content area, outlined cards, the disabled check glyph and selected switch handle.

### v3 Surface re-tone (resolves the foundations deferral)

- [x] v3 `SurfaceColor` = `BackgroundColor` = neutral 98 / 6 (`#FDF8FD` / `#141317`) in `v3/ColorPalette.xaml`; seeded, `UsesMaterial3SurfaceTones` (renamed from `UsesMaterial3BackgroundTones`) makes the generator use 98 / 6 for both.
- [x] The ladder is now Lowest < Surface = Background < Low < … < Highest in both themes; in dark mode the disabled selected switch handle gains contrast (the gap noted for the switch).
- Validation: `When_ExpressiveTheme_Then_PageAndSurfaceSitBetweenTheLowestAndLowContainers` (unseeded and seeded) and `When_MaterialTheme_Then_BackgroundAndSurfaceKeepTheirV2Tones`; `When_ExpressiveThemeCreated_Then_SurfacesUseTheirM3ContainerRole` (9 keys) and `When_ExpressiveThemeCreated_Then_TheDialogScrimIs32Percent`.

### FAB

- [x] Icon sizes per `md.comp.fab`: 24 (small and default; v2 had 16) and 36 (large; v2 had 24), paddings adjusted so the containers stay 40 / 56 / 96.
- [x] Medium FAB (new in Expressive): 80 px, 28 px icon, 20 px corner (capped radius `MaterialShapeFabMedium`, 5 × base, cap 24), in the four colors.
- [x] `BorderThickness` 0 on the four base FAB styles: the default Button style otherwise adds its 1 px border, so every v2 FAB is 2 px larger than M3. v2 is unchanged.
- Deferred: the solid-color FABs (`md.comp.fab.primary` / `secondary` / `tertiary`) and the Expressive extended-FAB sizes.
- Validation: `When_FabSizeApplied_Then_ItRendersTheM3Size` (small, default, medium, large: realized container, icon and corner). The first run caught the 2 px border.

Validation (this section): Material head, Release, desktop, 208/208 on v2 and on v3.

### Slider

- [x] New v3 template (`md.comp.slider`): the active track (`HorizontalActiveTrack`) is a `Border` around the control-sized `HorizontalDecreaseRect`; the inactive track (`HorizontalInactiveTrack`) fills the space after the thumb, with the stop indicator (`HorizontalStopIndicator`) at its end; the same for vertical. The thumb is the 4 × 44 handle with 6 px transparent margins, so the gaps fall out of the thumb's 16 px width; pressed narrows the handle to 2 px. A separate vertical thumb style lays the handle horizontally.
- [x] Keys: `SliderTrackThickness` and `SliderFillThickness` 16; `SliderThumbWidth` 16 and `SliderThumbHeight` 44 (the slider is 44 px tall, `SliderHorizontalHeight`); new `SliderHandleThickness`, `SliderHandleThicknessPressed`, `SliderHandleCornerRadius`, `SliderStopIndicator*`, `Slider{Horizontal,Vertical}InactiveTrackCornerRadius`. Disabled: tracks on the Disabled (0.12) and Low (0.38) brushes, handle on the Low brush; v2's hand-picked `MaterialSliderThumbDisabledBrush` is gone from v3.
- [x] Corners: the outer track ends use a new capped radius `MaterialShapeSliderTrack` (2 × base, cap 8 = half the track), so `DefaultCornerRadius="0"` still squares them. The shape scale gained a `{Radius}RightCornerRadius` companion (`0,r,r,0`), the mirror of `LeftCornerRadius`, for the inactive track. Deviation: M3's 2 px inner corners at the gap are square, so every corner follows the scale.
- [x] Existing tests made version-aware: `When_CornerRadiusChanges_Then_FormerLiteralsFollowTheScale` (v3 slider radius 8), `When_DefaultSpacingChanges_Then_ControlSizeKeysStayFixed` (`SliderFillThickness` 16), `When_LightweightScalarResolves_Then_SliderThumbWidthIsPreserved` (16).
- New: `When_SliderRendered_Then_ItIsTheExpressiveSlider` (realized track heights, handle size, both gaps, stop indicator, inactive track color).
- Deferred: the XS–XL slider sizes and inset icons (Flutter-only tokens), the value indicator bubble, the centered slider.
- Validation: Material 209/209 on v2 and v3; Simple 435 passed, 0 failed (the shape scale change). Comparison sheet: v2 and v3, Light and Dark, with disabled and vertical sliders.

### ProgressBar (UNVALIDATED — compile only)

- [x] New v3 template (`md.comp.progress-indicator.linear`): the determinate indicator, a 4 px gap (`ProgressBarTrackMargin`), then the `SecondaryContainer` track (`ProgressBarTrack`, now a `Border`) with a 4 px `Primary` stop indicator (`StopIndicator`) at its end. Indeterminate states keep WinUI's animation; the track spans the bar there and the stop indicator is hidden. New keys: `ProgressBarCornerRadius` (`MaterialShapeIndicator`), `ProgressBarTrackMargin`, `ProgressBarStopIndicatorSize`, `ProgressBarStopIndicatorFill`, `ProgressBarForegroundError`, `ProgressBarForegroundPaused`.
- Tests written, **not run**: `Given_MaterialExpressiveProgress` (determinate gap/stop/track color; indeterminate track span).
- Risk to check: the determinate layout puts `DeterminateProgressBarIndicator` in an `Auto` column; confirm the control's width computation (`SetProgressBarIndicatorWidth` uses `LayoutRoot.ActualWidth`) still gives 50% = 100 px on a 200 px bar, and that indeterminate animations still run over the full width. ProgressRing is unchanged.

## Handoff — how to verify (for the next agent)

State at handoff (2026-11-30): everything is committed and pushed on `dev/doti/temp-material-v3` in Uno.Themes and uno.toolkit.ui. The last **validated** Uno.Themes runs: Material head 209/209 on v2 and v3, Simple 435 passed / 0 failed (at commit `90876ef9`, the slider). After that, only the ProgressBar (above) is compile-checked.

1. **Uno.Themes Material head, both versions** (Windows, desktop):
   ```pwsh
   cd src
   dotnet build samples\MaterialSampleApp\MaterialSampleApp.csproj -c Release -p:TargetFrameworkOverride=desktop -p:PackageIcon=uno.png
   # -p:PackageIcon=uno.png skips the logo download in Directory.UnoMetadata.targets (it returns 403 from some networks)
   $dll = "samples\MaterialSampleApp\bin\Release\net10.0-desktop\MaterialSampleApp.dll"
   $env:UNO_RUNTIME_TESTS_RUN_TESTS = '{}'            # or '{"Filter":{"Value":"Given_MaterialExpressive"},"Attempts":1}'
   $env:UNO_RUNTIME_TESTS_OUTPUT_PATH = "<abs path>\rt.xml"
   $env:UNO_THEMES_MATERIAL_VERSION = ''              # v2; set to 3 for v3 (MaterialExpressiveTheme)
   dotnet $dll --runtime-tests="<abs path>\rt.xml"   # window must not be minimized; read NUnit XML for results
   ```
   Expect all passing on v2 and v3 (211 cases incl. the 2 new ProgressBar tests). If `Given_MaterialExpressiveProgress` fails, fix the v3 `ProgressBar.xaml` template, not the test values (they are the M3 tokens).
2. **Simple head** (BaseTheme/seed/shape-scale changes): same recipe with `samples\SimpleSampleApp`; baseline 435 passed, 0 failed (1 skipped).
3. **Checks** (all were green at `90876ef9`): `dotnet run --project build/material-tokens/MaterialTokens -- check`, `dotnet test build/material-tokens/MaterialTokens.Tests`, `dotnet xstyler -c Settings.XamlStyler --passive -f <changed xaml>`, `pwsh build/scripts/check-xaml-resource-keys.ps1`, `dotnet run build/scripts/GenerateStyleDocs.cs -- --check`, markdownlint/cSpell with `build/.markdownlint.json` / `build/cspell.json`.
4. **Toolkit** (uno.toolkit.ui, same branch): pack Themes locally (`dotnet pack Uno.Themes-packages.slnf -c Release -p:TargetFrameworkOverride=desktop -p:PackageVersion=9.1.0-local.mv3.3 -p:PackageIcon=uno.png -o <feed>`), then follow `specs/material-v3/progress.md` in the toolkit. The toolkit spike and Phase 2 changes there are **compile-only**; run the full Material head suite on v2 and v3 (baseline: 3 known unrelated failures) and `MaterialExpressiveToolkitControlsTests`. Note: the runtime-test engine relaunches the head in child processes; wait for the result file, and restore `Tests/TestPages/*.xaml` if a run is killed (hot-reload tests edit them).
5. **Visual check**: render v2 vs v3 comparison sheets (Light/Dark) for buttons, icon buttons, FABs, fields, selection controls, slider, progress bar; the capture harness used is not committed (a `[TestMethod]` that renders rows of controls with `RenderTargetBitmap` when `UNO_THEMES_CAPTURE_DIR` is set).

Open items after verification: go/no-go gate record (Phase S), pressed shape morph and focus ring (Button/IconButton), toggle icon buttons, RadioButton, ProgressRing, top app bar sizes, ListView, NavigationView rail, chips (toolkit), the remaining Phase 2 waves in plan.md.

Last-minute additions (compile/key-check only, not run): v3 `ProgressRingBackground` → `SecondaryContainerBrush` (M3 circular track; check it renders on the Lottie ring and on WinUI), and toolkit v3 `DividerSubHeaderForeground` → `OnSurfaceVariantBrush`. Build note: `-p:PackageIcon=uno.png` works for the sample heads, but a library project that packs on build then fails with NU5046; build libraries with `-p:GeneratePackageOnBuild=false` instead.

# Material v3 — latest Material 3 (Expressive) visuals for Uno.Material and Uno.Toolkit.UI.Material

Status: **plan (decisions confirmed 2026-11-29)**. Progress is tracked in `progress.md` (same folder).
Research basis: `research.md` (same folder). Upstream pins as of 2026-11-29.

## Goal

Ship an **opt-in `v3` Material style set** that matches the current Google Material 3 design
(including the 2025 "Expressive" update and the 2026 refinements), generated from Google's
open-source token sources instead of hand-copied values. `v2` stays the default until the next
major release. At that point v3 becomes the default, v2 is deprecated and v1 is removed (D10).

**In scope:**
- All foundation tokens: colour, typography, shape, container-based elevation, state, motion and spacing.
- A token-extraction pipeline.
- A refresh of every existing Material control style in Uno.Themes and Uno.Toolkit.UI, including button, icon-button and FAB size variants.
- The M3 shape library (shapes + morph).
- Material Symbols icons.
- Removal of Material v1.
- Folded-in Uno.Themes issues:
  - #807 (M3 IconButton styles)
  - #936 (surface tints), closed as superseded by container-based elevation
  - #1400 (text-field supporting text)

**Final phase (after existing controls):** brand-new Expressive *components*: split button, button
groups, FAB menu, toolbars, loading indicator, flexible/search app bars, and wavy progress (Phase 8).

**Not in this plan:** #1518 (editable ComboBox).

## Decisions (confirmed 2026-11-29 unless marked proposed)

| # | Decision | Choice | Why |
|---|---|---|---|
| D1 | How v3 is selected | **Confirmed:** new theme classes `MaterialExpressiveTheme : MaterialTheme` and `MaterialExpressiveToolkitTheme : MaterialExpressiveTheme`, with folders `Styles/*/v3`. Deriving from `MaterialTheme` (settled in Phase 0) keeps code that looks a Material theme up by type working. | `BaseTheme` reads `DefaultStylesSource` in its constructor (`BaseTheme.cs:526-531`), so a XAML-settable property cannot switch the style set without a core rework. |
| D2 | Style keys | v3 **reuses the v2 style keys** (`MaterialFilledButtonStyle`, …), the semantic aliases (`FilledButtonStyle`) and the lightweight-styling keys where the meaning is unchanged. It only **adds** keys for new variants. | Switching the theme class is then the only migration step. |
| D3 | New colour roles | **Confirmed:** add the missing M3 roles to the **shared** layer: `ThemesConstants.SemanticColorKeys`, `SharedColorPalette.xaml`, `SharedColors.xaml` and the seed generator. **Simple gets its own values** for every new role. The change is additive, so v2 visuals do not move. | `SemanticBrushUpdater` builds brushes from the shared key list, so a v3-only role would not get state brushes. Without its own values, Simple would fall back to Material colours. |
| D4 | Colour generation | Port material-color-utilities `DynamicScheme` with `ColorSpec2025`/`2026` from Kotlin/Java to C# in `Uno.Themes/ColorGeneration`. v3 uses it; v2 keeps `SeedColorPaletteGenerator`. | The existing generator uses fixed 2021-era tones (e.g. surface 99/20) and lacks the fixed and surface-container roles. Unofficial C# ports are stale or relicensed. |
| D5 | Pipeline form | A file-based C# script `build/scripts/GenerateMaterialTokens.cs`, the same pattern as `GenerateStyleDocs.cs`. Vendor the upstream token files at pinned SHAs under `build/material-tokens/upstream/`. Commit the generated XAML. CI runs `--check`. | Builds stay hermetic and diffs are reviewable. A token bump is one PR showing exactly which values moved. |
| D6 | Shape engine location | A pure C# port of `graphics-shapes` in **Uno.Themes**, alongside `ColorGeneration`, with no WinUI dependency. The XAML surface goes in Uno.Material. | Uno.Material styles cannot depend on Uno.Toolkit (the dependency points the other way). |
| D7 | Spring motion | Use **sampled keyframes** generated from spring parameters, which work on every target. Separately, implement `Spring*NaturalMotionAnimation` on Skia in the uno repo. | Springs are `[Uno.NotImplemented]` on all Uno targets, including Skia (`src/Uno.UI.Composition/Generated/.../SpringScalarNaturalMotionAnimation.cs`). |
| D8 | Icons | A new `Uno.Fonts.MaterialSymbols` package in uno.fonts, containing **static instances** (FILL 0/1, wght 400, GRAD 0, opsz 24) of Outlined, Rounded and Sharp. | Uno's Skia text stack has no variable-font axis support; only `FontHelper.Android.cs` touches variations. |
| D9 | Source precedence | Compose tokens are the primary source (41.1.19). Flutter `material_ui` (38.2.83) supplies `md.*` names and colour/contrast data. The m3.material.io DSDB JSON is verification-only. Where Compose marks a value `TODO(b/588071802) outdated`, take the Flutter/DSDB value. material-web `tokens/versions/latest` (34.0.21, maintenance mode) is a cross-check only. | Compose is the newest source but deliberately holds back breaking visual changes. material-web is 7 months behind and in maintenance mode. |
| D10 | Versioning | **Confirmed:** v3 ships opt-in in a minor release. **In the next Uno.Themes and Toolkit major**, v3 becomes the default for `MaterialTheme`, v2 is `[Obsolete]`/deprecated, and v1 is removed (Phase 9, which is breaking). | v1 removal and the default switch both break public API (`MaterialColorsV1`, `MaterialResourcesV1`, `MaterialToolkitResourcesV1`) or visuals, so they go in a major release. |
| D11 | Elevation model | **Confirmed:** v3 uses **container-based elevation**. Surfaces use `SurfaceContainer*` roles, plus shadow where M3 specifies it. **No `SurfaceTint` overlay** is used in v3 styles. v2 keeps tint. Close #936 as superseded when v3 ships. | Current M3 replaced the tint overlays ("Surfaces 1–5") with tonal surface containers. |
| D12 | Spike first | **Confirmed:** a time-boxed spike (Phase S) on tokens plus Button, IconButton, ToggleSwitch, CheckBox, TextBox, Card and NavigationBar/TabBar. It runs before the full refresh, to validate pipeline and agent-output quality. | Reduces risk before committing to the XL control refresh. |

## Architecture

```
Google (pinned)                      Uno.Themes/build                       Uno.Themes / Toolkit (generated, committed)
androidx tokens/*.kt (Apache-2.0) ─┐
flutter material_ui data (BSD-3)  ─┼─> GenerateMaterialTokens.cs ──────────> Uno.Material/Styles/Application/v3/Generated/*.xaml
MCU Kotlin/Java (Apache-2.0)      ─┤      + material-token-map.json          Uno.Toolkit.Material/Styles/Controls/v3/Generated/*.xaml
graphics-shapes + MaterialShapes  ─┘      + tokens.lock.json (pins, versions)  NOTICE / THIRD-PARTY-NOTICES entries
m3.material.io TOKEN_TABLE JSON ────────> --verify (diff report, not shipped)
```

- **Mapping is hand-maintained; values are generated.** `material-token-map.json` maps each Google
  token (e.g. `md.comp.button.small.container.height`, `md.comp.button.filled.container.color`) to an
  Uno key, a type and a transform. `FilledButtonHeight` is a `Double`. `FilledButtonBackground` is a
  `StaticResource` alias to `PrimaryBrush`. A pressed state with opacity becomes the existing
  state-brush key.
- **Generated system tokens extend the existing shared scales; they do not replace them.**
  - Radius: add `Radius800` (32) and `Radius1200` (48) to the shared scale (`ExtraLargeIncreased`,
    `ExtraExtraLarge`). The existing steps 4/8/12/16/20/28 already match M3.
  - Spacing: Compose `MeasurementTokens` `Space*` is 8dp-based and maps to the shared `Space*` scale.
  - Typography: keep the existing `{Role}{Size}{FontSize|FontWeight|CharacterSpacing|FontFamily}`
    keys and add the 15 `*Emphasized*` styles.
  - State: v3 needs `FocusedOpacity` and `PressedOpacity` at 0.10 while shared stays at 0.12 for
    v2. `SemanticBrushUpdater` reads opacities only from the colour layers `BuildColorLayer` gives it
    (`SemanticBrushUpdater.cs:150-158`); a dictionary merged later, or added through
    `AddThemeSpecificResources`, does not reach the brushes. The constructor's `colorOverride` is one
    of those layers (`_baseColorOverride`, the way `SimpleTheme` injects its palette), so v3 passes
    its palette there. See Phase 0, step 7.
- **Respect Uno.Themes lessons** (`specs/lessons.md`):
  - Generated or overridable keys go inside `ThemeDictionaries`.
  - Setters that consume regenerated keys use `{ThemeResource}`.
  - XamlMerge precedence needs an explicit `Remove` + `Source` when a v3 file must shadow a shared one.
  - Tests assert **rendered** values, not just `TryGetValue`.
  - Colour oracles come from MCU's own test suite.

## Phases

**Order:** Phase 0 → Phase 1 → **Phase S (spike, go/no-go gate)** → Phase 2 (rest) → Phases 3, 4 and 7 (in parallel) → Phase 5 → Phase 6 → Phase 8 → Phase 9 (next major).
One PR per layer and component. Each PR is drafted by an agent, then reviewed by a human with screenshot comparison.

### Phase 0 — v3 scaffolding (Uno.Themes and Toolkit), size M

1. `MaterialConstants.ResourcePaths.Version3` (`MergedPages`, `SemanticStyles`), and `XamlMergeInput`/`XamlMergeOutputFiles` for `mergedpages.v3.xaml` in `material-common.props`.
2. `MaterialExpressiveTheme : MaterialTheme`. It inherits v2's `CappedRadii` and `FontFamilyAliasKeys` while the v3 keys match, and overrides them once they diverge.
3. `Styles/Controls/v3/` and `Styles/Application/v3/`. Start each v3 control file as a copy of v2 so the set is complete from day one, then refresh it per control in Phase 5.
4. Toolkit: `Styles/Controls/v3/`, `mergedpages.v3.xaml` (`xamlmerge-material.props`), `Themes/MaterialExpressiveToolkitStyles.xaml` (layering Material v3, Toolkit base and Toolkit Material v3), and `MaterialExpressiveToolkitTheme`.
5. MaterialSampleApp and the Toolkit samples get a theme switch (v2/v3). Runtime test fixtures become parameterized per theme.
6. `check-xaml-resource-keys.ps1` and `GenerateStyleDocs.cs` learn about the v3 folders.
7. **`BaseTheme` colour hooks.**
   - Theme palette layer (superseded in Phase S: the constructor-override route lets the palette's own keys beat the consumer's, so v3 uses a `BaseTheme.PaletteSources` hook instead; see progress.md): **no new hook needed.** The constructor's `colorOverride` is already a layer `BuildColorLayer` feeds to the brushes, merged below the seed palette and the consumer override. v3 merges the consumer's `colorOverride` into its own palette and passes the result, exactly as `SimpleTheme` does. It is wired together with the first v3 palette value (Phase S), so Phase 0 stays visually identical to v2.
   - Palette generator (legacy for v2, `DynamicScheme` for v3): a constructor-safe virtual, added in Phase 2 together with the `DynamicScheme` port, its only user.

   v2 behaviour stays byte-identical.
8. **One owner per key.**
   - Before copying, write down the v3 resource graph. v2 `SemanticStyles.xaml` is not only aliases: it also defines `ButtonMinHeight`, padding, corners and colours (`SemanticStyles.xaml:136-144, 209-226`). As a separately merged dictionary, it can shadow values flattened into `mergedpages.v3`.
   - Give every generated key exactly one declaring file, and remove the copied duplicates.
   - Keep v3 semantic dictionaries out of the XamlMerge flattening.
   - Never change the shared `Styles/Application/Common` inputs in a way that moves v1 or v2.
9. **Cross-repo order.**
   - Toolkit needs a Uno.Themes package that already contains `MaterialExpressiveTheme`, and `MaterialToolkitTheme.cs:15` subclasses it. The order is: Themes scaffolding → Themes dev package or local feed → bump Toolkit pins (`src/Directory.Packages.props` and `samples/Directory.Packages.props`) → Toolkit scaffolding.
   - Symbols follow the same order through uno.fonts.

**Acceptance:**
- Both themes load on Skia desktop and WASM.
- v3 renders identically to v2. Measure this with the screenshot sheet (see Validation).
- Every existing runtime test is green for both themes.

### Phase 1 — token pipeline, size M

1. Vendor the pinned upstream files with their LICENSE headers into `build/material-tokens/upstream/<source>@<sha>/`:
   - androidx `compose/material3/.../tokens/*.kt` (132 files)
   - flutter/packages `packages/material_ui/tool/gen_defaults/data/*.dart`
   - MCU `kotlin/` or `java/` dynamiccolor, hct, palettes and scheme sources, plus the MCU tests used as oracles
   - androidx `graphics/graphics-shapes` and `MaterialShapes.kt`
2. Add a `tokens.lock.json` manifest recording repo, SHA, path glob, header `VERSION:` and licence.
3. Parsers. **First inventory the declaration and expression forms actually used** in the pinned files.
   - Kotlin. Known forms:
     - `inline val N: T get() = <expr>`
     - plain `val N = RoundedCornerShape(…)` (`ShapeTokens.kt:28-36`)
     - `CubicBezierEasing(a, b, c, d)` (`MotionTokens.kt:40-41`)
     - `const val N = 0.8f`
     - references to `ColorSchemeKeyTokens`, `ShapeKeyTokens`, `MeasurementTokens`, `TypographyKeyTokens`, `TypefaceTokens`, `ElevationTokens` and `PaletteTokens`
   - Dart: a `static const` preceded by a `/// md.*` line.
   - Resolve references into an intermediate `tokens.json` (name → typed value, light/dark/contrast contexts).
   - **Fail the run on any mapped token that is unresolved or has an unknown form.** Never skip one silently.
4. Mapping file and emitters, which output XAML `Double`, `Int32`, `Thickness`, `CornerRadius`, `FontWeight`, `Duration`, `KeySpline`, `x:String`, `Color` and `StaticResource` aliases. All output is emitted into `ThemeDictionaries` where it must be overridable.
   - The generator lives in Uno.Themes. Toolkit consumes it as a pinned tool, or runs the script from a pinned Uno.Themes commit, against its own mapping file. Toolkit's CI runs `--check` on its own output.
5. Modes:
   - `generate`
   - `--check`, which fails CI when the generated output differs from the vendored sources
   - `--bump <source> <sha>`, which re-vendors and prints a value diff
   - `--verify-dsdb`, which diffs against the m3.material.io `TOKEN_TABLE` JSON locally and never stores it in the repo
6. NOTICE generation per vendored source (Apache-2.0 §4, BSD-3).
7. A CI stage that runs `--check` alongside the existing style-docs check.

**Acceptance:**
- A token bump produces a reviewable XAML diff.
- `--check` is green.
- Unit tests for the parsers run against fixtures taken from the vendored files.

### Phase S — spike (time-boxed vertical slice), size M

A go/no-go gate. It validates the pipeline and the quality of agent-drafted styles before the full refresh.

1. **Minimal foundations from Phase 2:**
   - The new colour roles: static baseline values first; the `DynamicScheme` port may follow.
   - State opacities via the Phase 0 hook.
   - Container-based elevation (D11).
   - Baseline and emphasized typography.
   - The new radii.
2. **Components in v3:**
   - Button, with sizes XS–XL
   - IconButton (#807)
   - ToggleSwitch
   - CheckBox
   - TextBox, with supporting text (#1400)
   - Card (Toolkit)
   - NavigationBar and TabBar (Toolkit)
3. **Evidence for each component:**
   - Runtime tests on realized values.
   - Light and dark comparison sheets against the M3 reference, on Skia desktop and WASM.
   - A `--verify-dsdb` diff.
   - A record of how much human correction the agent draft needed.
4. **Exit:**
   - **Go:** continue with the remaining phases, using any process fixes the spike shows are needed.
   - **No-go:** revise the pipeline, mapping or approach and re-run the spike.

   Record the outcome in this spec's `progress.md`.

### Phase 2 — foundations, size L

1. **Colour roles (D3).** Add the following keys to `SemanticColorKeys`, `SharedColorPalette.xaml` (light and dark), `SharedColors.xaml`, Simple's `ColorPalette.xaml`, the v2 seed generator (tones as an approximation) and the docs (`material-colors.md`, `design-tokens.md`):

   | Group | Keys to add |
   |---|---|
   | Primary | `PrimaryFixedColor`, `PrimaryFixedDimColor`, `OnPrimaryFixedColor`, `OnPrimaryFixedVariantColor` |
   | Secondary, tertiary | The same four keys for each |
   | Surface | `SurfaceDimColor`, `SurfaceBrightColor`, `SurfaceContainerLowestColor`, `SurfaceContainerLowColor`, `SurfaceContainerColor`, `SurfaceContainerHighColor`, `SurfaceContainerHighestColor` |
   | Other | `InversePrimaryColor` (an alias of `PrimaryInverseColor`), `ScrimColor` |

   Measure the cost of the extra state brushes against the theme-rebuild budget (spec 13).
2. **Dynamic colour (D4).**
   - Port `DynamicScheme`, `DynamicColor`, `ContrastCurve`, `TonalPalette`, `ColorSpec2021/2025/2026` and the variants (TonalSpot, Neutral, Vibrant, Expressive, Fidelity, Content, Monochrome, Rainbow, FruitSalad, CMF).
   - Expose them as `ThemeColors.SchemeVariant` and `ThemeColors.ContrastLevel`. The default palette for v3 is the MCU baseline seed `#6750A4` with spec 2025.
   - Oracles are whole tone ramps and scheme values from MCU's test files.
   - `ContrastLevel` (standard, medium, high) **regenerates both the Light and Default (dark) palettes**. It is not mapped to the XAML `HighContrast` dictionary, which cannot represent medium or high contrast separately for light and dark, and whose brush fallback picks dark colours (`ThemesConstants.cs:87-91`). OS high-contrast behaviour is defined separately.
3. **Typography.**
   - Regenerate the 15 baseline styles from `TypeScaleTokens`. Letter-spacing fixed 2026-11-18: DisplayLarge −0.25, TitleMedium 0.15, BodyMedium 0.25.
   - **Line height** is included: map `*LineHeight` to `TextBlock.LineHeight` with `LineStackingStrategy=BlockLineHeight`. Validate the rendering on Skia.
   - Register new keys with the runtime scale generators: emphasized family keys in `TypefaceScaleKeys`, and the new radii in `ShapeScaleMultipliers` (`BaseTheme.ScaleGeneration.cs`). Test after changing `DefaultFontFamily` and `DefaultCornerRadius`.
   - Add the 15 Emphasized styles and their semantic `TextBlock` styles.
   - Keep `LabelExtraSmall` (Uno extension).
   - The font stays Roboto. Roboto Flex is optional (not in the M3 scale yet). Google Sans is not used (trademark).
4. **Shape.**
   - `Radius800` and `Radius1200` with directional companions, `CappedRadii` for v3.
   - Per-control pressed/selected corner tokens (squircle → pill) as resources consumed by visual states.
5. **Elevation (D11).**
   - A central `Elevation0..5` scale (0/1/3/6/8/12 dp), mapped to `ThemeShadow`/`Translation` where M3 specifies a shadow.
   - Surface levels use the `SurfaceContainer*` roles. **No `SurfaceTint` overlay** is used in v3 styles. This resolves #936 for v3; close it as superseded when v3 ships.
6. **Motion.**
   - Durations and easings from `MotionTokens` (`Short1`…`ExtraLong4`; Emphasized, EmphasizedDecelerate/Accelerate, Standard*, Legacy*, Linear) as `KeySpline` and `Duration` resources, replacing `AnimationConstants.xaml` in v3.
   - Spring tokens (Expressive and Standard; spatial and effects; default, fast and slow) as resources.
   - A `SpringKeyFrames` helper that samples a damped spring (mass 1, ω=√stiffness, ζ=damping) into `LinearDoubleKeyFrame`s, with a settle threshold. This implements D7.
     - Bound the sample count (each keyframe allocates an animator).
     - Set `EnableDependentAnimation` where the target property is dependent (`DoubleAnimationUsingKeyFrames.cs:215-260`, `Timeline.cs:382-411`).
     - Test rapid retargeting and unloading mid-animation.
7. **State layers.**
   - v3 values: hover 0.08, focus 0.10, pressed 0.10 and dragged 0.16, supplied by the Phase 0 hook.
   - Disabled has two values: **content 0.38** and **container 0.12**. Add separate disabled-content and disabled-container brushes, because the v2 styles use one brush for both.
   - Focus visuals follow M3 focus-ring tokens (inset rings per Compose 1.5).

**Acceptance:**
- `Given_DesignTokens` and `Given_DefaultPalette` extended for v3.
- MCU oracle tests pass.
- Rendered-value assertions for typography, shape and opacity.

### Phase 3 — icons, size S (uno.fonts) and M (Uno.Themes)

1. **uno.fonts.** Add a `Uno.Fonts.MaterialSymbols` package:
   - Static instances generated with fontTools `varLib.instancer` from `google/material-design-icons/variablefont` at a pinned SHA: Outlined, Rounded and Sharp, each with FILL 0 and 1.
   - Add a `codepoints` file and the Apache-2.0 licence.
   - Package size is about 10 MB for the variable source, so ship subsets or individual packages per style.
2. **Uno.Material v3.**
   - Font family resources `MaterialSymbolsOutlined`, `MaterialSymbolsRounded` and `MaterialSymbolsSharp`, with Fill variants.
   - A `MaterialSymbol` glyph helper, e.g. a markup extension `{um:Symbol Name=home, Fill=True}` mapping a name to a codepoint through generated constants.
   - v3 templates use Material Symbols for built-in glyphs (checkbox check, combo chevron, calendar arrows, navigation back and menu).
   - Wire `UnoFeatures` / `material-common.props` package references.
3. Optional: an `opsz`/`wght` matrix of instances, if designers need them.

**Acceptance:** glyphs render on Skia desktop and WASM, and the glyph names map correctly (tests on the generated codepoint map).

### Phase 4 — shapes and morph, size L

1. Port the `graphics-shapes` subset to C# in `Uno.Themes/Shapes/`: `RoundedPolygon`, `CornerRounding`, `Cubic`, `Feature`, `FeatureMapping`, `PolygonMeasure` and `Morph`. Keep the Apache-2.0 headers and mark the changes.
2. Port `MaterialShapes` (35 shapes, from unit-square vertices with transforms).
3. Oracles: sample points and bounds from the upstream unit tests (`graphics-shapes` test sources vendored in Phase 1).
4. **Prototype the rendering and clipping backend before building the XAML surface.**
   - `UIElement.Clip` accepts only `RectangleGeometry` (`src/Uno.UI/UI/Xaml/UIElement.cs:416-425` in the uno repo), so a `PathGeometry` cannot mask a `Border`.
   - Candidate: on Skia, a composition geometric clip (`CompositionGeometricClip` + `CompositionPathGeometry` through a geometry-source adapter) on the element's visual.
   - Define the resize behaviour, clip ownership and restoration, and the fallback on non-Skia targets (rounded rectangle).
   - Benchmark a per-frame morph. Mutating a XAML `PathGeometry` invalidates measure and rebuilds the `SKPath` (`PathGeometry.skia.cs:27-29`), so morph should update the composition path directly.
5. XAML surface in Uno.Material, built on the chosen backend:
   - A `MaterialShape` enum.
   - `ShapeGeometry.Create(shape, size)` producing a `PathGeometry`, for `Path` drawing only.
   - An attached property `ShapeExtensions.Shape` that applies the clip.
   - A `MorphProgress` property that drives the `Morph` cubics. This is a dependent animation: enable it explicitly. It is Skia-first; native targets get a static end-state, per the scope rule.
6. Use in v3: icon-button and toggle-button pressed/selected shape changes, and FAB shapes. Avatar and image masks are documented as a public feature.

**Acceptance:** geometry unit tests against the oracles, a sample page showing all 35 shapes and a morph, and acceptable morph frame time on Skia desktop.

### Phase 5 — refresh existing controls in v3, size XL (incremental PRs)

Per control:
1. Fill in the mapping-file rows.
2. Update the template to M3 anatomy: sizes, padding, shape, state layers, focus ring and motion.
3. Keep the v2 keys and add new ones.
4. Add runtime tests (rendered size, padding, corner and colour per state).
5. Regenerate the style docs.
6. Produce a before/after comparison sheet.

Suggested waves:

| Wave | Uno control (repo) | Google token sets (Compose file stems) | Notable M3 changes |
|---|---|---|---|
| A | Button: Elevated, Filled, Tonal, Outlined, Text (Themes) | `ButtonXSmall/Small/Medium/Large/XLarge`, `BaselineButton`, `FilledButton`, `FilledTonalButton`, `ElevatedButton`, `OutlinedButton`, `TextButton` | XS–XL size variants as new keys (`Material{Kind}Button{Size}Style`); round and square shapes; pressed corner morph |
| A | Icon button, ToggleButton (Themes) — **#807** | `IconButton*`, `FilledIconButton`, `FilledTonalIconButton`, `OutlinedIconButton`, `StandardIconButton` | M3 icon-button styles (Standard, Filled, Tonal, Outlined); XS–XL sizes; narrow, default and wide widths; selected (toggle) shape and colour |
| A | FloatingActionButton (Themes) | `FabBaseline/Small/Medium/Large`, `Fab{Primary,Secondary,Tertiary}{,Container}`, `ExtendedFab{Small,Medium,Large}` | Medium FAB; extended FAB sizes; container-colour variants |
| A | TextBlock and typography (Themes) | `TypeScale`, `Typography` | Emphasized styles |
| B | CheckBox, RadioButton, ToggleSwitch (Themes) | `Checkbox`, `RadioButton`, `Switch` | Checkbox sizing recalibrated (Compose 1.5); switch handle sizes per state |
| B | Slider (Themes) | `Slider` (+ size variants in Flutter `slider_xsmall…xlarge`) | Expressive handle and track; inset icon; size variants |
| B | ProgressBar, ProgressRing (Themes) | `LinearProgressIndicator`, `CircularProgressIndicator`, `ProgressIndicator` | Track gap, stop indicator and thickness. Wavy is out of scope. |
| B | Ripple (Themes) | `StateLayer` | Values; inset focus ring |
| C | TextBox, PasswordBox (Themes) — **#1400** | `FilledTextField`, `OutlinedTextField` | Expressive text fields (Compose 1.5); **supporting text** (and error/counter text) via a templated part plus a `ControlExtensions` attached property |
| C | ComboBox, Flyout/MenuFlyout (Themes) | `FilledAutocomplete`, `OutlinedAutocomplete`, `Menu`, `StandardMenu`, `VibrantMenu`, `SegmentedMenu` | Menu shapes and vibrant colour option |
| C | ContentDialog (Themes) | `Dialog` | Container colour `SurfaceContainerHigh`; shape |
| C | CalendarView, CalendarDatePicker, DatePicker (Themes) | `DatePickerModal`, `DateInputModal` | Surface-container colours |
| C | ListView (Themes) | `List`, `ExpandedList`, `ReorderList`, `RevealList` | Expressive list items and segmented shapes |
| D | NavigationView (Themes) | `NavigationDrawer`, `NavigationRailCollapsed/Expanded`, `NavigationRail*Item`, `NavigationRailColor` | Expanded and collapsed rail; active indicator |
| D | CommandBar, AppBarButton (Themes) | `AppBarSmall`, `AppBarMedium`, `AppBarLarge`, `AppBar` | Top app bar sizes. Flexible variants are out of scope. |
| D | NavigationBar (Toolkit) | `AppBar*`, `SearchBar` | Same as CommandBar; title typography |
| D | TabBar (Toolkit) | `NavigationBar`, `NavigationBarHorizontalItem`/`VerticalItem`, `NavigationRail*`, `PrimaryNavigationTab`, `SecondaryNavigationTab` | Short navigation bar with horizontal items; tabs |
| E | Card, CardContentControl (Toolkit) | `ElevatedCard`, `FilledCard`, `OutlinedCard` | Surface-container colours |
| E | Chip, ChipGroup (Toolkit) | `AssistChip`, `FilterChip`, `InputChip`, `SuggestionChip`, `Chips` | Expressive chip tokens (2026-06) |
| E | Divider, InfoBadge (Toolkit) | `Divider`, `Badge` | Badge sizes |
| E | HyperlinkButton, PipsPager, RatingControl, MediaPlayerElement (Themes) | No direct M3 token set | Apply system tokens only |

Button, icon-button and FAB **size variants** are new keys on existing controls, and are in scope (confirmed).
The spike (Phase S) covers Button, IconButton, ToggleSwitch, CheckBox, TextBox, Card and NavigationBar/TabBar.
Phase 5 finishes the remaining controls and polishes the spike ones.

**Acceptance per control:** runtime tests green for both v2 and v3, style docs regenerated, comparison sheet attached to the PR, and lightweight-styling keys documented.

### Phase 6 — docs, samples, migration, size M

- **Docs:**
  - `material-getting-started.md`: how to opt into v3.
  - `material-migration.md`: v2 → v3 key differences, and roles renamed or added.
  - `material-colors.md` and `design-tokens.md`: new roles, emphasized typography, shape, motion and icons.
  - A new `material-shapes.md` and `material-symbols.md`.
  - `material-dsp.md`: the Theme Builder JSON export already contains fixed and surface-container roles; the Uno.Dsp import tooling must emit them. This is downstream work in the Uno.Dsp tooling.
- **Samples:** v3 toggle on every page; a token gallery (colour roles, type scale, shapes, motion springs).
- **Uno Gallery** (`unoplatform/Uno.Gallery`): v3 toggle, and refreshed Material pages for every restyled control and token category.
- **Toolkit docs:** `material-getting-started.md` and `material-migration.md` in uno.toolkit.ui.
- **uno repo:** bump the `uno.themes` and `uno.toolkit.ui` refs in `doc/import_external_docs.ps1` after release.
- Templates and wizard (`dotnet new unoapp` theme options) are downstream alignment work.

### Phase 7 — framework prerequisites (uno repo), size M, parallel

1. Implement `SpringScalarNaturalMotionAnimation` and `SpringVector3NaturalMotionAnimation` (`DampingRatio`, `Period`, `InitialVelocity`, `FinalValue`) for Skia composition.
   - Include the `Compositor.CreateSpring*Animation` factories (currently stubbed, `Compositor.cs:180-196`), the evaluation, and compositor animation tracking.
   - Remove those platforms from `[Uno.NotImplemented]`.
   - Add runtime tests, and check against WinUI with `/winui-runtime-tests`.
   - This work is independent of v3's sampled-keyframe fallback.
2. Optional: variable-font axis support on Skia (`FontVariations` via an Uno-specific API). This would let Phase 3 use one variable font instead of static instances.
3. Track any other framework gaps found during Phase 5 as separate issues.

### Phase 8 — new Expressive components (after Phase 5), size XL

These are new controls or styles, each a separate PR, built on the Phase 1 pipeline, the Phase 2 foundations and the Phase 4 shapes. The controls go in Uno.Toolkit.UI, and the Material v3 styles go in Toolkit Material. The exception is a component that is only a style over an existing WinUI control: that goes in Uno.Material v3.

| Component | Token sets | Notes |
|---|---|---|
| Button groups (standard, connected) | `StandardButtonGroupSmall`, `ConnectedButtonGroupSmall` | Neighbour-press width animation (springs) |
| Split button | `SplitButtonXSmall…XLarge` | Could restyle WinUI `SplitButton` in Uno.Material v3 |
| FAB menu | `FabMenu*` | Toolkit control |
| Toolbars (docked, floating, vibrant) | `DockedToolbar`, `FloatingToolbar`, `FloatingToolbarFab`, `StandardToolbar`, `VibrantToolbar` | Toolkit control |
| Loading indicator | `LoadingIndicator` | Shape morph across `MaterialShapes` (Phase 4) |
| Wavy progress | `LinearProgressIndicator`, `CircularProgressIndicator` (wavy constants are hand-written in Compose `WavyProgressIndicator.kt`) | Custom drawing, Skia-first |
| Flexible and search app bars | `AppBarMediumFlexible`, `AppBarLargeFlexible`, `SearchBar`, `SearchView` | Extends Toolkit `NavigationBar` |

### Phase 9 — next major: v3 default, v2 deprecated, v1 removed (breaking), size M

1. **Remove Material v1 (own PR).**
   - Uno.Themes: `Styles/Controls/v1`, `Styles/Application/v1`, `MaterialColorsV1`, `MaterialResourcesV1` and the `mergedpages.v1.xaml` merge inputs in `material-common.props`.
   - Toolkit: `Styles/Controls/v1`, `MaterialToolkitResourcesV1` and its merge inputs.
   - Docs, samples, tests and `check-xaml-resource-keys.ps1`.
   - Note the lesson about the Material v1-only `CommandBarExtensions.NavigationCommand` (`specs/lessons.md`): an equivalent for v2/v3 must exist first.
2. Make `MaterialTheme` / `MaterialToolkitTheme` resolve to the v3 style set, and mark the v2 entry points `[Obsolete]`.
3. Update the migration guides (v1 → v3 and v2 → v3) and the templates and wizard. The latter is downstream alignment work.

## Validation strategy

- **Token level:**
  - Generator unit tests and the `--check` drift gate.
  - MCU and graphics-shapes oracle tests.
  - A `--verify-dsdb` diff report attached to each token-bump PR.
- **Rendered level:** runtime tests in `MaterialSampleApp/RuntimeTests` and `Uno.Toolkit.RuntimeTests`, parameterized v2/v3. They assert realized `Height`, `Padding`, `CornerRadius`, `Foreground`/`Background` colour per visual state, `FontSize`/`FontWeight`/`CharacterSpacing`, and glyph codepoints.
- **Visual:**
  - Before/after comparison sheets per wave (light and dark, desktop head), using the spec 12 approach.
  - Optional reference renders from Compose Multiplatform Desktop pages using the same pinned version, compared side by side. This is manual review, not a pixel gate.
- **Targets and screenshots:**
  - Skia desktop and WASM are required, with comparison sheets for each.
  - Skia-on-Android and Skia-on-iOS get comparison sheets at the Phase S and Phase 5 wave ends.
  - WinAppSDK is a smoke test.
  - Native Android and iOS only need to build and keep working (maintenance-only).

## Licensing and attribution

- **Vendored sources:**
  - androidx, MCU and material-design-icons: Apache-2.0. Keep the headers, add NOTICE entries and mark the changes.
  - Flutter data: BSD-3-Clause; keep the copyright notice.
  - Roboto and Roboto Flex: OFL-1.1.
- **Not shipped or stored:**
  - m3.material.io DSDB JSON (no licence; it also contains author personal data).
  - Figma kit assets.
  - Google Sans (trademark).
- **Naming:** keep the existing "Material" naming. Avoid implying Google endorsement. Before release, check with Uno legal whether "Material 3 Expressive" may be used in docs.

## Risks

| Risk | Mitigation |
|---|---|
| Compose withholds visual updates (`TODO(b/588071802)`) | Apply the D9 precedence; `--verify-dsdb` report |
| Shared colour-role additions slow theme rebuilds (spec 13) | Measure; generate state brushes lazily for the new roles if needed |
| Spring motion unavailable natively | Sampled keyframes (D7); framework work in Phase 7 |
| Shape morph cost on non-Skia targets | Skia-first; static end-state elsewhere |
| No non-rectangular clip on `UIElement` | Phase 4, step 4: prototype the composition clip first; fall back to a rounded rectangle |
| Duplicate owners for a generated key (copied `SemanticStyles` vs generated XAML) | Phase 0, step 8: a one-owner rule and a resource-graph doc; add a duplicate-key check to `check-xaml-resource-keys.ps1` |
| Toolkit blocked on a Themes release | Phase 0, step 9 ordering; a dev feed for pre-release packages |
| Size of the v3 copy (doubling the XAML) | Phase 0 copies v2; v1 removal is a separate follow-up decision |
| Upstream file renames (41.1.19 renamed `StateTokens` → `StateLayerTokens`) | The mapping file keys on `md.*` names; the parser maps files to `md.*` names through the Flutter `///` names |

## Open questions

1. Exact timing of the next Uno.Themes/Toolkit major (Phase 9), and how long v2 stays deprecated before removal. Confirm with the Uno.Themes maintainers.
2. Phase 8 placement: Toolkit control vs Uno.Material v3 style, decided per component (e.g. `SplitButton`).
3. #1518 (editable ComboBox) stays outside this plan; revisit after Phase 5.

# Material 3 / M3 Expressive update — public Google sources & Uno gap analysis

Research date: 2026-11-29. Baseline: uno.themes `45b8e2a`, uno.toolkit.ui `099e7cd`.

## 1. Google public sources (verified)

| Source | License | Token version / date | Format | Use for |
|---|---|---|---|---|
| androidx Compose M3 `compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens/` (pin `76990c62ac531d3642e624e35eeadfe2298505b7`) | Apache-2.0 | **41.1.19** (2026-11-24), 132 generated files | Kotlin (`inline val X get() = …`) | Most current sizes, shapes, typography, elevation, state layers, motion (springs), all Expressive component tokens |
| Flutter `flutter/packages` → `packages/material_ui/tool/gen_defaults/data/*.dart` | BSD-3-Clause | **38.2.83** (2026-10-01), 159 files | Dart `static const` + `/// md.comp.*` name comments | Canonical `md.*` token names; colour schemes incl. medium/high contrast; emphasized typescale |
| material-web `tokens/versions/latest/sass` | Apache-2.0 | 34.0.21 (2026-04) — maintenance mode | SCSS with `/// md.*` comments | Easiest parsing; cross-check |
| material-components-android `lib/java/.../res/values/*tokens.xml` | Apache-2.0 | 34.0.0 — maintenance mode | Android XML | Cross-check only |
| material-color-utilities | Apache-2.0 | HEAD 2026-11-24; `SpecVersion '2021'|'2025'|'2026'` (2026 spec in TS/Java/Kotlin only) | TS/Java/Kotlin/Dart/C++/Swift | Seed → full scheme (HCT, variants incl. Expressive/CMF, contrast levels, fixed & surfaceContainer roles) |
| androidx `graphics/graphics-shapes` + Compose `MaterialShapes.kt` | Apache-2.0 | graphics-shapes 1.1.0 stable | Kotlin | `RoundedPolygon`/`Morph` + the 35 Expressive shapes → XAML `PathGeometry` / `SKPath` |
| google/material-design-icons (Material Symbols variable fonts + SVGs) | Apache-2.0 | updated weekly | TTF/WOFF2/SVG + codepoints | Icons (FILL/wght/GRAD/opsz axes) |
| Roboto, Roboto Flex (google/fonts) | OFL-1.1 | — | TTF | M3 default typeface (Roboto Flex = optional variable) |
| Google Sans / Google Sans Flex | OFL-1.1 + **trademark limits** | v5.000 | TTF | Brand font — **not** M3 default; avoid as default |
| m3.material.io DSDB JSON (`/_dsm/data/dsdb-m3/{carbonVersion}/TOKEN_TABLE.{id}.json`) | **No license found** | 41.1.12 | JSON (~20 MB/component) | Verification/diffing only — do not redistribute |
| Material Theme Builder (web/Figma), M3 Figma Design Kit | Repo archived (Apache-2.0); Figma terms unverified | — | GUI / Figma | Designer reference only |
| material-foundation/material-tokens (DSP JSON) | Apache-2.0, archived 2023 | baseline only | JSON | Obsolete |

Deprecated/stale — do not use: Flutter `flutter/flutter dev/tools/gen_defaults/data/*.json` (frozen v6.1, 2024); Compose `ColorLightTokens`/`ColorDarkTokens` (v0_210 baseline — Expressive overrides `on*Container` to tone 30 in `ColorScheme.kt`).

Caveat: Compose deliberately holds back some breaking visual updates (`TODO(b/588071802)` comments), so compare Compose values against Flutter 38.x / DSDB before adopting.

## 2. Recommended extraction pipeline

1. Pin commits of androidx, flutter/packages, material-color-utilities, material-design-icons in a manifest; script fails on `VERSION:` drift.
2. Parse Compose token Kotlin (regex-friendly grammar) → intermediate JSON; resolve `MeasurementTokens.SpaceN`, `ShapeKeyTokens` → `ShapeTokens`, `TypographyKeyTokens` → `TypeScaleTokens`, `ColorSchemeKeyTokens`.
3. Join with Flutter `/// md.comp.*` names so generated keys are stable across Compose file renames.
4. Colours: generate from MCU (Kotlin/TS, spec 2025/2026) or Flutter `color_*` (+ contrast variants) — never Compose `ColorLight/DarkTokens`.
5. Emit XAML ResourceDictionaries (`Double`, `CornerRadius`, `Thickness`, `FontWeight`, `Color`) mapped onto Uno's semantic + lightweight-styling keys (mapping table maintained by hand, values generated).
6. Shapes: port `RoundedPolygon`/`Morph`/`MaterialShapes` to C# (Skia path / `PathGeometry`); `Shirasagi0012/Material3Expressive.Avalonia` is an Apache-2.0 reference port (unreviewed, single author).
7. Motion: map springs (damping/stiffness) to composition spring animations; keep cubic-bézier easings + durations for Storyboards.
8. Fonts/icons: Roboto (+ optional Roboto Flex), Material Symbols Outlined/Rounded/Sharp.
9. Verification: periodic diff vs m3.material.io `TOKEN_TABLE` JSON; runtime/screenshot tests in MaterialSampleApp & Toolkit runtime tests.
10. Attribution: keep Apache/BSD/OFL notices, add NOTICE entries per source.

## 3. Current Uno state (gaps)

- Active path: `Uno.Material` v2 (`MaterialTheme.cs:27-32`); v1 still in tree. Toolkit Material styles in `uno.toolkit.ui/src/library/Uno.Toolkit.Material/Styles/Controls/v2`.
- Colour roles (`Uno.Themes/ThemesConstants.cs:101-109`, `SharedColorPalette.xaml`): **missing** `*Fixed`, `*FixedDim`, `onFixed*`, `SurfaceDim`, `SurfaceBright`, `SurfaceContainerLowest/Low/–/High/Highest`, `InversePrimary` (has `PrimaryInverse`), `Scrim`; still carries legacy `*Variant*`, `Background/OnBackground`.
- Seed generation exists (`ColorGeneration/Hct`, `SeedColorPaletteGenerator.cs`, Fidelity/TonalSpot) — needs spec 2025/2026 + Expressive/contrast variants.
- State opacities: shared focus/pressed = 0.12 vs current M3 **0.10** (`SharedColorPalette.xaml:126-134`).
- Typography: 15 baseline styles (+ non-M3 `LabelExtraSmall`); **no Emphasized** styles; letter-spacing differs from latest tokens.
- Shape: no `LargeIncreased` (20) / `ExtraLargeIncreased` (32) / `ExtraExtraLarge` (48) corners; no shape library/morph.
- Elevation: no central scale (per-control values). Motion: only basic easing/duration constants; no spring motion scheme.
- Missing Expressive components/variants: button sizes XS–XL, toggle (selected-shape) buttons, button groups (standard/connected), split button, icon-button sizes/widths, FAB sizes + FAB menu, extended FAB sizes, loading indicator, wavy progress, docked/floating toolbars, flexible app bars, short nav bar, expanded/collapsed nav rail, expressive lists/menus, search app bar, slider sizes.

## 4. Legal summary (not legal advice)

- OK to copy values/code with notices: Apache-2.0 (androidx, MDC, material-web, MCU, Symbols), BSD-3 (Flutter), OFL-1.1 (fonts).
- Avoid: redistributing m3.material.io DSDB JSON (no license); Google/Google Sans trademarks; Figma kit assets until terms verified; unofficial C# MCU ports relicensed to MIT/MPL.

<details>
<summary>Full cited source inventory (every claim linked; agent-assisted, key version claims re-verified)</summary>

### Verified inventory of Google Material resources for updating Uno's Material theme (as of 2026-11-29)

Everything below was read from the live GitHub API, raw files, fonts.google.com metadata and m3.material.io (all fetched 2026-11-29), except the items listed under "Gaps".

## Headline findings

- **Most current token set:** the androidx Compose Material3 token files, version **41.1.19**, committed 2026-11-24.
- **Flutter is not the best source.** The old `flutter/flutter` gen_defaults JSON is frozen at v6.1 (Sep 2024) and deprecated. Flutter's active token data moved to the `material_ui` package in `flutter/packages`, as Dart `const` files at **38.2.83**.
- **MDC-Android is in maintenance mode** (since Google I/O 2026). material-web `tokens/versions/latest` is **34.0.21** (Apr 2026), and material-web is also in maintenance mode.
- **Compose Material 3 1.5.0 went stable on 2026-11-18** and includes the Expressive components, schemes, shapes and motion.
- **The upstream design-system database is publicly fetchable but undocumented.** m3.material.io serves it as 20 MB JSON per component, with `dsdbVersion` 41.1.12. It has no stated license.
- **Google Sans Flex and Google Sans are now OFL-1.1.** They are not the default M3 typeface: Roboto is, and Roboto Flex is "not yet part of the M3 typescale".

## Token version landscape

| Source | Token version | Date | Link |
|---|---|---|---|
| androidx Compose M3 | 41.1.19 | 2026-11-24 | [commit 76990c6](https://github.com/androidx/androidx/commit/76990c62ac531d3642e624e35eeadfe2298505b7) |
| m3.material.io published DB | 41.1.12 ("Minor fixes for time picker") | 2026-11-12 | [Buttons token table JSON](https://m3.material.io/_dsm/data/dsdb-m3/2026-11-19_06-20-01/TOKEN_TABLE.1c4257f8804f9478.json) |
| Flutter `material_ui` | 38.2.83 | 2026-10-01 | [commit 8dd3f95](https://github.com/flutter/packages/commit/8dd3f9563f69266d4d3eb029c3299ee77a3f00b2) |
| material-web `latest` | 34.0.21 | 2026-04-06 | [commit 763a973](https://github.com/material-components/material-web/commit/763a97326fc2d0f425366cc3fa87bd0eccfaabdc) |
| MDC-Android | 34.0.0 | 2026-03-06 | [commit 4d37106](https://github.com/material-components/material-components-android/commit/4d3710682) |

---

## 1. androidx Compose Material3 generated tokens (best current source)

- **URL:** https://github.com/androidx/androidx/tree/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens
- **Pinned (full SHA):** https://github.com/androidx/androidx/tree/76990c62ac531d3642e624e35eeadfe2298505b7/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens
- **Owner and license:**
  - Google, as the Android Open Source Project. [`androidx/androidx`](https://github.com/androidx/androidx) is Apache-2.0 per the GitHub API.
  - The per-file header reads "Copyright 20xx The Android Open Source Project … Apache License 2.0" ([example](https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens/ButtonSmallTokens.kt)).
  - The repo root has `LICENSE.txt` and no `NOTICE` file ([root listing](https://github.com/androidx/androidx/tree/androidx-main)).
- **Mirrors (reachable):**
  - https://android.googlesource.com/platform/frameworks/support/+/refs/heads/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens/ShapeTokens.kt?format=TEXT (returns base64 text).
  - https://cs.android.com/androidx/platform/frameworks/support/+/androidx-main:compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens/ShapeTokens.kt (HTTP 200, not parsed).
- **Format:** Kotlin, marked `// GENERATED CODE - DO NOT MODIFY BY HAND`.
- **Currency (the 132 files in the directory):**
  - 123 files carry `// VERSION: 41.1.19`.
  - Three menu files (`SegmentedMenuTokens`, `StandardMenuTokens`, `VibrantMenuTokens`) carry `24.1.2`.
  - `DateInputModalTokens` carries `v0_161`.
  - `ColorLightTokens`, `ColorDarkTokens`, `BottomAppBarTokens`, `NavigationDrawerTokens` and `TimeInputTokens` carry `v0_210`. The colour token files are stale; see below.
- **Last commits to the directory:**
  - 2026-11-24: ["Update Material 3 tokens to v41.1.19"](https://github.com/androidx/androidx/commit/76990c62ac531d3642e624e35eeadfe2298505b7). The commit message says "no visual changes in this CL; all breaking visual changes will be handled in a follow-up CL (b/588071802)". It also lists renamed files such as `StateTokens` → `StateLayerTokens`.
  - 2026-11-18: [letter-spacing fix](https://github.com/androidx/androidx/commit/ac364f3c7f575c0e10f089b254a8eedb5b7d705a). DisplayLarge tracking goes from -0.2 to -0.25, TitleMedium from 0.2 to 0.15, and BodyMedium from 0.2 to 0.25.
  - 2026-08-05: refactor to `inline val` getters and value classes. Older regexes for `val X = 1.dp` no longer match.
  - 2026-06-23: expressive chip tokens.

**Expressive and component token files present** (from the [directory listing](https://github.com/androidx/androidx/tree/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens)):

- **Buttons:** `ButtonXSmall/Small/Medium/Large/XLarge`, `BaselineButton`, and the Filled, Tonal, Elevated, Outlined and Text variants.
- **Icon buttons:** `IconButtonXSmall…XLarge`, `FilledIconButton`, `FilledTonalIconButton`, `OutlinedIconButton`, `StandardIconButton`.
- **Split buttons:** `SplitButtonXSmall…XLarge`.
- **Button groups:** `ConnectedButtonGroupSmall`, `StandardButtonGroupSmall`.
- **FABs:** `FabBaseline/Small/Medium/Large`, `FabPrimary/Secondary/Tertiary(+Container)`, `ExtendedFab*`, `FabMenu*`.
- **Toolbars and app bars:** `DockedToolbar`, `FloatingToolbar`, `FloatingToolbarFab`, `StandardToolbar`, `VibrantToolbar`, `AppBarSmall/Medium/Large(+Flexible)`.
- **Progress:** `LoadingIndicatorTokens`, `LinearProgressIndicator`, `CircularProgressIndicator`, `ProgressIndicator`.
- **Navigation:** `NavigationBar(+Horizontal/VerticalItem)`, `NavigationRail(Collapsed/Expanded/*Item)`, `NavigationDrawer`.
- **Menus:** `StandardMenu`, `VibrantMenu`, `SegmentedMenu`.
- **Lists:** `ListTokens`, `ExpandedList`, `RevealList`, `ReorderList`.
- **Other components:** chips, cards, `DragHandle`, `SheetBottom`, `SearchBar/SearchView`, `Slider`, `Switch`, `Checkbox`, `Dialog`, date and time pickers, tooltips, snackbar, tabs, and others.
- **Foundations:**
  - Colour: `ColorSchemeKeyTokens`, `ColorLight/DarkTokens`, `PaletteTokens`.
  - Typography: `TypeScaleTokens`, `TypographyTokens`, `TypographyKeyTokens`, `TypefaceTokens`.
  - Shape and elevation: `ShapeTokens`, `ShapeKeyTokens`, `ElevationTokens`.
  - Motion: `MotionTokens`, `ExpressiveMotionTokens`, `StandardMotionTokens`, `MotionSchemeKeyTokens`.
  - Other: `StateLayerTokens`, `MeasurementTokens` (the 8dp-based `Space0…Space900` scale), `ScrimTokens`.

**Sample values (all quoted from the pinned files):**

- **Colour roles:** `ColorSchemeKeyTokens` has 48 roles, including all `*Fixed`, `*FixedDim`, `*FixedVariant` and `SurfaceContainer*` roles ([file](https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens/ColorSchemeKeyTokens.kt)).
- **Shape tokens:** corners are None, ExtraSmall 4, Small 8, Medium 12, Large 16, LargeIncreased 20, ExtraLarge 28, ExtraLargeIncreased 32, ExtraExtraLarge 48, plus Full ([file](https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens/ShapeTokens.kt)).
- **Expressive springs** ([ExpressiveMotionTokens.kt](https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens/ExpressiveMotionTokens.kt)):

  | Spring | Damping | Stiffness |
  |---|---|---|
  | DefaultSpatial | 0.8 | 380 |
  | FastSpatial | 0.6 | 800 |
  | SlowSpatial | 0.8 | 200 |
  | DefaultEffects | 1.0 | 1600 |
  | FastEffects | 1.0 | 3800 |
  | SlowEffects | 1.0 | 800 |

- **Standard springs** ([StandardMotionTokens.kt](https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens/StandardMotionTokens.kt)):
  - Spatial damping is 0.9 for all three speeds, with stiffness 700 (default), 1400 (fast) and 300 (slow).
  - Effects springs are the same as Expressive.
- **State layers:** Hover 0.08, Focus 0.10, Pressed 0.10, Dragged 0.16, Disabled 0.38 ([file](https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens/StateLayerTokens.kt)).
- **Typography:**
  - 30 keys, the 15 baseline styles plus 15 `*Emphasized` ones ([TypographyKeyTokens](https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens/TypographyKeyTokens.kt)).
  - `TypefaceTokens`: Brand and Plain map to `FontFamily.SansSerif`, `VariableBrand`/`VariablePlain` are "Roboto Flex", and `WeightSemibold` is 600 ([file](https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens/TypefaceTokens.kt)).
  - Emphasized weights: Body, Display, Headline and TitleLarge are Medium; Label and TitleMedium are Bold ([TypeScaleTokens](https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens/TypeScaleTokens.kt)).
- **Easing:** `MotionTokens` has durations from Short1 50 ms to ExtraLong4 1000 ms and cubic-béziers such as Emphasized (0.2, 0, 0, 1) and EmphasizedAccelerate (0.3, 0, 0.8, 0.15) ([MotionTokens](https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens/MotionTokens.kt)).
- **Button example:** `ButtonSmallTokens` has ContainerHeight 40, IconSize 20, Leading/TrailingSpace `Space200` (16), and pressed shape `CornerSmall` ([file](https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens/ButtonSmallTokens.kt)).

**Caveats:**

1. Compose deliberately holds back some visual changes, so Compose values are not always the newest design values. Example: `ButtonSmallTokens.SelectedContainerShapeSquare` has the comment `// TODO(b/588071802): This value is outdated, but updating it is a breaking visual change`. Flutter 38.2.83 has that token as a circular shape instead ([button_small.dart](https://raw.githubusercontent.com/flutter/packages/main/packages/material_ui/tool/gen_defaults/data/button_small.dart)).
2. Colour tokens (`ColorLightTokens` and `ColorDarkTokens`, v0_210) are baseline and stale. The Expressive default scheme is `expressiveLightColorScheme()` in [ColorScheme.kt](https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/ColorScheme.kt). It overrides only `on{Primary,Secondary,Tertiary,Error}Container` to `PaletteTokens.*30`, and a `TODO` says to replace the palette references with colour tokens.
3. The token objects are `internal`, so Compose does not expose them. They are source data only.
4. Newer Compose-only items are hand-written in Kotlin rather than generated tokens, so they cannot be regex-extracted from the token files. These include wavy-progress constants in `WavyProgressIndicator.kt`, `LoadingIndicator` spring constants, and the polygon list `[SoftBurst, …]` in `LoadingIndicator.kt`.

**Compose release state:** [1.5.0 stable on 2026-11-18, 1.6.0-alpha01 the same day](https://developer.android.com/jetpack/androidx/releases/compose-material3). The [release notes](https://developer.android.com/jetpack/androidx/releases/compose-material3.md.txt) list:

- Expressive toggle buttons (shape morph, `ButtonSize`), `SplitButton`, and `ButtonGroup`.
- Expressive text fields.
- A new `material3-ripple` artifact with inset focus rings.
- A single `MaterialTheme` composition local, with `LocalMotionScheme` deprecated.
- Checkbox sizing recalibrated to spec.

**Machine-extractable:** yes, with regex. The grammar is regular:

- `internal object X {` opens an object.
- `inline val Name: Type\n get() = <expr>` gives most values, where `<expr>` is `\d+(\.\d+)?\.dp`, `.sp`, `ColorSchemeKeyTokens.*`, `ShapeKeyTokens.*`, `MeasurementTokens.Space*`, `TypographyKeyTokens.*`, `PaletteTokens.*` or `ElevationTokens.*`.
- `const val Name = 0.8f` gives the motion constants.

---

## 2. material-components-android (MDC-Android, Views)

- **URL:** https://github.com/material-components/material-components-android
- **Owner and license:** material-components, Apache-2.0 (GitHub API).
- **Status:** Maintenance mode. The README title is "[MAINTENANCE MODE]". The [docs](https://raw.githubusercontent.com/material-components/material-components-android/master/docs/getting-started.md) say that at Google I/O 2026 Material Android went "all-in on Compose" and that "There are no more planned feature releases for Views". The [m3 blog](https://m3.material.io/blog/compose-material-3-is-stable) confirms this.
- **Latest release:** [1.14.0 (2026-05-13)](https://github.com/material-components/material-components-android/releases/tag/1.14.0). Its notes list Expressive themes, lists, button, icon-button, button-group, FAB, top-app-bar, navigation-bar, rail, search, progress and slider styles, plus the emphasized type scale. minSdk becomes 23.
- **Tokens:** 48 `tokens.xml` or `*_tokens.xml` files under `lib/java/com/google/android/material/*/res/values/`.
  - Example: [button/res/values/tokens.xml](https://raw.githubusercontent.com/material-components/material-components-android/master/lib/java/com/google/android/material/button/res/values/tokens.xml) has `<!-- Version: 34.0.0 -->`.
  - It also contains names like `m3_comp_button_small_icon_size` and `m3_comp_button_xsmall_leading_space`, and the comment `Generated from token set (md.comp.button.xsmall) in context (platform=android, audience=3p)`.
  - The last token update was [2026-03-06 "Upgraded to 34.0.0"](https://github.com/material-components/material-components-android/commit/4d3710682).
- **Machine-extractable:** yes, by plain XML parsing. The repo is still receiving fix commits (to 2026-11-25), but not new tokens.
- **Caveat:** Android-specific references such as `?attr/shapeAppearanceCornerMedium`, `macro` and `ShapeAppearance` styles must be resolved. It is two versions behind Compose.

## 3. material-web

- **URL:** https://github.com/material-components/material-web. Owner material-components, [Apache-2.0](https://github.com/material-components/material-web/blob/main/LICENSE).
- **Status:** the README says "MWC is in maintenance mode pending new maintainers" ([material-components/material-web#5642](https://github.com/material-components/material-web/discussions/5642), "no new features and components planned"). [m3 develop/web page](https://m3.material.io/develop/web) (content JSON): "Material 3 Expressive is not implemented on Web".
- **Releases:** [v2.5.0, 2026-07-15](https://github.com/material-components/material-web/releases/tag/v2.5.0), latest commit 2026-11-25. Recent commits add a `labs/gb` experimental tree (Google Material, per its component names). It contains Expressive system stylesheets (colour, elevation, icon, motion, shape, space, typography, Tailwind theme), plus expressive button, FAB, split button, toolbar, nav, menu and list components ([CHANGELOG](https://github.com/material-components/material-web/blob/main/CHANGELOG.md)). The labs README says breaking changes may occur.
- **Tokens:**
  - `tokens/versions/latest/sass/` has about 190 SCSS partials, including `_md-sys-color{,__dark,__dark__high-contrast,__medium-contrast,…}.scss`, `_md-sys-typescale-emphasized.scss`, `_md-sys-motion.scss` (springs included), `_md-sys-shape.scss`, `_md-comp-button-xsmall…xlarge`, split-button, toolbar-*, loading-indicator, and others ([directory](https://github.com/material-components/material-web/tree/main/tokens/versions/latest/sass)).
  - The header reads: `// Copyright 2026 Google LLC // SPDX-License-Identifier: Apache-2.0 … Design system: Google Material 3, Version: 34.0.21, Configured context tags: audience: 3p, font: static, platform: web, Output format: sass_vars` ([example](https://raw.githubusercontent.com/material-components/material-web/main/tokens/versions/latest/sass/_md-sys-shape.scss)).
  - `latest` was updated in [763a973 (2026-04-06 "update latest tokens to v34")](https://github.com/material-components/material-web/commit/763a97326fc2d0f425366cc3fa87bd0eccfaabdc).
  - Older `tokens/versions/v0_192` also exists. The folder's [README](https://raw.githubusercontent.com/material-components/material-web/main/tokens/versions/README.md) warns that it "may introduce breaking changes at any point across minor and patch updates".
- **Machine-extractable:** easiest of all. Each token is `/// md.sys.shape.corner.full` followed by `$corner-full: 9999px;`, so the full `md.*` name is in the preceding comment line.
- **Caveats:** 7 months behind androidx; web-targeted values (for example `9999px`); not the Material 3 Expressive implementation. Colour tokens here match the current DSDB: `$on-primary-container: md-ref-palette.$primary30`.

## 4. material-color-utilities (MCU)

- **URL:** https://github.com/material-foundation/material-color-utilities. Owner material-foundation, [Apache-2.0](https://github.com/material-foundation/material-color-utilities/blob/main/LICENSE). HEAD [0f07b68 (2026-11-24)](https://github.com/material-foundation/material-color-utilities/commit/0f07b68759989d4e065b806229daba6ad000695d). No GitHub releases are published.
- **Languages** ([README](https://github.com/material-foundation/material-color-utilities#library-availability)): C++, Dart, Java, Swift, TypeScript, Kotlin. There is no official C#.
- **Spec versions:**
  - `type SpecVersion = '2021'|'2025'|'2026'` ([color_spec.ts](https://raw.githubusercontent.com/material-foundation/material-color-utilities/main/typescript/dynamiccolor/color_spec.ts)).
  - `ColorSpec2026` exists in TypeScript, Java and Kotlin only. A repo tree search for `ColorSpec`/`color_spec` found no equivalents in Dart, C++ or Swift.
  - Variants (`variant.ts`): MONOCHROME, NEUTRAL, TONAL_SPOT, VIBRANT, EXPRESSIVE, FIDELITY, CONTENT, RAINBOW, FRUIT_SALAD, **CMF**.
  - Scheme classes include `scheme_cmf.ts` ([listing](https://github.com/material-foundation/material-color-utilities/tree/main/typescript/scheme)).
  - `ColorSpec2026` was last touched on [2026-11-24](https://github.com/material-foundation/material-color-utilities/commit/0f07b68759989d4e065b806229daba6ad000695d).
  - Contrast levels are handled via `ContrastCurve` (standard, medium, high).
  - Dynamic-colour roles include the Fixed and Fixed-Dim roles.
- **C# / .NET ports** (all unofficial):

  | Port | License | State |
  |---|---|---|
  | [albi005/MaterialColorUtilities](https://github.com/albi005/MaterialColorUtilities) | Apache-2.0 | NuGet [0.3.0, Apr 2023](https://www.nuget.org/packages/MaterialColorUtilities). Latest repo commits are Jan–Mar 2026: a chroma-cap tweak and a README fix. Presumably 2021-spec only; unverified. |
  | [Shirasagi0012/MaterialColorUtilities](https://github.com/Shirasagi0012/MaterialColorUtilities) | Apache-2.0 | Pre-release (0.4.0-alpha). README claims M3 Expressive and Phone/Watch schemes, .NET 8/10, upstream baseline [ec7c4da](https://github.com/material-foundation/material-color-utilities/commit/ec7c4da3e0774264275377cd6b7687474bad577a). Not production-ready by its own statement. |
  | [Muckenbatscher/MaterialTheming](https://github.com/Muckenbatscher/MaterialTheming) | **MIT** (upstream is Apache-2.0) | v2.4.1, 2026-11-13. |
  | [pmikstacki/Bdziam.DynamicColor](https://github.com/pmikstacki/Bdziam.DynamicColor) | **MPL-2.0** (upstream is Apache-2.0) | Described as a direct port of the Java MCU. |

  Relicensing a derived port from Apache-2.0 to MIT or MPL-2.0 is questionable. Vet before taking a dependency; whether the notices are preserved was not checked.
- **Best approach for Uno:** port or reference the Kotlin or Java `ColorSpec2025`/`2026`, or run the TypeScript at build time. Checking the Shirasagi port for 2025/2026 spec parity is a gap.

## 5. Material Theme Builder

- **Source:** [material-foundation/material-theme-builder](https://github.com/material-foundation/material-theme-builder) is Apache-2.0 and **archived 2025-05-21**. The web tool at https://material-foundation.github.io/material-theme-builder/ is a Flutter web app and still responds. The README links the Figma plugin at https://goo.gle/material-theme-builder-figma.
- **Export formats** (read from the compiled [main.dart.js](https://material-foundation.github.io/material-theme-builder/main.dart.js)): Android Views (XML), Jetpack Compose (Theme.kt), Flutter (Dart), Web (CSS), Material Theme (JSON).
  - Android: `values/colors.xml`, `values/themes.xml`, `values-night/…`.
  - Compose: `ui/theme/Color.kt` and `Theme.kt`.
  - Web: `css/light.css`, `light-mc.css`, `light-hc.css`, `dark*.css`.
  - The JSON export has `seed`, `coreColors`, `extendedColors`, `schemes` and `palettes` keys, and the schemes include `light-medium-contrast` and `light-high-contrast`.
- **Roles:** the web app's code contains `primaryFixed`, `primaryFixedDim`, `onPrimaryFixed`, `surfaceContainerLowest`, `surfaceContainerLow`, `surfaceContainer`, `surfaceContainerHigh` and `surfaceContainerHighest`. This was inferred from the JS strings only, not from an actual exported file.
- **Caveats:**
  - It is a GUI tool that outputs colours only. It does not export component tokens.
  - Its README notes the "Surfaces 1–5" overlays were replaced by tonal surface tokens, and that fixed accents were added.
  - Spec year (2021 vs 2025/2026) is unverified.

## 6. Material 3 Design Kit (Figma Community)

- **URL:** https://www.figma.com/community/file/1035203688168086460/material-3-design-kit. It was published by the "Material Design" account and [linked as the M3 Figma Design Kit](https://m3.material.io/blog/compose-material-3-is-stable) in the 2026-11-18 Compose 1.5 post. The page JSON-LD shows 57,672 likes and 1,149,823 uses.
- The kit works with the Material Theme Builder plugin and points to the Google Icons Library for icons.
- **License:** **not verified.** Figma blocked the JS-less fetch, and the HTML had no licence field. No separate "Expressive" kit was found; the same file is the only kit the m3 blog links.
- **Variables and tokens:** not verified. The m3 [design-tokens page](https://m3.material.io/foundations/design-tokens) lists "Design Kit (Figma)" and "Material baseline theme and tokens (DSP)" as the resources.

## 7. m3.material.io (spec site)

The site is an Angular app, but its data is plain, unauthenticated JSON.

- **Discovery:**
  - `main.*.js` contains `environment:{carbonVersion:"2026-11-19_06-20-01"}` and 95 route entries of the form `{"slug":…,"exportedCarbonFileId":…}`.
  - Page content is at `https://m3.material.io/_dsm/content/m3/{carbonVersion}/{exportedCarbonFileId}`. Text is in `htmlValue` fields.
  - Token tables are at `https://m3.material.io/_dsm/data/dsdb-m3/{carbonVersion}/TOKEN_TABLE.{componentId}.json`. The `componentId` is the tail of the `resourceName` (`designSystems/20543ce18892f7d9/components/<id>`) found in the page JSON.
- **Working example:** the [Buttons token table](https://m3.material.io/_dsm/data/dsdb-m3/2026-11-19_06-20-01/TOKEN_TABLE.1c4257f8804f9478.json) is HTTP 200, `application/JSON`, 19,978,489 bytes.
  - `system.dsdbVersion` is **"41.1.12"**; `displayName` is "Google Material 3".
  - Counts: 697 `tokens`, 898 `values`, 16 `tokenSets` (for example `md.comp.button.xsmall` and `md.comp.button.filled`), and `contextTagGroups` for motion.scheme, platform, font, theme, audience, device, contrast and others.
  - Tags include `expressive`, `standard`, `light`, `dark`, `high.contrast`, `medium.contrast`, `compose`, `web`, `android`, `static` and `variable`.
  - A value looks like `{"length":{"value":40,"unit":"DIPS"}}` under token `md.comp.button.small.container.height`.
- **Enumeration:** crawling the 95 routes found **38 distinct component TOKEN_TABLE pages** (app-bars, badges, buttons, button-groups, fab-menu, loading-indicator, split-button, toolbars, and so on).
- **License:**
  - The footer links only the Google [Terms of Service](https://policies.google.com/terms) and Privacy Policy.
  - No CC-BY or Apache notice was found in the bundle. The CC-BY policy at [developers.google.com/terms/site-policies](https://developers.google.com/terms/site-policies) applies to Google Developers pages, and I did not verify that it covers m3.material.io.
  - [robots.txt](https://m3.material.io/robots.txt) disallows only `/archive`, `/search.html` and query-string variants.
  - The files contain Google employee names and emails (author fields), so avoid storing them.
- **Caveats:** undocumented, versioned by build, and can change at any time. Use it for diffing and verification, not as a redistributed source. The other generators here (Compose, Flutter, MDC, material-web) emit Apache or BSD output from this same database, so use those for shipped values.

## 8. Icons and fonts

**Material Symbols and Material Icons** ([google/material-design-icons](https://github.com/google/material-design-icons)):

- **Licence:** Apache-2.0. The README states "available … under the Apache License Version 2.0", and the [Material Symbols guide](https://developers.google.com/fonts/docs/material_symbols) says the same.
- **Currency:** last commit 2026-10-23 ("Update Symbols"). The repo is updated roughly weekly.
- **Variable fonts:** `variablefont/MaterialSymbols{Outlined,Rounded,Sharp}[FILL,GRAD,opsz,wght].{ttf,woff2,codepoints}`. The Outlined TTF is about 10.7 MB. The codepoints file has 4,303 entries.
- **Axes per README:** opsz 20–48, wght 100–700, GRAD −50…200 (the guide gives the reversed-contrast example as −25), FILL 0–1. The README says "Fill from 0 to 100", contradicting the guide's 0/1; I did not read the font's `fvar` table.
- **Also in the repo:** per-icon `symbols/web|android|ios` SVGs (1,000 listed in the `web` directory), and the legacy Material Icons set, "no longer updated".
- **Excluded:** third-party logos.

**Roboto and Roboto Flex:**

- Both are OFL-1.1: [google/fonts ofl/roboto](https://github.com/google/fonts/tree/main/ofl/roboto) and [ofl/robotoflex](https://github.com/google/fonts/tree/main/ofl/robotoflex). Sources are [googlefonts/roboto-3-classic](https://github.com/googlefonts/roboto-3-classic) (OFL-1.1) and [googlefonts/roboto-flex](https://github.com/googlefonts/roboto-flex) (OFL-1.1).
- Roboto is the M3 default. The [m3 typography page](https://m3.material.io/styles/typography) says "Roboto is the default for both typefaces" and "Roboto Flex … not yet part of the M3 typescale".
- Axes from the [Google Fonts metadata](https://fonts.google.com/metadata/fonts):
  - Roboto: wdth 75–100, wght 100–900.
  - Roboto Flex: wght 100–1000, wdth 25–151, opsz 8–144, slnt −10–0, GRAD −200–150, plus the parametric axes XOPQ, XTRA, YOPQ, YTAS, YTDE, YTFI, YTLC and YTUC.

**Google Sans Flex and Google Sans (new since mid-2025):**

- **Source:** [googlefonts/googlesans-flex](https://github.com/googlefonts/googlesans-flex), OFL-1.1, [latest release v5.000 (2026-10-09)](https://github.com/googlefonts/googlesans-flex/releases). It is in [google/fonts ofl/googlesansflex](https://github.com/google/fonts/tree/main/ofl/googlesansflex).
- **Google Fonts metadata:** added 2025-11-12. Axes: ROND 0–100, opsz 1–144, slnt −10–0, wdth 25–151, wght 1–1000.
- **Positioning:** the README calls it "the Google's corporate branding typeface".
- **Google Sans** (including italic) is also OFL in [google/fonts ofl/googlesans](https://github.com/google/fonts/tree/main/ofl/googlesans), source [googlefonts/googlesans](https://github.com/googlefonts/googlesans). Google Sans Code is listed in the Google Fonts metadata as well.
- **Trademarks:** the repo's [TRADEMARKS.txt](https://raw.githubusercontent.com/googlefonts/googlesans-flex/main/TRADEMARKS.txt) says:
  - There are no Reserved Font Names.
  - "Google", "Google Sans" and "Google Sans Flex" are trademarks of Google LLC.
  - They may not be used in a way that implies affiliation or sponsorship, and may not be part of your company, product or domain name.
  - Modified fonts can be redistributed under the OFL, but should not carry the Google marks.
- **Material tie:** Roboto Flex is the only Flex font in the Compose, Flutter or Web token files. Google Sans Flex is a brand typeface, not an M3 default.

## 9. androidx graphics-shapes and MaterialShapes

- **Source:**
  - [androidx/graphics/graphics-shapes](https://github.com/androidx/androidx/tree/androidx-main/graphics/graphics-shapes), Apache-2.0 (repo licence), Kotlin Multiplatform `commonMain`.
  - Files include `RoundedPolygon.kt`, `Morph.kt`, `Cubic.kt`, `CornerRounding.kt`, `Features.kt`, `FeatureMapping.kt`, `PolygonMeasure.kt`, `SvgPathParser.kt`, `Shapes.kt`.
  - Stable [1.1.0 (2025-10-22)](https://developer.android.com/jetpack/androidx/releases/graphics) ("last updated Oct 7 2026"). Last repo commit 2026-11-06.
- **`MaterialShapes`:** [compose/material3/…/MaterialShapes.kt](https://raw.githubusercontent.com/androidx/androidx/androidx-main/compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/MaterialShapes.kt) defines exactly 35 shapes (Apache header, Copyright 2024). The names are:
  - Circle, Square, Slanted, Arch, Fan, Arrow, SemiCircle, Oval, Pill, Triangle, Diamond, ClamShell, Pentagon, Gem.
  - Sunny, VerySunny, Cookie4/6/7/9/12Sided, Ghostish, Clover4/8Leaf, Burst, SoftBurst, Boom, SoftBoom.
  - Flower, Puffy, PuffyDiamond, PixelCircle, PixelTriangle, Bun, Heart.
- **How they are defined:** each is a `RoundedPolygon` built from unit-square vertices with `CornerRounding`, for example `Square = rectangle(1f,1f, rounding = CornerRounding(0.3))`. Cookies use `PointNRound(Offset(0.723f,0.884f), CornerRounding(0.394f))` repeated N times via `customPolygon`. Some shapes use matrix transforms (rotate −45/−90/−135, scale 0.64 or 0.742).
- **Porting:** a `Morph` interpolates between `RoundedPolygon` cubic sets. The output is a list of cubic Béziers, which maps directly to a XAML `PathGeometry` or Skia `SKPath`.
- **Existing C# port:** [Shirasagi0012/Material3Expressive.Avalonia `modules/MaterialShapes`](https://github.com/Shirasagi0012/Material3Expressive.Avalonia) is an Apache-2.0 `graphics-shapes` port with `RoundedPolygon.ToGeometry()`, `Morph.ToGeometry(progress)` and tests. It is a single-author project with 1 star, and its README says Codex was used heavily and not every file has been reviewed. Treat it as a reference only.
- **Status:** `MaterialShapes` was promoted to stable in April 2026 ([commit 7dbb401](https://github.com/androidx/androidx/commit/7dbb401ac)), then re-tagged `Expressive` on 2026-04-16 ([commit 25b1563](https://github.com/androidx/androidx/commit/25b156369)).

## 10. Flutter

- **Old data (deprecated):** [flutter/flutter `dev/tools/gen_defaults/data/*.json`](https://github.com/flutter/flutter/tree/master/dev/tools/gen_defaults/data) is 59 JSON files. The last data commit is [182c266 "Update tokens to v6.1" (2024-09-04)](https://github.com/flutter/flutter/commit/182c26696), and `button_filled.json` has `"version": "6_1_0"`. The [README](https://raw.githubusercontent.com/flutter/flutter/master/dev/tools/gen_defaults/README.md) says "This legacy tool is deprecated … frozen SDK Material library" and points to `material_ui`. It is stale and has no Expressive tokens.
- **Active data:** [flutter/packages `packages/material_ui/tool/gen_defaults/data/`](https://github.com/flutter/packages/tree/main/packages/material_ui/tool/gen_defaults/data) (BSD-3-Clause, `material_ui` 1.11.1).
  - 159 Dart files. 156 carry `// Version: 38.2.83` (the remaining 3 are small struct helpers with no version string). Updated in [flutter/packages#13082 (2026-10-01)](https://github.com/flutter/packages/commit/8dd3f9563f69266d4d3eb029c3299ee77a3f00b2).
  - Coverage includes:
    - `button_xsmall…xlarge`, `button_group_*`, `split_button_*`, `icon_button_*`.
    - `toolbar_*`, `fab_menu_*`, `loading_indicator`, `slider_xsmall…xlarge`.
    - `menus_standard/vibrant`, `list_*`, `nav_bar*`, `nav_rail*`.
    - `color_light/dark` with `_medium_contrast` and `_high_contrast` variants, `typescale_emphasized`, `motion_expressive`, `measurement`.
  - Each token is a `static const` with a `/// md.comp.button.small.container.height` doc comment holding the full name. Shapes use `ShapeStruct(family: 'SHAPE_FAMILY_CIRCULAR'|'ROUNDED_CORNERS', topLeft…)` ([example](https://raw.githubusercontent.com/flutter/packages/main/packages/material_ui/tool/gen_defaults/data/button_small.dart)).
  - The [README](https://raw.githubusercontent.com/flutter/packages/main/packages/material_ui/tool/gen_defaults/README.md) says tokens are "sourced from an internal Google database".
- **Expressive status in Flutter widgets:**
  - [m3 develop/flutter](https://m3.material.io/develop/flutter) (page updated 2026-07-17): "M3 Expressive is not available on Flutter".
  - The umbrella issue [flutter/flutter#168813](https://github.com/flutter/flutter/issues/168813) is still open.
  - M3E button widgets are landing in `material_ui` (the [Nov 2026 commits](https://github.com/flutter/packages/commit/da586f5c6), including Expressive FilledButton and OutlinedButton).
- **Machine-extractable:** yes, with a simple Dart-const regex (`static const <type> (\w+) = (.+);`, with the preceding `///` line as the name).

## 11. Other official token or DSP exports

- [material-foundation/material-tokens](https://github.com/material-foundation/material-tokens): Apache-2.0, **archived 2023-08-15**. It has Design System Package (DSP) JSON at `dsp/data/tokens.json` and Style Dictionary outputs, and holds baseline values only. The m3 [design-tokens page](https://m3.material.io/foundations/design-tokens) still lists it.
- No official Expressive JSON or DSP export from Google was found. The nearest equivalents are the Flutter data files and the DSDB endpoint above.
- `androidx/wear/compose/compose-material3/…/tokens` (my guessed path) returned 404. The Wear M3 token location was not found; that is a gap.

---

## Summary

### (a) Best source of truth and recommended pipeline

| Need | Best source |
|---|---|
| Most current structured values (sizes, shapes, state, motion, type) | androidx Compose tokens at pinned SHA `76990c62ac531d3642e624e35eeadfe2298505b7` (v41.1.19) |
| Full `md.*` names plus current colours and contrast variants | Flutter `material_ui` gen_defaults data (38.2.83) |
| Easiest SCSS parsing with `md.*` names in comments | material-web `tokens/versions/latest/sass` (34.0.21) |
| Cross-check against upstream | m3.material.io `TOKEN_TABLE.*.json` (41.1.12), verification only |

Pipeline:

1. **Pin** exact commits of androidx, `flutter/packages` and `material-color-utilities`. Add a script that re-reads the `VERSION:` header and fails on drift.
2. **Parse the androidx token files with regexes** into an intermediate JSON.
   - Resolve `MeasurementTokens.SpaceN`, `ShapeKeyTokens.CornerX` → `ShapeTokens`, `TypographyKeyTokens.X` → `TypeScaleTokens`, and `ColorSchemeKeyTokens.X`.
   - Emit XAML `ResourceDictionary` entries (`Double`, `CornerRadius`, `Thickness`, `FontWeight`, colour keys).
   - Springs: damping and stiffness go to XAML via a composition spring (a mass of 1 gives ω = √stiffness and period = 2π/ω; this conversion is my derivation, not a Google statement).
3. **Names:** align each androidx token to its full `md.comp.*` name using the Flutter `///` comments or the material-web `///` lines, so the generated keys survive upstream renames. Compose renamed several files in the 41.1.19 update.
4. **Colours:** do not use androidx `ColorLight/DarkTokens` (v0_210, baseline).
   - Take scheme values from Flutter `color_light/dark` plus the medium/high-contrast files, or from MCU Kotlin/TS `SpecVersion 2025/2026`.
   - Apply the Expressive `on*Container` override (tone 30).
   - Generate fixed, fixed-dim and `surfaceContainer*` roles.
5. **Shapes:** port `RoundedPolygon`, `Morph` and the 35 `MaterialShapes` to C# on top of `SkiaSharp`, using the Avalonia port as a reference.
6. **Fonts and icons:** ship Roboto (OFL) and Material Symbols Outlined/Rounded/Sharp (Apache-2.0), and optionally Roboto Flex. Do not hardcode Google Sans.
7. **Verification:** run a periodic diff against the m3 `TOKEN_TABLE.*.json` for the components you ship.
8. **Attribution:** emit `NOTICE` entries per source file.

Two cautions. First, Compose intentionally lags on some values (see 41.1.19 commit message). Second, compare any value you adopt against Flutter and the DSDB before treating it as the design intent.

### (b) Material 3 Expressive vs baseline M3

- **Positioning:** [not a new version ("this isn't M4")](https://m3.material.io/blog/building-with-m3-expressive). The announcement date (Google I/O May 2025) is supported only by the `utm_campaign=IO25` tag in links; I did not independently verify the date.
- **Components:** 14 new or updated expressive components listed there:
  - App bars, button groups, buttons, extended FAB, FAB menu, FABs, icon buttons, loading indicator.
  - Navigation bar, navigation rail, progress indicators, sliders, split button, toolbars.
  - New in that list: button groups, common buttons, FABs, loading indicator, navigation bar, split button, toolbars. Token-file evidence is in item 1.
- **Sizes and variants:** buttons, icon buttons and split buttons have XS–XL sizes (token files `ButtonXSmall…XLarge`, `IconButtonXSmall…XLarge`, `SplitButtonXSmall…XLarge`). Square and round shapes, pressed and selected shape changes, and toggle buttons with shape morph (the pressed-corner spring is in [button_small.dart](https://raw.githubusercontent.com/flutter/packages/main/packages/material_ui/tool/gen_defaults/data/button_small.dart): `pressed.container.corner-size.motion.spring.*`).
- **Shape:** a library of [35 shapes with a built-in morph animation](https://m3.material.io/blog/building-with-m3-expressive); new corner tokens `CornerLargeIncreased` (20), `CornerExtraLargeIncreased` (32), `CornerExtraExtraLarge` (48).
- **Motion:** a [physics-based "motion scheme"](https://m3.material.io/blog/m3-expressive-motion-theming) with Expressive and Standard presets, and spatial and effects springs. Values are in item 1. The older cubic-bézier easings and durations remain in `MotionTokens`.
- **Typography:** 15 emphasized styles (heavier weights, for example LabelLarge to Bold). The m3 blog also describes variable-font axes, but [Roboto Flex is not yet part of the M3 scale](https://m3.material.io/styles/typography). Compose 1.5 allows a custom brand font across the whole scale.
- **Colour:**
  - Expressive colour schemes are now stable in Compose, and MCU has `SpecVersion` 2025 and 2026 and a CMF variant. I could not read the blog's colour section in full (output truncated at the "Vibrant color schemes" paragraph), so the exact colour changes are not verified beyond the tone-30 `on*Container` override.
  - Focus-ring changes are verified: Compose 1.5.0 adds "inset focus rings" in the new ripple artifact.
- **Layout and spacing (I/O 2026):** an Expressive layout scaffold, a new spacing system built on an 8dp scale (`MeasurementTokens` in Compose), expressive lists and menus, and expressive search and search app bar ([what's new at I/O 2026](https://m3.material.io/blog/whats-new-at-io26)).
- **Other updates (I/O 2026):** guidance for watches and XR (the watches page is on m3.material.io).
- **Platform availability:** Compose stable (1.5.0). MDC-Android shipped Expressive styles in 1.14.0 and is now in maintenance. Web has experimental `labs/gb` only. Flutter widgets are in progress (above).

### (c) Legal summary (not legal advice)

**Can copy verbatim, with licence and attribution:**

- androidx token and shape Kotlin, MDC-Android XML, material-web SCSS, MCU and Material Symbols: all Apache-2.0. Keep each file's "Copyright … The Android Open Source Project" or "Google LLC" header, add a NOTICE entry, and mark your modifications (Apache-2.0 section 4). The root `LICENSE.txt` is the licence text.
- Flutter `material_ui` data files: BSD-3-Clause ("Copyright 2013 The Flutter Authors"). Keep the notice.
- Roboto, Roboto Flex, Google Sans and Google Sans Flex: OFL-1.1. Bundling is allowed. Keep the OFL text, do not sell the font by itself, and preserve the copyright statement. These fonts have no Reserved Font Names.

**Cannot or risky:**

- The Google, Google Sans and Google Sans Flex **trademarks**, per the googlesans-flex TRADEMARKS.txt: no implied affiliation, and not in your product or domain names. Google's [site policies](https://developers.google.com/terms/site-policies) also say Google trademarks and brand features are not covered by the open licences.
- The m3.material.io spec pages and the DSDB JSON: no licence was found, so do not redistribute them. Using the Apache or BSD generator outputs avoids the question.
- The Figma M3 Design Kit and the Theme Builder web tool: terms not verified. Check Figma's licence field in the UI before copying assets.
- Third-party logos are excluded from the Material icon set.
- The "Material Design" or "Material 3" name and logo: no trademark policy was found, so this is unverified. Use "inspired by Material Design" or consult counsel.
- Any C# port whose licence differs from its Apache-2.0 upstream (Bdziam.DynamicColor is MPL-2.0, MaterialTheming is MIT): vet it before depending on it.

## Gaps and uncertainties

- **Figma kit:** licence, variables, last-updated date and any separate Expressive kit were not verified (Figma returned 403 or an unrendered page).
- **Theme Builder:** the export formats and role names were read from compiled JS strings, not from a downloaded export. Spec year support is unverified.
- **m3.material.io licence and terms:** not located. `carbonVersion` rotates, so the example URLs may stop working.
- **Blog text** for the colour section of "Building with M3 Expressive" was truncated; I did not see the full list of colour changes.
- **MaterialColorUtilities C# ports:** I did not check which spec years they implement.
- **Wear Compose M3 tokens** location not found.
- **Material Symbols axis ranges:** the README gives FILL "0 to 100" and GRAD −50…200, while docs say 0/1 and −25; not checked against the font's `fvar`.
- **Compose Material 3 alphas:** I did not review whether post-1.5.0 token changes are queued.
- **Google I/O May 2025 date** for Expressive's announcement is accepted from the task statement; the `IO25` tag is the only supporting evidence found.

</details>

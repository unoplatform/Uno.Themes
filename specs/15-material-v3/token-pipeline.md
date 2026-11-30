# Material token pipeline (`build/material-tokens`)

Plan phase 1. Generates Uno XAML resources from Google's open-source Material token data, so a
token update is a reviewable diff instead of hand-copied values.

## Layout

| Path | What | Edited by |
|---|---|---|
| `build/material-tokens/upstream.lock.json` | Pinned upstream sources: repository, commit, folder, license and the SHA-256 of every file | `bump` (or by hand, then `build`) |
| `build/material-tokens/tokens.json` | The normalized token database, one token per line | `build` only |
| `build/material-tokens/token-map.json` | Which token feeds which Uno resource key, as which XAML form, in which file | Hand |
| `build/material-tokens/.cache/` | Downloaded upstream files (gitignored) | `build`, `check --upstream` |
| `src/library/Uno.Material/Styles/Application/v3/Tokens/*.xaml` | Generated resources, merged into `mergedpages.v3.xaml` by the existing glob. Exception: `StateLayers.xaml` is excluded from the merge and loaded as `MaterialExpressiveTheme`'s palette layer, because opacities must reach the code-built semantic brushes | `generate` only — never by hand |
| `build/material-tokens/MaterialTokens` | The tool | |
| `build/material-tokens/MaterialTokens.Tests` | Its unit tests (MSTest) | |

## Commands

```pwsh
dotnet run --project build/material-tokens/MaterialTokens -- build               # sync pinned upstream, rebuild tokens.json, generate
dotnet run --project build/material-tokens/MaterialTokens -- generate            # tokens.json + token-map.json → XAML (offline)
dotnet run --project build/material-tokens/MaterialTokens -- check               # exit 1 when generated XAML is stale (offline; CI)
dotnet run --project build/material-tokens/MaterialTokens -- check --upstream    # also exit 1 when tokens.json no longer matches the pins
dotnet run --project build/material-tokens/MaterialTokens -- bump compose <sha>  # move a pin, rebuild, print the token diff
dotnet test build/material-tokens/MaterialTokens.Tests
```

`GITHUB_TOKEN` / `GH_TOKEN` is used for the one GitHub API call per source that lists the files of a
new pin; file contents come from `raw.githubusercontent.com`.

## Sources

| Id | Repository | Folder | License | Pinned |
|---|---|---|---|---|
| `compose` | `androidx/androidx` | `compose/material3/material3/src/commonMain/kotlin/androidx/compose/material3/tokens` (`*.kt`) | Apache-2.0 | `76990c6`, token version 41.1.19 (123 of 132 files) |
| `flutter` | `flutter/packages` | `packages/material_ui/tool/gen_defaults/data` (`*.dart`) | BSD-3-Clause | `8dd3f95`, token version 38.2.83 |

The m3.material.io token tables are not used: they carry no license (research, section 7).

## How `tokens.json` is built

1. **Parse.** Both sources are generated code with a small, regular grammar: Kotlin `object` members
   (`inline val X: T get() = …`, `val X = …`, `const val X = …`) and Dart `static const` members with
   a `/// md.*` doc comment. One expression parser covers both (numbers with `dp`/`sp`/`f` suffixes,
   strings, dotted names, calls with positional or named arguments). A form it does not know becomes
   an entry under `issues` in `tokens.json`; it is never dropped silently.
2. **Name.** Flutter states every token's `md.*` name, so Flutter supplies names and structure.
3. **Contexts.** One md name can exist in several contexts, such as the light and dark colour schemes,
   or the standard and expressive motion schemes. Those tokens are keyed `md.*@context`, with the
   context taken from the Flutter class name. The context names are: `light`, `dark`,
   `light-medium-contrast`, `light-high-contrast`, `dark-medium-contrast`, `dark-high-contrast`,
   `standard` and `expressive`.
4. **Align.** Each Compose object is paired with the Flutter class of the same token set, ignoring
   word order: `FilledButtonTokens` ↔ `TokenButtonFilled`. A small alias table covers renamed sets
   (`StateLayerTokens` ↔ `TokenState`, `BaselineButtonTokens` ↔ `TokenButton`, …). Members are paired by
   name, plus three spelling rules:
   - Flutter spells state-layer opacities out (`hoverStateLayerOpacity` ↔ `HoverOpacity`).
   - Compose suffixes easings (`EasingLegacyCubicBezier`).
   - Compose drops leading words that repeat the set (`listItemBetweenSpace` ↔ `ItemBetweenSpace`).
     This is a looser rule, applied only after exact pairs are taken.
5. **Merge.** When both sources state a token:
   - Equal values: `from: both`.
   - Different values: the source whose *file* carries the newer token version wins, unless Compose
     marks its value `TODO(b/588071802)` ("outdated, but updating it is a breaking visual change").
     The losing value is kept as `otherType`/`otherValue` for review. This refines plan decision D9:
     Compose's colour files are at `v0_210`, so the Flutter light-scheme `on-*-container` tones (tone 30,
     the Expressive change) win automatically.
   - Compose-only values are kept as `compose:Object.Member`.
6. **References.** `ref` records the token a value points at when a source says so. Compose keeps
   component shapes as references (`md.sys.shape.corner.medium`) where Flutter inlines the radius.

State at the pins: 4,667 tokens. 2,024 are confirmed by both sources, 1,879 come only from Flutter
(palette, contrast schemes, Flutter-only sets) and 764 only from Compose (autocomplete, menus,
expressive list and text-field members). Parse issues: 0.

The sources disagree on 18 tokens, all reviewed. Flutter wins 16, because Compose marks the value
outdated or its file is older. Compose wins 2:
- `md.comp.navigation-bar.container.height`: 64, the Expressive short bar.
- `md.sys.motion.easing.emphasized`: Compose's cubic approximation of Flutter's SVG path. A XAML
  `KeySpline` can only use the cubic.

## Mapping (`token-map.json`)

Each output is one XAML file; each resource has a `key`, a `token` and a form (`as`).

| Form | Token type | XAML |
|---|---|---|
| `Double`, `Int32` | `number`, `duration`, a `typescale` part (`property`) | `x:Double`, `x:Int32` |
| `Duration` | `duration` (ms) | `Duration` (`0:0:0.05`) |
| `KeySpline` | `cubic` | `x:String` (`0.2,0,0,1`), the WinUI convention for `KeySpline` resources |
| `CornerRadius` | `shape` (rounded) | `CornerRadius`; a circular shape is rejected, map it to a size-capped key |
| `Thickness`, `HorizontalThickness` | `number` | `Thickness`: uniform, or `N,0,N,0` |
| `String`, `FontWeight` | `string`, a weight number | `x:String` (weights by name, like `Typography.xaml`) |
| `CharacterSpacing` | `typescale` | `x:Int32` = tracking ÷ size × 1000, truncated like `Typography.xaml` |
| `BrushAlias`, `ColorAlias` | `color-role` | `StaticResource` to `{Role}Brush` / `{Role}Color`, with `colorRoles` for Uno's differing names |

`themes` emits a `ThemeDictionaries` block per theme and reads `token@context` for each (for example
`{"Light": "light", "Default": "dark"}`). Keys a later layer must override belong there
(`specs/lessons.md`). A missing token, a type a form cannot take, or a key generated twice fails the run.

First slice (phase 1): `Styles/Application/v3/Tokens/Motion.xaml`, 50 new v3 keys, none consumed yet:
- `MaterialMotionDuration{Short,Medium,Long,ExtraLong}{1-4}`
- `MaterialMotionEasing*KeySpline`
- `MaterialMotionSpring{Standard,Expressive}{Default,Fast,Slow}{Spatial,Effects}{Damping,Stiffness}`

## Deviations from the plan

- **No vendored sources (D5).** About 300 upstream files (~1 MB) are not committed. Instead, the lock
  pins commit and per-file hashes, and the committed `tokens.json` is the reviewable artifact. The XAML
  generation and the CI check are offline. `check --upstream` re-derives `tokens.json` from the pins.
- **A project, not a file-based script.** The parsers need unit tests; `build/scripts` holds single-file
  apps without tests. The projects are isolated from the repo-root props the same way.
- **MCU and graphics-shapes are not pinned yet.** They are ported, not parsed, and get pinned in
  phases 2 and 4 where they are used.
- **`--verify-dsdb` is not implemented.** The m3.material.io JSON has no license; the Compose/Flutter
  cross-check covers the same purpose for now.

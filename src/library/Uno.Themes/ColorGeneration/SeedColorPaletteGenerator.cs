// Based on the dynamic color scheme generation from material-color-utilities
// by Google under the Apache License 2.0.
// Original source: https://github.com/material-foundation/material-color-utilities
// SPDX-License-Identifier: Apache-2.0

using System;
using System.Collections.Generic;
using Uno.Themes.ColorGeneration.Hct;

#if WinUI
using Microsoft.UI.Xaml;
using Windows.UI;
#else
using Windows.UI;
using Windows.UI.Xaml;
#endif

namespace Uno.Themes.ColorGeneration;

/// <summary>
/// Generates a complete semantic color palette (Light + Dark) from seed color(s),
/// following the Material Design 3 tonal palette system.
/// </summary>
internal sealed class SeedColorPaletteGenerator
{
	/// <summary>
	/// Shared default instance.
	/// </summary>
	internal static SeedColorPaletteGenerator Default { get; } = new();

	// Single-entry cache: stores only the most recent seed → palette result.
	// Runtime color picking only uses one seed at a time, so this avoids
	// unbounded growth from dragging a color picker.
	private (int primary, int? secondary, int? tertiary, SeedColorMode mode, bool material3Surfaces) _cacheKey;
	private ResourceDictionary _cacheValue;

	internal ResourceDictionary Generate(
		Color primarySeedColor,
		Color? secondarySeedColor = null,
		Color? tertiarySeedColor = null,
		SeedColorMode mode = SeedColorMode.Fidelity,
		bool material3Surfaces = false)
	{
		// Seeds are treated as fully opaque, matching material-color-utilities. Fidelity mode pins
		// the seed verbatim, so a translucent seed would otherwise produce translucent Primary and
		// SurfaceTint brushes and void the OnPrimary contrast guarantee (ContrastRatio ignores alpha).
		primarySeedColor = WithOpaqueAlpha(primarySeedColor);
		if (secondarySeedColor is { } sec2)
		{
			secondarySeedColor = WithOpaqueAlpha(sec2);
		}
		if (tertiarySeedColor is { } ter2)
		{
			tertiarySeedColor = WithOpaqueAlpha(ter2);
		}

		var key = (
			ColorToArgb(primarySeedColor),
			secondarySeedColor is { } sec ? (int?)ColorToArgb(sec) : null,
			tertiarySeedColor is { } ter ? (int?)ColorToArgb(ter) : null,
			mode,
			material3Surfaces);

		if (_cacheValue is not null && _cacheKey == key)
		{
			return _cacheValue;
		}

		var result = GenerateCore(primarySeedColor, secondarySeedColor, tertiarySeedColor, mode, material3Surfaces);
		_cacheKey = key;
		_cacheValue = result;
		return result;
	}

	private static ResourceDictionary GenerateCore(
		Color seedColor,
		Color? secondarySeedColor,
		Color? tertiarySeedColor,
		SeedColorMode mode,
		bool material3Surfaces)
	{
		// An out-of-range value (a consumer cast) degrades to the Fidelity default rather than
		// throwing — this runs inside property-changed callbacks.
		bool preserveSeedColor = mode != SeedColorMode.TonalSpot;

		int seedArgb = ColorToArgb(seedColor);
		var seedHct = HctColor.FromArgb(seedArgb);
		double hue = seedHct.Hue;
		double chroma = seedHct.Chroma;

		// Derive the six tonal palettes. Two variants, matching material-color-utilities'
		// CorePalette.of(argb, isContent:):
		//  - SeedColorMode.Fidelity (default, M3 "content"): every palette is scaled from the
		//    seed's own chroma, so the generated ramp stays faithful to the seed — a gray seed
		//    produces a gray palette rather than a colored one.
		//  - SeedColorMode.TonalSpot (the pre-8.0 behavior): a minimum chroma of 48
		//    on Primary and fixed chromas on the supporting palettes, which guarantees vibrant
		//    output at the cost of distorting the seed.
		double primaryChroma = preserveSeedColor ? chroma : Math.Max(chroma, 48);
		var primary = new TonalPalette(hue, primaryChroma);

		TonalPalette secondary;
		if (secondarySeedColor is { } secSeed)
		{
			// An explicit seed always uses its own hue and chroma verbatim, in either variant.
			// In Fidelity mode its light role is additionally pinned to the seed itself (below).
			var secHct = HctColor.FromArgb(ColorToArgb(secSeed));
			secondary = new TonalPalette(secHct.Hue, secHct.Chroma);
		}
		else
		{
			secondary = new TonalPalette(hue, preserveSeedColor ? chroma / 3.0 : 16);
		}

		TonalPalette tertiary;
		if (tertiarySeedColor is { } terSeed)
		{
			var terHct = HctColor.FromArgb(ColorToArgb(terSeed));
			tertiary = new TonalPalette(terHct.Hue, terHct.Chroma);
		}
		else
		{
			tertiary = new TonalPalette(hue + 60.0, preserveSeedColor ? chroma / 2.0 : 24);
		}

		var neutral = new TonalPalette(hue, preserveSeedColor ? Math.Min(chroma / 12.0, 4.0) : 4);
		var neutralVariant = new TonalPalette(hue, preserveSeedColor ? Math.Min(chroma / 6.0, 8.0) : 8);

		// Error palette is intentionally omitted — it uses fixed values (hue=25, chroma=84)
		// independent of the seed color, matching the Material Theme Builder behavior.
		// The built-in SharedColorPalette.xaml already defines the correct Error colors.
		// Scrim is not seed-derived either (M3 pins it to black), so the base palette keeps it.

		// Build the resource dictionary
		var lightDict = new ResourceDictionary();
		var darkDict = new ResourceDictionary();

		// Key roles. In Fidelity mode the light role *is* the seed, verbatim — the promise
		// being that PrimaryColor (and SecondaryColor / TertiaryColor, when the consumer
		// supplied those seeds explicitly) renders the exact hex that was supplied. An
		// auto-derived Secondary / Tertiary has no seed of its own, so it stays at tone 40.
		int? pinnedPrimary = preserveSeedColor ? seedArgb : null;
		int? pinnedSecondary = preserveSeedColor && secondarySeedColor is { } pinSec ? ColorToArgb(pinSec) : null;
		int? pinnedTertiary = preserveSeedColor && tertiarySeedColor is { } pinTer ? ColorToArgb(pinTer) : null;

		// Primary
		int lightPrimary = SetKeyColor(lightDict, darkDict, "PrimaryColor", "OnPrimaryColor", primary, pinnedPrimary);
		SetColor(lightDict, darkDict, "PrimaryContainerColor", primary, 90, 30);
		SetColor(lightDict, darkDict, "OnPrimaryContainerColor", primary, 10, 90);
		SetColor(lightDict, darkDict, "PrimaryInverseColor", primary, 80, 40);
		SetColor(lightDict, darkDict, "PrimaryVariantDarkColor", primary, 30, 30);
		SetColor(lightDict, darkDict, "PrimaryVariantLightColor", primary, 70, 80);

		// Secondary
		SetKeyColor(lightDict, darkDict, "SecondaryColor", "OnSecondaryColor", secondary, pinnedSecondary);
		SetColor(lightDict, darkDict, "SecondaryContainerColor", secondary, 90, 30);
		SetColor(lightDict, darkDict, "OnSecondaryContainerColor", secondary, 10, 90);
		SetColor(lightDict, darkDict, "SecondaryVariantDarkColor", secondary, 30, 30);
		SetColor(lightDict, darkDict, "SecondaryVariantLightColor", secondary, 70, 80);

		// Tertiary
		SetKeyColor(lightDict, darkDict, "TertiaryColor", "OnTertiaryColor", tertiary, pinnedTertiary);
		SetColor(lightDict, darkDict, "TertiaryContainerColor", tertiary, 90, 30);
		SetColor(lightDict, darkDict, "OnTertiaryContainerColor", tertiary, 10, 90);

		SetFixedColors(lightDict, darkDict, "Primary", primary);
		SetFixedColors(lightDict, darkDict, "Secondary", secondary);
		SetFixedColors(lightDict, darkDict, "Tertiary", tertiary);

		// Background
		// Material 3 puts the page background and Surface at one tone (98 / 6), so the surface containers
		// step away from both in both themes; the legacy tones keep v2 and Simple unchanged.
		if (material3Surfaces)
		{
			SetColor(lightDict, darkDict, "BackgroundColor", neutral, 98, 6);
		}
		else
		{
			SetColor(lightDict, darkDict, "BackgroundColor", neutral, 99, 10);
		}
		SetColor(lightDict, darkDict, "OnBackgroundColor", neutral, 10, 90);

		// Surface
		if (material3Surfaces)
		{
			SetColor(lightDict, darkDict, "SurfaceColor", neutral, 98, 6);
		}
		else
		{
			SetColor(lightDict, darkDict, "SurfaceColor", neutral, 99, 20);
		}
		SetColor(lightDict, darkDict, "OnSurfaceColor", neutral, 10, 90);
		SetColor(lightDict, darkDict, "SurfaceVariantColor", neutralVariant, 90, 30);
		SetColor(lightDict, darkDict, "OnSurfaceVariantColor", neutralVariant, 30, 80);
		SetColor(lightDict, darkDict, "SurfaceInverseColor", neutral, 20, 90);
		SetColor(lightDict, darkDict, "OnSurfaceInverseColor", neutral, 95, 20);
		// SurfaceTint is M3's alias of Primary, so it follows the pinned value.
		lightDict["SurfaceTintColor"] = ArgbToColor(lightPrimary);
		darkDict["SurfaceTintColor"] = ArgbToColor(primary.GetArgb(80));

		// Surface containers, at the M3 tones.
		SetColor(lightDict, darkDict, "SurfaceDimColor", neutral, 87, 6);
		SetColor(lightDict, darkDict, "SurfaceBrightColor", neutral, 98, 24);
		SetColor(lightDict, darkDict, "SurfaceContainerLowestColor", neutral, 100, 4);
		SetColor(lightDict, darkDict, "SurfaceContainerLowColor", neutral, 96, 10);
		SetColor(lightDict, darkDict, "SurfaceContainerColor", neutral, 94, 12);
		SetColor(lightDict, darkDict, "SurfaceContainerHighColor", neutral, 92, 17);
		SetColor(lightDict, darkDict, "SurfaceContainerHighestColor", neutral, 90, 22);

		// Outline
		SetColor(lightDict, darkDict, "OutlineColor", neutralVariant, 50, 60);
		SetColor(lightDict, darkDict, "OutlineVariantColor", neutralVariant, 80, 30);

		// Shadow (fixed, not derived from seed)
		var shadowColor = Color.FromArgb(0x33, 0x00, 0x00, 0x00);
		lightDict["ShadowColor"] = shadowColor;
		darkDict["ShadowColor"] = shadowColor;

		var result = new ResourceDictionary();
		result.ThemeDictionaries["Light"] = lightDict;
		result.ThemeDictionaries["Default"] = darkDict;
		return result;
	}

	/// <summary>
	/// Writes a key role (Primary / Secondary / Tertiary) and its On* foreground. Unpinned, these
	/// are the M3 tones: 40 / 100 in Light. Pinned, the light role is the seed verbatim and its
	/// foreground is picked for contrast. Dark is always derived (80 / 20): a dark brand color
	/// pinned onto a dark surface is unreadable.
	/// </summary>
	/// <returns>The light role's ARGB value.</returns>
	private static int SetKeyColor(
		ResourceDictionary lightDict, ResourceDictionary darkDict,
		string key, string onKey, TonalPalette palette, int? pinnedLightArgb)
	{
		int light = pinnedLightArgb ?? palette.GetArgb(40);
		lightDict[key] = ArgbToColor(light);
		darkDict[key] = ArgbToColor(palette.GetArgb(80));

		lightDict[onKey] = ArgbToColor(
			pinnedLightArgb is { } pinned ? PickOnColor(pinned, palette) : palette.GetArgb(100));
		darkDict[onKey] = ArgbToColor(palette.GetArgb(20));

		return light;
	}

	/// <summary>
	/// Choose the foreground for a pinned key role. Because the seed's tone is whatever the
	/// consumer supplied, M3's fixed tone-100 foreground is not always legible on it; pick
	/// whichever palette extreme contrasts best. Tone 0 is included because tone 10 tops out
	/// near 3.8:1 against a mid-tone (~L*50) background, which would leave the default pairing
	/// below WCAG AA — white/black always reaches at least 4.58:1.
	/// </summary>
	private static int PickOnColor(int backgroundArgb, TonalPalette palette)
	{
		int onLight = palette.GetArgb(100);
		int onDark = palette.GetArgb(10);
		int black = palette.GetArgb(0);

		double lightContrast = ColorMath.ContrastRatio(backgroundArgb, onLight);
		double darkContrast = ColorMath.ContrastRatio(backgroundArgb, onDark);
		double blackContrast = ColorMath.ContrastRatio(backgroundArgb, black);

		if (lightContrast >= darkContrast && lightContrast >= blackContrast)
		{
			return onLight;
		}

		return darkContrast >= blackContrast ? onDark : black;
	}

	private static void SetColor(
		ResourceDictionary lightDict, ResourceDictionary darkDict,
		string key, TonalPalette palette, int lightTone, int darkTone)
	{
		lightDict[key] = ArgbToColor(palette.GetArgb(lightTone));
		darkDict[key] = ArgbToColor(palette.GetArgb(darkTone));
	}

	/// <summary>
	/// Writes M3's fixed roles for one key palette. They keep the same tone in Light and Dark, so
	/// a fixed container looks identical in both themes.
	/// </summary>
	private static void SetFixedColors(
		ResourceDictionary lightDict, ResourceDictionary darkDict, string role, TonalPalette palette)
	{
		SetColor(lightDict, darkDict, role + "FixedColor", palette, 90, 90);
		SetColor(lightDict, darkDict, role + "FixedDimColor", palette, 80, 80);
		SetColor(lightDict, darkDict, "On" + role + "FixedColor", palette, 10, 10);
		SetColor(lightDict, darkDict, "On" + role + "FixedVariantColor", palette, 30, 30);
	}

	private static Color WithOpaqueAlpha(Color color) =>
		color.A == 0xFF ? color : Color.FromArgb(0xFF, color.R, color.G, color.B);

	private static int ColorToArgb(Color color) =>
		(color.A << 24) | (color.R << 16) | (color.G << 8) | color.B;

	private static Color ArgbToColor(int argb) =>
		Color.FromArgb(
			(byte)((argb >> 24) & 0xFF),
			(byte)((argb >> 16) & 0xFF),
			(byte)((argb >> 8) & 0xFF),
			(byte)(argb & 0xFF));
}

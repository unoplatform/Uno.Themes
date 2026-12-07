#nullable enable

using System;
using System.Collections.Generic;
using Uno.Themes;
using Uno.Themes.ColorGeneration;
using Uno.Themes.ColorGeneration.Hct;
using Uno.Themes.Helpers;
using Windows.UI.ViewManagement;

#if WinUI
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Windows.UI;
#else
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
#endif

namespace Uno.Fluent;

/// <summary>
/// The Fluent accent resources: the <c>SystemAccentColor*</c> shades and the accent-derived tokens
/// (<c>AccentFillColor*</c>, <c>AccentTextFillColor*</c>, <c>TextOnAccentFillColor*</c>) the built-in
/// templates read, derived from the effective primary so built-in controls follow a seed or a
/// <c>PrimaryColor</c> override like the semantic brushes do.
/// </summary>
/// <remarks>
/// The closure is written alongside the shades because WinUI resolves its accent tokens from the
/// shades once, at load; on Uno the shades alone would cascade.
/// </remarks>
internal static class FluentAccentPalette
{
	// M3's primary tone, which TonalSpot pins the light Primary to; Fidelity keeps the seed's own tone.
	private const int AccentTone = 40;

	// The dark-theme Primary tone. Light2 (Fluent's dark-theme accent fill) sits here, so the built-in
	// accent and the semantic PrimaryColor agree in the dark theme.
	private const double DarkThemePrimaryTone = 80;

	private static readonly Color White = Color.FromArgb(0xFF, 0xFF, 0xFF, 0xFF);
	private static readonly Color Black = Color.FromArgb(0xFF, 0x00, 0x00, 0x00);

	// Fluent's on-accent secondary text: 70% white / 50% black.
	private static readonly Color WhiteSecondary = Color.FromArgb(0xB3, 0xFF, 0xFF, 0xFF);
	private static readonly Color BlackSecondary = Color.FromArgb(0x80, 0x00, 0x00, 0x00);

	private static readonly string[] ShadeKeys =
	{
		"SystemAccentColor",
		"SystemAccentColorLight1",
		"SystemAccentColorLight2",
		"SystemAccentColorLight3",
		"SystemAccentColorDark1",
		"SystemAccentColorDark2",
		"SystemAccentColorDark3",
	};

	private static readonly UIColorType[] ShadeColorTypes =
	{
		UIColorType.Accent,
		UIColorType.AccentLight1,
		UIColorType.AccentLight2,
		UIColorType.AccentLight3,
		UIColorType.AccentDark1,
		UIColorType.AccentDark2,
		UIColorType.AccentDark3,
	};

	// UWP-era accent brushes still referenced by some templates; they carry the base accent.
	private static readonly string[] LegacyAccentBrushKeys =
	{
		"SystemControlBackgroundAccentBrush",
		"SystemControlForegroundAccentBrush",
		"SystemControlHighlightAccentBrush",
		"SystemControlHighlightAltAccentBrush",
		"SystemControlHyperlinkTextBrush",
		"SystemColorControlAccentBrush",
	};

	/// <summary>
	/// A brush's values: <see cref="FluentAccentLayer"/> writes them into its own stable
	/// <see cref="SolidColorBrush"/> per key, so building the resources allocates no brush.
	/// </summary>
	internal readonly record struct BrushSpec(Color Color, double Opacity);

	/// <summary>
	/// An accent and its Fluent shade ramp. Shades are relative to the accent's tone: the dark shades
	/// sit 3/4, 1/2 and 1/4 of the way to black (so they stay darker than any accent), Light2 at the
	/// dark-theme Primary tone, Light1 between the accent and it, Light3 between it and white.
	/// </summary>
	internal readonly record struct AccentShades(Color Accent, Color Light1, Color Light2, Color Light3, Color Dark1, Color Dark2, Color Dark3)
	{
		/// <summary>
		/// The shades of a seed, generated like the light <c>PrimaryColor</c>: Fidelity keeps the
		/// (opaque) seed verbatim, TonalSpot takes tone 40 of the chroma-boosted palette.
		/// </summary>
		internal static AccentShades FromSeed(Color seed, SeedColorMode mode)
		{
			var hct = HctColor.FromArgb(SeedColorPaletteGenerator.ColorToArgb(seed));
			var palette = SeedColorPaletteGenerator.CreatePrimaryPalette(hct, mode);

			return mode == SeedColorMode.TonalSpot
				? From(ToneColor(palette, AccentTone), AccentTone, palette)
				: From(Color.FromArgb(0xFF, seed.R, seed.G, seed.B), hct.Tone, palette);
		}

		/// <summary>The shades of a verbatim accent (a <c>PrimaryColor</c> override): its own chroma and tone.</summary>
		internal static AccentShades FromBasis(Color basis)
		{
			var hct = HctColor.FromArgb(SeedColorPaletteGenerator.ColorToArgb(basis));
			return From(basis, hct.Tone, SeedColorPaletteGenerator.CreatePrimaryPalette(hct, SeedColorMode.Fidelity));
		}

		private static AccentShades From(Color accent, double accentTone, TonalPalette palette)
			=> new(
				accent,
				Light1: ToneColor(palette, (accentTone + DarkThemePrimaryTone) / 2),
				Light2: ToneColor(palette, DarkThemePrimaryTone),
				Light3: ToneColor(palette, (DarkThemePrimaryTone + 100) / 2),
				Dark1: ToneColor(palette, accentTone * 0.75),
				Dark2: ToneColor(palette, accentTone * 0.5),
				Dark3: ToneColor(palette, accentTone * 0.25));
	}

	/// <summary>The platform accent of each appearance: an app can redefine the shades per theme.</summary>
	internal readonly record struct PlatformAccent(AccentShades Light, AccentShades Dark)
	{
		internal AccentShades For(bool isLight) => isLight ? Light : Dark;
	}

	/// <summary>
	/// The platform accent, read where FluentTheme's own resources cannot shadow it: the app's
	/// <c>XamlControlsResources</c>, else the framework's shades (Uno's system resources, which the controls
	/// resolve when no <c>XamlControlsResources</c> is in scope; their base accent differs from
	/// <see cref="UISettings"/>'), else <see cref="UISettings"/> (the source of the system accent on WinUI,
	/// where the shades are framework resources); then the shades the application resources redefine, the
	/// standard WinUI accent customization, resolved per appearance as the built-in controls resolve them
	/// (see <see cref="ApplyShades"/>). <c>null</c> when unavailable.
	/// </summary>
	internal static PlatformAccent? GetPlatformAccent()
	{
		var light = new Color[ShadeKeys.Length];
		var appResources = Application.Current?.Resources;
		if (!(FindXamlControlsResources(appResources) is { } xcr && TryReadShades(xcr, light)) && !TryReadFrameworkShades(light) && !TryReadSystemShades(light))
		{
			return null;
		}

		var dark = (Color[])light.Clone();
		if (appResources is { })
		{
			ApplyAppShades(appResources, light, dark);
		}
		return new PlatformAccent(ToShades(light), ToShades(dark));
	}

	private static AccentShades ToShades(Color[] colors)
		=> new(colors[0], colors[1], colors[2], colors[3], colors[4], colors[5], colors[6]);

	// An empty dictionary resolves only the framework's own resources: the app's cannot shadow them.
	private static bool TryReadFrameworkShades(Color[] colors)
#if HAS_UNO
		=> TryReadShades(new ResourceDictionary(), colors);
#else
		=> false;
#endif

	private static bool TryReadSystemShades(Color[] colors)
	{
		try
		{
			var settings = new UISettings();
			for (var i = 0; i < ShadeColorTypes.Length; i++)
			{
				colors[i] = settings.GetColorValue(ShadeColorTypes[i]);
			}
			return true;
		}
		catch (Exception e)
		{
			FluentDiagnostics.LogWarning("FluentTheme could not read the platform accent.", e);
			return false;
		}
	}

	private static void ApplyAppShades(ResourceDictionary appResources, Color[] light, Color[] dark)
	{
		try
		{
			ApplyShades(appResources, light, dark);
		}
		catch (Exception e)
		{
			// WinUI can fail to read a dictionary: keep the platform shades.
			FluentDiagnostics.LogWarning("FluentTheme could not read the application's accent colors.", e);
		}
	}

	/// <summary>
	/// Overwrites the shades <paramref name="dictionary"/> defines, in Uno's lookup precedence, lowest first
	/// so a later write wins: its theme dictionary (per appearance), its merged dictionaries in order (the last
	/// merged wins), then its own entries. Themes (FluentTheme included) and <c>XamlControlsResources</c> are
	/// skipped: they drive the accent or are its source, not a customization of it.
	/// </summary>
	/// <remarks>Read key by key: enumerating a dictionary materializes every lazy resource in it.</remarks>
	private static void ApplyShades(ResourceDictionary dictionary, Color[] light, Color[] dark)
	{
		if (dictionary is BaseTheme or XamlControlsResources)
		{
			return;
		}

		if (FindThemeDictionary(dictionary, "Light") is { } lightBranch)
		{
			ApplyShades(lightBranch, light, light);
		}
		if (FindThemeDictionary(dictionary, "Dark") is { } darkBranch)
		{
			ApplyShades(darkBranch, dark, dark);
		}

		foreach (var merged in dictionary.MergedDictionaries)
		{
			ApplyShades(merged, light, dark);
		}

		// The lookup also finds merged and theme entries: only a key the dictionary holds itself is applied
		// here. Its own keys are listed once, and only when it resolves a shade at all.
		ICollection<object>? ownKeys = null;
		for (var i = 0; i < ShadeKeys.Length; i++)
		{
			if (TryGetLocalValue(dictionary, ShadeKeys[i], out var value)
				&& value is Color color
				&& (ownKeys ??= dictionary.Keys).Contains(ShadeKeys[i]))
			{
				light[i] = color;
				dark[i] = color;
			}
		}
	}

	/// <summary>The theme dictionary an appearance resolves in <paramref name="dictionary"/>: its own key, else <c>Default</c>.</summary>
	private static ResourceDictionary? FindThemeDictionary(ResourceDictionary dictionary, string appearance)
		=> dictionary.ThemeDictionaries.TryGetValue(appearance, out var branch) || dictionary.ThemeDictionaries.TryGetValue("Default", out branch)
			? branch as ResourceDictionary
			: null;

	private static bool TryGetLocalValue(ResourceDictionary dictionary, string key, out object? value)
#if HAS_UNO
		// Without the system fallback, which would answer for every dictionary.
		=> dictionary.TryGetValue(key, out value, shouldCheckSystem: false);
#else
		=> dictionary.TryGetValue(key, out value);
#endif

	/// <summary>
	/// The accent resources of one appearance, driven by the effective primary in the theme's color
	/// precedence (<paramref name="layers"/>, from <c>BaseTheme.ColorLayers</c>): walking down from the top,
	/// an override's <c>PrimaryBrush</c> (solid) or <c>PrimaryColor</c> is the accent verbatim, and the seed
	/// layer, once reached, drives it through <paramref name="seedShades"/>; palettes below never do (the
	/// platform accent stands). <c>OnPrimaryBrush</c> / <c>OnPrimaryColor</c> become the on-accent text the
	/// same way. Keys any override declares are left out, whether or not it drives the accent, so an
	/// explicit consumer value always wins.
	/// </summary>
	/// <param name="platformAccent">
	/// The platform accent (<see cref="GetPlatformAccent"/>), read and written only when nothing drives the
	/// accent, under the shades an override declares: built-in controls then hold the layer's own brushes from
	/// the start, so they follow the first seed or override too. <c>null</c> when unavailable, leaving the
	/// platform's own resources.
	/// </param>
	/// <returns>Colors and <see cref="BrushSpec"/>s, by key.</returns>
	internal static Dictionary<string, object> Build(bool isLight, IReadOnlyList<ColorLayer> layers, AccentShades? seedShades, Lazy<PlatformAccent?> platformAccent)
	{
		// Read through the semantic resolver, for the requested appearance only: the platform defines the
		// accent keys too. Resolved once per override: every key below is looked up in these snapshots.
		var appearance = isLight ? "Light" : "Dark";
		var declared = new List<Dictionary<string, object>>(2);
		var drivers = 0; // the leading entries of declared, above the seed
		var seeded = false;
		for (var i = layers.Count - 1; i >= 0; i--)
		{
			switch (layers[i].Kind)
			{
				case ColorLayerKind.ConsumerOverride:
				case ColorLayerKind.ConstructorOverride:
					declared.Add(ThemeResourceResolver.ResolveAll(layers[i].Dictionary, appearance));
					if (!seeded)
					{
						drivers++;
					}
					break;
				case ColorLayerKind.Seed:
					seeded = true;
					break;
			}
		}

		object? Find(string key)
		{
			for (var i = 0; i < drivers; i++)
			{
				if (declared[i].TryGetValue(key, out var value))
				{
					return value;
				}
			}
			return null;
		}

		var primaryBrush = Find("PrimaryBrush") as SolidColorBrush;
		var basis = primaryBrush?.Color ?? Find(SemanticColorKeys.Primary) as Color?;

		var onPrimary = Find("OnPrimaryBrush") is SolidColorBrush onPrimaryBrush
			? new BrushSpec(onPrimaryBrush.Color, onPrimaryBrush.Opacity)
			: Find(SemanticColorKeys.OnPrimary) is Color onPrimaryColor ? new BrushSpec(onPrimaryColor, 1) : (BrushSpec?)null;

		var shades = basis is { } b ? AccentShades.FromBasis(b) : seeded ? seedShades : null;

		var entries = new Dictionary<string, object>(StringComparer.Ordinal);
		if (shades is { } accent)
		{
			// A PrimaryColor override is the color the consumer sees on the fill; a seed follows
			// Fluent's own usage (light fill Dark1, dark fill Light2).
			var fill = basis is { } ? accent.Accent : isLight ? accent.Dark1 : accent.Light2;
			WriteAccent(entries, accent, isLight, fill, primaryBrush?.Opacity ?? 1, PickOnAccentText(fill));
		}
		else if (platformAccent.Value is { } platform)
		{
			// Shades an override declares customize the platform accent, as they would XamlControlsResources':
			// the fills and accent text follow them.
			WritePlatformAccent(entries, WithDeclaredShades(platform.For(isLight), declared), isLight);
		}

		if (onPrimary is { } onAccent)
		{
			WriteColorAndBrush(entries, "TextOnAccentFillColorPrimary", onAccent.Color, onAccent.Opacity);
			WriteColorAndBrush(entries, "TextOnAccentFillColorSecondary", onAccent.Color, onAccent.Opacity);
		}

		foreach (var layer in declared)
		{
			foreach (var key in layer.Keys)
			{
				entries.Remove(key);
			}
		}
		return entries;
	}

	/// <summary>
	/// The platform's own accent resources of one appearance, to restore built-in controls holding a
	/// brush the layer no longer generates.
	/// </summary>
	internal static Dictionary<string, object> BuildPlatform(PlatformAccent accent, bool isLight)
	{
		var entries = new Dictionary<string, object>(StringComparer.Ordinal);
		WritePlatformAccent(entries, accent.For(isLight), isLight);
		return entries;
	}

	/// <summary><paramref name="shades"/>, with each shade the highest override in <paramref name="declared"/> declares.</summary>
	private static AccentShades WithDeclaredShades(AccentShades shades, List<Dictionary<string, object>> declared)
		=> declared.Count == 0
			? shades
			: new(
				DeclaredShade(declared, "SystemAccentColor", shades.Accent),
				DeclaredShade(declared, "SystemAccentColorLight1", shades.Light1),
				DeclaredShade(declared, "SystemAccentColorLight2", shades.Light2),
				DeclaredShade(declared, "SystemAccentColorLight3", shades.Light3),
				DeclaredShade(declared, "SystemAccentColorDark1", shades.Dark1),
				DeclaredShade(declared, "SystemAccentColorDark2", shades.Dark2),
				DeclaredShade(declared, "SystemAccentColorDark3", shades.Dark3));

	private static Color DeclaredShade(List<Dictionary<string, object>> declared, string key, Color platform)
	{
		foreach (var layer in declared)
		{
			if (layer.TryGetValue(key, out var value) && value is Color color)
			{
				return color;
			}
		}
		return platform;
	}

	/// <summary>The platform's own accent structure (XamlControlsResources'), over <paramref name="shades"/>.</summary>
	private static void WritePlatformAccent(Dictionary<string, object> entries, AccentShades shades, bool isLight)
		// The stock on-accent text is white in the light theme, black in the dark.
		=> WriteAccent(entries, shades, isLight, isLight ? shades.Dark1 : shades.Light2, 1, isLight ? (White, WhiteSecondary) : (Black, BlackSecondary));

	/// <summary>
	/// The on-accent text family (white or black, with Fluent's secondary opacity) that contrasts best
	/// with <paramref name="fill"/>: the stock family assumes a mid-tone accent.
	/// </summary>
	internal static (Color Primary, Color Secondary) PickOnAccentText(Color fill)
	{
		var fillArgb = SeedColorPaletteGenerator.ColorToArgb(fill);
		return ColorMath.ContrastRatio(fillArgb, SeedColorPaletteGenerator.ColorToArgb(White)) >= ColorMath.ContrastRatio(fillArgb, SeedColorPaletteGenerator.ColorToArgb(Black))
			? (White, WhiteSecondary)
			: (Black, BlackSecondary);
	}

	private static void WriteAccent(Dictionary<string, object> entries, AccentShades shades, bool isLight, Color fill, double fillOpacity, (Color Primary, Color Secondary) onAccent)
	{
		entries["SystemAccentColor"] = shades.Accent;
		entries["SystemAccentColorLight1"] = shades.Light1;
		entries["SystemAccentColorLight2"] = shades.Light2;
		entries["SystemAccentColorLight3"] = shades.Light3;
		entries["SystemAccentColorDark1"] = shades.Dark1;
		entries["SystemAccentColorDark2"] = shades.Dark2;
		entries["SystemAccentColorDark3"] = shades.Dark3;

		foreach (var key in LegacyAccentBrushKeys)
		{
			entries[key] = new BrushSpec(shades.Accent, 1);
		}

		// Secondary / Tertiary fills are the same color at 90% / 80% brush opacity, as in Fluent.
		WriteColorAndBrush(entries, "AccentFillColorDefault", fill, fillOpacity);
		WriteColorAndBrush(entries, "AccentFillColorSecondary", fill, fillOpacity * 0.9);
		WriteColorAndBrush(entries, "AccentFillColorTertiary", fill, fillOpacity * 0.8);
		WriteColorAndBrush(entries, "AccentFillColorSelectedTextBackground", shades.Accent, 1);

		// Fluent's accent text: light theme Dark2 / Dark3 / Dark1, dark theme Light3 / Light3 / Light2.
		WriteColorAndBrush(entries, "AccentTextFillColorPrimary", isLight ? shades.Dark2 : shades.Light3, 1);
		WriteColorAndBrush(entries, "AccentTextFillColorSecondary", isLight ? shades.Dark3 : shades.Light3, 1);
		WriteColorAndBrush(entries, "AccentTextFillColorTertiary", isLight ? shades.Dark1 : shades.Light2, 1);

		WriteColorAndBrush(entries, "TextOnAccentFillColorPrimary", onAccent.Primary, 1);
		WriteColorAndBrush(entries, "TextOnAccentFillColorSecondary", onAccent.Secondary, 1);
	}

	private static void WriteColorAndBrush(Dictionary<string, object> entries, string colorKey, Color color, double opacity)
	{
		entries[colorKey] = color;
		entries[colorKey + "Brush"] = new BrushSpec(color, opacity);
	}

	private static bool TryReadShades(ResourceDictionary resources, Color[] colors)
	{
		for (var i = 0; i < ShadeKeys.Length; i++)
		{
			if (!resources.TryGetValue(ShadeKeys[i], out var value) || value is not Color color)
			{
				return false;
			}
			colors[i] = color;
		}
		return true;
	}

	private static XamlControlsResources? FindXamlControlsResources(ResourceDictionary? dictionary)
	{
		if (dictionary is null)
		{
			return null;
		}

		if (dictionary is XamlControlsResources xcr)
		{
			return xcr;
		}

		foreach (var merged in dictionary.MergedDictionaries)
		{
			if (FindXamlControlsResources(merged) is { } found)
			{
				return found;
			}
		}

		return null;
	}

	// Relative shades land on fractional tones; the palette is integer-toned.
	private static Color ToneColor(TonalPalette palette, double tone)
		=> SeedColorPaletteGenerator.ArgbToColor(palette.GetArgb((int)Math.Round(Math.Clamp(tone, 0, 100))));
}

using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Uno.Material;
using Uno.Themes;
using Uno.Themes.ColorGeneration.Hct;
using Uno.UI.RuntimeTests;
using Windows.UI;

namespace Uno.Themes.Samples.RuntimeTests;

/// <summary>
/// Verifies that a default MaterialTheme (no seed configured) resolves the
/// default Material palette from SharedColorPalette.xaml, and that seed
/// generation only activates when a PrimarySeed is explicitly set.
/// This guards against regressions where an implicit default seed (or a
/// change to the generation algorithm) silently shifts the default colors
/// of every Material app — see unoplatform/uno.toolkit.ui#1606.
/// </summary>
[TestClass]
public class Given_DefaultPalette
{
	// Default Material primaries from SharedColorPalette.xaml.
	private static readonly Color DefaultPrimaryLight = Color.FromArgb(0xFF, 0x59, 0x46, 0xD2);
	private static readonly Color DefaultPrimaryDark = Color.FromArgb(0xFF, 0xC7, 0xBF, 0xFF);

	[TestMethod]
	[RunsOnUIThread]
	public void When_NoSeedConfigured_Then_PrimaryColorIsDefaultPalette()
	{
		var theme = MaterialThemeVersion.Create();

		var container = new Grid();
		container.Resources.MergedDictionaries.Add(theme);

		Assert.IsTrue(
			container.Resources.TryGetValue("PrimaryColor", out var colorVal),
			"PrimaryColor should be resolvable from the theme");

		// The ambient theme (Light/Dark) at test time is host-dependent, so
		// accept either default tone; a seed-generated tone matches neither.
		var color = (Color)colorVal;
		Assert.IsTrue(
			color == DefaultPrimaryLight || color == DefaultPrimaryDark,
			$"A default MaterialTheme must resolve the default Material primary " +
			$"(#{DefaultPrimaryLight} or #{DefaultPrimaryDark}), but got #{color} — " +
			"a seed-generated tone must not apply without an explicit PrimarySeed.");
	}

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_NoSeedConfigured_Then_ButtonUsesDefaultPalette()
	{
		var theme = MaterialThemeVersion.Create();

		var container = new Grid();
		container.Resources.MergedDictionaries.Add(theme);

		var style = container.Resources["FilledButtonStyle"] as Style;
		Assert.IsNotNull(style, "FilledButtonStyle should resolve from theme");

		var button = new Button { Content = "Test", Style = style };
		container.Children.Add(button);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(button);
		await UnitTestsUIContentHelper.WaitForIdle();

		// Theme brushes only re-materialize when the root element's theme
		// changes — setting RequestedTheme on the container subtree is not
		// enough — so drive the XamlRoot content like an app theme switch.
		var root = container.XamlRoot?.Content as FrameworkElement;
		Assert.IsNotNull(root, "The loaded container should expose the XamlRoot content");
		var initialTheme = root.RequestedTheme;
		try
		{
			foreach (var (elementTheme, expected) in new[]
			{
				(ElementTheme.Light, DefaultPrimaryLight),
				(ElementTheme.Dark, DefaultPrimaryDark),
			})
			{
				root.RequestedTheme = elementTheme;
				await UnitTestsUIContentHelper.WaitForIdle();

				var bg = button.Background as SolidColorBrush;
				Assert.IsNotNull(bg, "Button should have a SolidColorBrush Background");

				Assert.AreEqual(expected, bg.Color,
					$"[{elementTheme}] Expected the default Material primary #{expected} but got #{bg.Color}. " +
					"A default MaterialTheme must not use seed-generated colors.");
			}
		}
		finally
		{
			root.RequestedTheme = initialTheme;
			await UnitTestsUIContentHelper.WaitForIdle();
		}
	}

	[TestMethod]
	[RunsOnUIThread]
	public void When_PrimarySeedExplicitlySet_Then_GenerationActivates()
	{
		// A seed far from the default palette guarantees the generated tones
		// differ from the default primaries. The exact generated value is
		// intentionally not pinned so the algorithm can evolve.
		var seed = Color.FromArgb(0xFF, 0xFF, 0x00, 0x00);
		var theme = MaterialThemeVersion.Create();
		theme.Colors = new ThemeColors { PrimarySeed = seed };

		var container = new Grid();
		container.Resources.MergedDictionaries.Add(theme);

		Assert.IsTrue(
			container.Resources.TryGetValue("PrimaryColor", out var colorVal),
			"PrimaryColor should be resolvable from the theme");

		var color = (Color)colorVal;
		Assert.IsTrue(
			color != DefaultPrimaryLight && color != DefaultPrimaryDark,
			"Setting an explicit PrimarySeed should activate palette generation " +
			$"and replace the default Material primaries, but got #{color}.");
	}

	[TestMethod]
	[RunsOnUIThread]
	public void When_NoSeedConfigured_Then_SurfaceContainersAndFixedRolesFollowM3()
	{
		var theme = MaterialThemeVersion.Create();

		// Light containers darken toward OnSurface, Dark ones lighten; Dim and Bright bracket them.
		foreach (var (themeKey, direction) in new[] { ("Light", -1), ("Default", 1) })
		{
			double Tone(string key) => HctColor.FromArgb(ToArgb(GetThemeColor(theme, themeKey, key))).Tone;

			for (int i = 1; i < SurfaceContainerLadder.Length; i++)
			{
				Assert.IsTrue(direction * (Tone(SurfaceContainerLadder[i]) - Tone(SurfaceContainerLadder[i - 1])) > 0,
					$"{themeKey}: {SurfaceContainerLadder[i]} should step further from Surface than {SurfaceContainerLadder[i - 1]}.");
			}

			Assert.IsTrue(Tone("SurfaceDimColor") < Tone("SurfaceBrightColor"), $"{themeKey}: SurfaceDim should be darker than SurfaceBright.");
		}

		foreach (var role in new[] { "Primary", "Secondary", "Tertiary" })
		{
			foreach (var key in new[] { $"{role}FixedColor", $"{role}FixedDimColor", $"On{role}FixedColor", $"On{role}FixedVariantColor" })
			{
				Assert.AreEqual(GetThemeColor(theme, "Light", key), GetThemeColor(theme, "Default", key),
					$"{key} is a fixed role and must not change with the theme.");
			}
		}
	}

	/// <summary>M3's surface containers, ordered from the one nearest <c>Surface</c> to the one nearest <c>OnSurface</c>.</summary>
	private static readonly string[] SurfaceContainerLadder =
	{
		"SurfaceContainerLowestColor", "SurfaceContainerLowColor", "SurfaceContainerColor",
		"SurfaceContainerHighColor", "SurfaceContainerHighestColor",
	};

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(false)]
	[DataRow(true)]
	public void When_ExpressiveTheme_Then_PageAndSurfaceSitBetweenTheLowestAndLowContainers(bool seeded)
	{
		// M3 puts the page background and Surface at one tone (98 / 6), between SurfaceContainerLowest and
		// SurfaceContainerLow, so every container steps away from them in both themes.
		var theme = new MaterialExpressiveTheme();
		if (seeded)
		{
			theme.Colors = new ThemeColors { PrimarySeed = Color.FromArgb(0xFF, 0x00, 0x64, 0x95) };
		}

		foreach (var (themeKey, direction) in new[] { ("Light", -1), ("Default", 1) })
		{
			var ladder = new[] { SurfaceContainerLadder[0], "BackgroundColor" }.Concat(SurfaceContainerLadder.Skip(1)).ToArray();
			for (int i = 1; i < ladder.Length; i++)
			{
				var step = direction * (Tone(theme, themeKey, ladder[i]) - Tone(theme, themeKey, ladder[i - 1]));
				Assert.IsTrue(step > 0, $"{themeKey}{(seeded ? " (seeded)" : "")}: {ladder[i]} should step further from the page than {ladder[i - 1]}.");
			}

			Assert.AreEqual(GetThemeColor(theme, themeKey, "BackgroundColor"), GetThemeColor(theme, themeKey, "SurfaceColor"),
				$"{themeKey}{(seeded ? " (seeded)" : "")}: Surface should share the page background's tone.");
		}

		Assert.AreEqual(30, Tone(theme, "Light", "OnSurfaceVariantColor"), 1.0,
			"Light OnSurfaceVariant is M3's neutral variant 30, which clears WCAG AA for text on Surface.");
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(false)]
	[DataRow(true)]
	public void When_MaterialTheme_Then_BackgroundAndSurfaceKeepTheirV2Tones(bool seeded)
	{
		var theme = new MaterialTheme();
		if (seeded)
		{
			theme.Colors = new ThemeColors { PrimarySeed = Color.FromArgb(0xFF, 0x00, 0x64, 0x95) };
		}

		Assert.AreEqual(seeded ? 99 : 98.8, Tone(theme, "Light", "BackgroundColor"), 1.0, "v2 light background");
		Assert.AreEqual(10, Tone(theme, "Default", "BackgroundColor"), 1.0, "v2 dark background");
		Assert.AreEqual(seeded ? 99 : 100, Tone(theme, "Light", "SurfaceColor"), 1.0, "v2 light surface");
		Assert.AreEqual(seeded ? 20 : 19, Tone(theme, "Default", "SurfaceColor"), 1.0, "v2 dark surface");
	}

	private static double Tone(ResourceDictionary theme, string themeKey, string colorKey)
		=> HctColor.FromArgb(ToArgb(GetThemeColor(theme, themeKey, colorKey))).Tone;

	private static int ToArgb(Color color) => (color.A << 24) | (color.R << 16) | (color.G << 8) | color.B;

	/// <summary>
	/// Reads one color for an explicit theme. The indexer resolves theme dictionaries against the
	/// <em>application</em> theme, so walk the merge tree instead; the last match is the
	/// highest-precedence color layer.
	/// </summary>
	private static Color GetThemeColor(ResourceDictionary theme, string themeKey, string colorKey)
	{
		object found = null;
		Visit(theme);

		Assert.IsNotNull(found, $"{colorKey} was not found in the '{themeKey}' theme dictionary");
		return (Color)found;

		void Visit(ResourceDictionary dictionary)
		{
			if (dictionary.ThemeDictionaries.TryGetValue(themeKey, out var themed)
				&& themed is ResourceDictionary themedDictionary
				&& themedDictionary.TryGetValue(colorKey, out var value))
			{
				found = value;
			}

			foreach (var merged in dictionary.MergedDictionaries)
			{
				Visit(merged);
			}
		}
	}
}

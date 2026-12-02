using Microsoft.VisualStudio.TestTools.UnitTesting;
using Uno.Fluent;
using Uno.Themes.ColorGeneration;
using Uno.Themes.ColorGeneration.Hct;
using Uno.UI.RuntimeTests;
using Windows.UI;

namespace Uno.Themes.Samples.RuntimeTests;

/// <summary>
/// The color-precedence contract of <c>Given_ColorOverridePrecedence</c> (SimpleSampleApp) for the
/// code-built Fluent palette (specs/05-fluent-theme §6.1): base palette &lt; seed &lt; consumer override.
/// </summary>
[TestClass]
public class Given_FluentColorOverridePrecedence
{
	// A distinctive blue that is clearly not from any default palette.
	private static readonly Color OverrideBlue = Color.FromArgb(0xFF, 0x21, 0x96, 0xF3);

	// The seed purple used for generation — should NOT appear when overridden.
	private static readonly Color SeedPurple = Color.FromArgb(0xFF, 0x59, 0x46, 0xD2);

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(false)]
	[DataRow(true)]
	public void When_ColorOverridesAreNested_SharedBrushesPreserveBothAppearances(bool nestedInsideAppearance)
	{
		var overrides = new ResourceDictionary();
		var earlier = new ResourceDictionary { ["PrimaryColor"] = Microsoft.UI.Colors.Yellow };
		var child = new ResourceDictionary();
		var light = new ResourceDictionary { ["PrimaryColor"] = Microsoft.UI.Colors.Red, ["HoverOpacity"] = 0.21 };
		var dark = new ResourceDictionary { ["PrimaryColor"] = Microsoft.UI.Colors.Blue, ["HoverOpacity"] = 0.67 };
		if (nestedInsideAppearance)
		{
			var lightWrapper = new ResourceDictionary();
			lightWrapper.MergedDictionaries.Add(light);
			var darkWrapper = new ResourceDictionary();
			darkWrapper.MergedDictionaries.Add(dark);
			child.ThemeDictionaries["Light"] = lightWrapper;
			child.ThemeDictionaries["Default"] = darkWrapper;
		}
		else
		{
			child.ThemeDictionaries["Light"] = light;
			child.ThemeDictionaries["Default"] = dark;
		}
		overrides.MergedDictionaries.Add(earlier);
		overrides.MergedDictionaries.Add(child);
		var theme = new FluentTheme();
		theme.Colors = new ThemeColors { PrimarySeed = SeedPurple, OverrideDictionary = overrides };
		AssertBranchBrush(theme, "Light", "PrimaryBrush", Microsoft.UI.Colors.Red, 1);
		AssertBranchBrush(theme, "Default", "PrimaryBrush", Microsoft.UI.Colors.Blue, 1);
		AssertBranchBrush(theme, "Light", "PrimaryHoverBrush", Microsoft.UI.Colors.Red, 0.21);
		AssertBranchBrush(theme, "Default", "PrimaryHoverBrush", Microsoft.UI.Colors.Blue, 0.67);

		// An own value outranks merged children in normal XAML resolution.
		overrides["PrimaryColor"] = Microsoft.UI.Colors.Green;
		theme.DefaultSpacing = 6;
		AssertBranchBrush(theme, "Light", "PrimaryBrush", Microsoft.UI.Colors.Green, 1);
		AssertBranchBrush(theme, "Default", "PrimaryBrush", Microsoft.UI.Colors.Green, 1);
	}

	[TestMethod]
	[RunsOnUIThread]
	public void When_FluentThemeSeedSet_Then_SeedWinsOverFluentPalette()
	{
		var seeded = new FluentTheme();
		seeded.Colors = new ThemeColors { PrimarySeed = SeedPurple };
		var seededContainer = new Grid();
		seededContainer.Resources.MergedDictionaries.Add(seeded);

		var unseededContainer = new Grid();
		unseededContainer.Resources.MergedDictionaries.Add(new FluentTheme());

		Assert.IsTrue(
			seededContainer.Resources.TryGetValue("PrimaryColor", out var seededValue) && seededValue is Color,
			"PrimaryColor should resolve from the seeded FluentTheme");
		Assert.IsTrue(
			unseededContainer.Resources.TryGetValue("PrimaryColor", out var unseededValue) && unseededValue is Color,
			"PrimaryColor should resolve from the unseeded FluentTheme");

		Assert.AreNotEqual((Color)unseededValue, (Color)seededValue,
			"a seed must take precedence over the code-built Fluent palette");

		// Fluent shares the seed pipeline of the other themes (the default SeedColorMode, Fidelity, no default
		// seed): the same contract Given_SeedColorPalette pins for SimpleTheme. Light PrimaryColor is the seed
		// verbatim; dark PrimaryColor is tone 80 of the seed's own tonal palette (its hue and chroma).
		var seedHct = HctColor.FromArgb((SeedPurple.A << 24) | (SeedPurple.R << 16) | (SeedPurple.G << 8) | SeedPurple.B);
		var expectedDark = ToColor(new TonalPalette(seedHct.Hue, seedHct.Chroma).GetArgb(80));
		Assert.AreEqual(SeedPurple, FindOwnBranchValue(seeded, "Light", "PrimaryColor"),
			"the seeded light PrimaryColor must be the seed verbatim, as under SimpleTheme");
		Assert.AreEqual(expectedDark, FindOwnBranchValue(seeded, "Default", "PrimaryColor"),
			"the seeded dark PrimaryColor must be tone 80 of the seed's palette, as under SimpleTheme");

		var isDark = Application.Current.RequestedTheme == ApplicationTheme.Dark;
		Assert.AreEqual(isDark ? expectedDark : SeedPurple, (Color)seededValue,
			"the resolved PrimaryColor must be the seeded value of the app's theme branch");
	}

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_FluentThemeSeedAndOverrideBothSet_Then_OverrideWins()
	{
		var overrideDict = CreateColorAndBrushOverride("PrimaryColor", "PrimaryBrush", OverrideBlue);

		var theme = new FluentTheme();
		theme.Colors = new ThemeColors
		{
			PrimarySeed = SeedPurple,
			OverrideDictionary = overrideDict,
		};

		var container = new Grid();
		container.Resources.MergedDictionaries.Add(theme);

		var style = Assert.IsInstanceOfType<Style>(container.Resources["FilledButtonStyle"], "FilledButtonStyle should resolve from FluentTheme");

		Assert.IsTrue(
			container.Resources.TryGetValue("PrimaryColor", out var colorValue) && colorValue is Color,
			"PrimaryColor should resolve from FluentTheme");
		Assert.AreEqual(OverrideBlue, (Color)colorValue,
			"the consumer override must win over both the seed palette and the Fluent palette");

		Assert.IsTrue(
			container.Resources.TryGetValue("PrimaryBrush", out var brushValue) && brushValue is SolidColorBrush,
			"PrimaryBrush should resolve from FluentTheme");
		Assert.AreEqual(OverrideBlue, ((SolidColorBrush)brushValue).Color,
			"the overridden PrimaryBrush must carry the override color");

		var button = new Button { Content = "Test", Style = style };
		container.Children.Add(button);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(button);
		await UnitTestsUIContentHelper.WaitForIdle();

		Assert.IsTrue(button.IsLoaded, "the styled button should load under an overridden FluentTheme");
#if HAS_UNO // WinUI binds the built-in controls' accent aliases inside XamlControlsResources, so FluentTheme cannot recolor them there (spec 05 §9.2).
		// A PrimaryColor override is the accent fill, verbatim: the override wins over the seed on the control too.
		var fill = Assert.IsInstanceOfType<SolidColorBrush>(button.Background, "the accent button should have a solid fill");
		Assert.AreEqual(OverrideBlue, fill.Color, "the override must win over the seed on the accent button's fill");
#endif
	}

	/// <summary>
	/// Creates an override dictionary that sets both the Color resource AND
	/// the corresponding Brush, so the override flows through to rendered controls.
	/// </summary>
	private static ResourceDictionary CreateColorAndBrushOverride(string colorKey, string brushKey, Color overrideColor)
	{
		var overrideDict = new ResourceDictionary();
		foreach (var themeKey in new[] { "Light", "Default" })
		{
			var themed = new ResourceDictionary();
			themed[colorKey] = overrideColor;
			themed[brushKey] = new SolidColorBrush(overrideColor);
			overrideDict.ThemeDictionaries[themeKey] = themed;
		}
		return overrideDict;
	}

	private static Color ToColor(int argb) => Color.FromArgb(
		(byte)((argb >> 24) & 0xFF),
		(byte)((argb >> 16) & 0xFF),
		(byte)((argb >> 8) & 0xFF),
		(byte)(argb & 0xFF));

	private static void AssertBranchBrush(ResourceDictionary dictionary, string appearance, string key, Color color, double opacity)
	{
		var brush = FindOwnBranchValue(dictionary, appearance, key) as SolidColorBrush;
		Assert.IsNotNull(brush, $"[{appearance}] {key} must resolve from the theme's own dictionaries.");
		Assert.AreEqual(color, brush.Color, $"[{appearance}] {key}");
		Assert.AreEqual(opacity, brush.Opacity, 0.001, $"[{appearance}] {key} opacity");
	}

	/// <summary>
	/// The theme's OWN value in the <paramref name="appearance"/> branch, last merged dictionary first. A
	/// lookup through <c>TryGetValue</c> would resolve the ambient branch, and fall back to the system resources.
	/// </summary>
	private static object? FindOwnBranchValue(ResourceDictionary dictionary, string appearance, string key)
	{
		for (var i = dictionary.MergedDictionaries.Count - 1; i >= 0; i--)
		{
			if (FindOwnBranchValue(dictionary.MergedDictionaries[i], appearance, key) is { } merged)
			{
				return merged;
			}
		}
		if (dictionary.ThemeDictionaries.TryGetValue(appearance, out var value) && value is ResourceDictionary branch)
		{
			foreach (var entry in branch)
			{
				if (Equals(entry.Key, key))
				{
					return entry.Value;
				}
			}
		}
		return null;
	}
}

using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Uno.UI.RuntimeTests;
using Windows.UI;
using Windows.UI.ViewManagement;

namespace Uno.Themes.Samples.RuntimeTests;

/// <summary>
/// The <c>FluentTheme</c> declared in this head's App.xaml, after <c>XamlControlsResources</c>: the
/// consumer topology, where the other Fluent tests build a scoped <c>FluentTheme</c> in code.
/// </summary>
[TestClass]
public class Given_FluentAppTheme
{
	private static readonly Color SeedRed = Color.FromArgb(0xFF, 0xB0, 0x00, 0x20);

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_Started_AccentButtonUsesTheSystemAccent()
	{
		var isDark = Application.Current.RequestedTheme == ApplicationTheme.Dark;
		var expected = new UISettings().GetColorValue(isDark ? UIColorType.AccentLight2 : UIColorType.AccentDark1);

		Assert.AreEqual(expected, await GetAccentButtonFill());
	}

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_AppThemeSeededThenCleared_AccentButtonFollowsAndRestores()
	{
		var colorsBefore = CaptureAppColors();
		var platformFill = await GetAccentButtonFill();
		try
		{
			SemanticThemeHelper.PrimarySeed = SeedRed;
			Assert.AreNotEqual(platformFill, await GetAccentButtonFill(), "the seed should recolor the accent button");
		}
		finally
		{
			colorsBefore.Restore();
		}

		Assert.AreEqual(platformFill, await GetAccentButtonFill(), "clearing the seed should restore the system accent");
	}

#if HAS_UNO // WinUI binds the built-in controls' accent aliases inside XamlControlsResources, so FluentTheme cannot recolor them there (spec 05 §9.2).
	[TestMethod]
	[RunsOnUIThread]
	public async Task When_AppThemeFlippedWithSeed_AccentButtonFollowsTheOtherBranch()
	{
		var colorsBefore = CaptureAppColors();
		var platform = await ShowAccentButton();

		// The app's light/dark toggle flips the window root's RequestedTheme (as the sample shell does):
		// the application theme itself is fixed at launch.
		var root = Assert.IsInstanceOfType<FrameworkElement>(platform.XamlRoot?.Content, "the test content should be in a window");
		var requestedBefore = root.RequestedTheme;
		var other = root.ActualTheme == ElementTheme.Dark ? ElementTheme.Light : ElementTheme.Dark;
		try
		{
			var platformFill = await GetFill(platform);
			root.RequestedTheme = other;
			var platformOtherFill = await GetFill(platform);
			Assert.AreNotEqual(platformFill, platformOtherFill, "sanity: flipping the root theme should re-theme the platform accent button");
			root.RequestedTheme = requestedBefore;

			// The button is created after the seed, so this guards the flip alone: an accent button already on
			// screen when the first app-level seed is set is When_FirstColorSetOnUnconfiguredAppTheme_...'s case.
			SemanticThemeHelper.PrimarySeed = SeedRed;
			var seeded = await ShowAccentButton();
			var seededFill = await GetFill(seeded);
			Assert.AreNotEqual(platformFill, seededFill, "the seed should recolor the accent button");
			Assert.AreEqual(AppThemeBrushColor(root.ActualTheme, "AccentFillColorDefaultBrush"), seededFill, "the accent button should use its branch's seeded fill");

			root.RequestedTheme = other;
			var seededOtherFill = await GetFill(seeded);
			Assert.AreNotEqual(platformOtherFill, seededOtherFill, "after the flip the accent button must keep the seed, not the platform accent");
			Assert.AreEqual(AppThemeBrushColor(other, "AccentFillColorDefaultBrush"), seededOtherFill, "after the flip the accent button must use the other branch's seeded fill");

			root.RequestedTheme = requestedBefore;
			Assert.AreEqual(seededFill, await GetFill(seeded), "flipping back should restore the seeded fill");
		}
		finally
		{
			root.RequestedTheme = requestedBefore;
			colorsBefore.Restore();
			UnitTestsUIContentHelper.Content = null;
		}
	}

	/// <summary>The first color setting of an App.xaml theme that has none.</summary>
	public enum FirstColor
	{
		Seed,
		OverrideDictionary,
		OverrideSource,
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(FirstColor.Seed, ElementTheme.Light)]
	[DataRow(FirstColor.Seed, ElementTheme.Dark)]
	[DataRow(FirstColor.OverrideDictionary, ElementTheme.Light)]
	[DataRow(FirstColor.OverrideDictionary, ElementTheme.Dark)]
	[DataRow(FirstColor.OverrideSource, ElementTheme.Light)]
	[DataRow(FirstColor.OverrideSource, ElementTheme.Dark)]
	public async Task When_FirstColorSetOnUnconfiguredAppTheme_TheAccentButtonOnScreenFollows(FirstColor first, ElementTheme appearance)
	{
		var theme = GetUnconfiguredAppTheme();
		var colorsBefore = CaptureAppColors();
		try
		{
			var button = await ShowAccentButton(appearance);
			var platformFill = await GetFill(button);
			var platformText = GetForeground(button);
			try
			{
				switch (first)
				{
					case FirstColor.Seed:
						SemanticThemeHelper.PrimarySeed = SeedRed;
						break;
					case FirstColor.OverrideDictionary:
						theme.Colors = new ThemeColors
						{
							OverrideDictionary = new ResourceDictionary { ["PrimaryColor"] = Microsoft.UI.Colors.Green, ["OnPrimaryColor"] = Microsoft.UI.Colors.Yellow },
						};
						break;
					case FirstColor.OverrideSource:
						theme.Colors = new ThemeColors { OverrideSource = "ms-appx:///RuntimeTests/FluentColorOverride.xaml" };
						break;
				}

				var themeFill = AppThemeBrushColor(appearance, "AccentFillColorDefaultBrush");
				Assert.AreNotEqual(platformFill, themeFill, "sanity: the first color should replace the platform accent fill");
				Assert.AreEqual(themeFill, await GetFill(button), "the accent button already on screen should follow the first color set on the app theme");
				Assert.AreEqual(AppThemeBrushColor(appearance, "TextOnAccentFillColorPrimaryBrush"), GetForeground(button),
					"its on-accent text should follow the first color too");

				if (first == FirstColor.OverrideDictionary)
				{
					Assert.AreEqual(Microsoft.UI.Colors.Green, themeFill, "an overridden PrimaryColor is the fill, verbatim");
					Assert.AreEqual(Microsoft.UI.Colors.Yellow, GetForeground(button), "an overridden OnPrimaryColor is the on-accent text");
				}
			}
			finally
			{
				colorsBefore.Restore();
			}

			Assert.AreEqual(platformFill, await GetFill(button), "clearing the first color should restore the platform accent on the same button");
			Assert.AreEqual(platformText, GetForeground(button), "and the platform on-accent text");
		}
		finally
		{
			UnitTestsUIContentHelper.Content = null;
		}
	}

	/// <summary>Where an app redefines the accent shades, the standard WinUI accent customization.</summary>
	public enum AppShades
	{
		MergedFlat,
		MergedPerTheme,
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(AppShades.MergedFlat, ElementTheme.Light)]
	[DataRow(AppShades.MergedFlat, ElementTheme.Dark)]
	[DataRow(AppShades.MergedPerTheme, ElementTheme.Light)]
	[DataRow(AppShades.MergedPerTheme, ElementTheme.Dark)]
	public async Task When_AppRedefinesTheAccentShadesOverUnconfiguredAppTheme_TheAccentButtonFollowsThem(AppShades shape, ElementTheme appearance)
	{
		var theme = GetUnconfiguredAppTheme();
		var shades = shape == AppShades.MergedFlat
			? CreateAccentShades(AppAccent)
			: new ResourceDictionary { ThemeDictionaries = { ["Light"] = CreateAccentShades(AppAccent), ["Dark"] = CreateAccentShades(AppAccent) } };
		var appDictionaries = Application.Current.Resources.MergedDictionaries;
		appDictionaries.Add(shades);
		try
		{
			// The theme reads the app's shades after the App.xaml resources are parsed: stand in for that read.
			await RaiseSystemAccentChanged();

			var button = await ShowAccentButton(appearance);
			Assert.AreEqual(AppAccent, await GetFill(button), "the accent button should follow the accent shades the app redefines");
			Assert.AreEqual(AppAccent, (Color)theme["PrimaryColor"], "the semantic palette should follow them too");
		}
		finally
		{
			appDictionaries.Remove(shades);
			await RaiseSystemAccentChanged();
			UnitTestsUIContentHelper.Content = null;
		}
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(ElementTheme.Light)]
	[DataRow(ElementTheme.Dark)]
	public async Task When_AppRedefinesTheAccentShadesWhileTheAccentButtonIsOnScreen_ItFollowsThemInPlace(ElementTheme appearance)
	{
		// App.xaml builds the theme before parsing the app's own shades, and controls can load before the queued
		// re-read runs: the controls already holding the platform accent must follow that read.
		GetUnconfiguredAppTheme();
		var shades = CreateAccentShades(AppAccent);
		var appDictionaries = Application.Current.Resources.MergedDictionaries;
		try
		{
			var button = await ShowAccentButton(appearance);
			var platformFill = await GetFill(button);
			Assert.AreNotEqual(AppAccent, platformFill, "sanity: the button should start with the platform accent");

			appDictionaries.Add(shades);
			try
			{
				await RaiseSystemAccentChanged();
				Assert.AreEqual(AppAccent, await GetFill(button), "the accent button already on screen should follow the shades the app redefines");
			}
			finally
			{
				appDictionaries.Remove(shades);
				await RaiseSystemAccentChanged();
			}

			Assert.AreEqual(platformFill, await GetFill(button), "removing the app's shades should restore the platform accent on the same button");
		}
		finally
		{
			UnitTestsUIContentHelper.Content = null;
		}
	}

	/// <summary>
	/// Makes the App.xaml theme read the platform accent again, as it does once after the App.xaml resources are
	/// parsed and on every system accent change. Uno-coupled, like <c>Given_FluentThemeLifecycle</c>: Uno's
	/// internal static <c>UISettings.OnColorValuesChanged</c> raises <c>ColorValuesChanged</c>; switch to
	/// <c>FeatureConfiguration.AccentColor</c> once the pinned Uno.Sdk includes it.
	/// </summary>
	private static async Task RaiseSystemAccentChanged()
	{
		var notify = Assert.IsInstanceOfType<MethodInfo>(
			typeof(UISettings).GetMethod("OnColorValuesChanged", BindingFlags.NonPublic | BindingFlags.Static),
			"The Uno platform event seam must be available.");
		notify.Invoke(null, null);
		await UnitTestsUIContentHelper.WaitForIdle();
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(ElementTheme.Light)]
	[DataRow(ElementTheme.Dark)]
	public async Task When_UnconfiguredAppThemeOverridesOnlyTheAccentShades_TheAccentButtonFollowsThem(ElementTheme appearance)
	{
		var theme = GetUnconfiguredAppTheme();
		var colorsBefore = CaptureAppColors();
		try
		{
			theme.Colors = new ThemeColors { OverrideDictionary = CreateAccentShades(AppAccent) };
			var button = await ShowAccentButton(appearance);
			Assert.AreEqual(AppAccent, await GetFill(button), "the accent button should follow the accent shades the override declares");
		}
		finally
		{
			colorsBefore.Restore();
			UnitTestsUIContentHelper.Content = null;
		}
	}

	private static readonly Color AppAccent = Color.FromArgb(0xFF, 0x6B, 0x00, 0x8E);

	private static readonly string[] AccentShadeKeys =
	[
		"SystemAccentColor",
		"SystemAccentColorLight1",
		"SystemAccentColorLight2",
		"SystemAccentColorLight3",
		"SystemAccentColorDark1",
		"SystemAccentColorDark2",
		"SystemAccentColorDark3",
	];

	/// <summary>Every <c>SystemAccentColor*</c> shade set to <paramref name="color"/>.</summary>
	private static ResourceDictionary CreateAccentShades(Color color)
	{
		var shades = new ResourceDictionary();
		foreach (var key in AccentShadeKeys)
		{
			shades[key] = color;
		}
		return shades;
	}

	/// <summary>The App.xaml theme, asserted to start with no seed and no override.</summary>
	private static BaseTheme GetUnconfiguredAppTheme()
	{
		var theme = SemanticThemeHelper.GetTheme();
		Assert.IsNull(theme.Colors?.PrimarySeed, "sanity: the App.xaml theme should start without a seed");
		Assert.IsNull(theme.Colors?.OverrideDictionary, "sanity: the App.xaml theme should start without an override");
		Assert.IsNull(theme.Colors?.OverrideSource, "sanity: the App.xaml theme should start without an override source");
		return theme;
	}

	/// <summary>An accent button inside a host with <paramref name="appearance"/>, shown and loaded.</summary>
	private static async Task<Button> ShowAccentButton(ElementTheme appearance)
	{
		var button = new Button { Content = "accent", Style = (Style)Application.Current.Resources["AccentButtonStyle"] };
		UnitTestsUIContentHelper.Content = new Grid { RequestedTheme = appearance, Children = { button } };
		await UnitTestsUIContentHelper.WaitForLoaded(button);
		return button;
	}

	/// <summary>
	/// The color of the app theme's own <paramref name="key"/> brush for <paramref name="theme"/>, from its Light or
	/// Default (dark) branch.
	/// </summary>
	private static Color AppThemeBrushColor(ElementTheme theme, string key)
	{
		var branch = theme == ElementTheme.Light ? "Light" : "Default";
		var brush = Assert.IsInstanceOfType<SolidColorBrush>(OwnResources.Find(SemanticThemeHelper.GetTheme(), key, branch),
			$"the app theme should hold {key} in its {branch} branch");
		return brush.Color;
	}

	private static Color GetForeground(Button button)
		=> Assert.IsInstanceOfType<SolidColorBrush>(button.Foreground, "the accent button should have a solid foreground").Color;
#endif

	/// <summary>
	/// Snapshot of the App.xaml theme's <c>Colors</c> and its seed. Reading <c>SemanticThemeHelper.PrimarySeed</c>
	/// creates <c>Colors</c> when the theme has none, and a seed written onto an existing <c>Colors</c> is not undone
	/// by reassigning the same instance, so the restore puts back both.
	/// </summary>
	private static AppColorsSnapshot CaptureAppColors()
	{
		var theme = SemanticThemeHelper.GetTheme();
		return new AppColorsSnapshot(theme, theme.Colors, theme.Colors?.PrimarySeed);
	}

	private readonly record struct AppColorsSnapshot(BaseTheme Theme, ThemeColors? Colors, Color? Seed)
	{
		public void Restore()
		{
			if (Colors is not null)
			{
				Colors.PrimarySeed = Seed;
			}
			Theme.Colors = Colors;
		}
	}

	/// <summary>The fill of a new platform accent button (the App.xaml theme's AccentButtonStyle), shown and then removed.</summary>
	private static async Task<Color> GetAccentButtonFill()
	{
		try
		{
			return await GetFill(await ShowAccentButton());
		}
		finally
		{
			UnitTestsUIContentHelper.Content = null;
		}
	}

	private static async Task<Button> ShowAccentButton()
	{
		var button = new Button { Content = "accent", Style = (Style)Application.Current.Resources["AccentButtonStyle"] };
		UnitTestsUIContentHelper.Content = button;
		await UnitTestsUIContentHelper.WaitForLoaded(button);
		return button;
	}

	private static async Task<Color> GetFill(Button button)
	{
		await UnitTestsUIContentHelper.WaitForIdle();
		return Assert.IsInstanceOfType<SolidColorBrush>(button.Background, "the accent button should have a solid fill").Color;
	}
}

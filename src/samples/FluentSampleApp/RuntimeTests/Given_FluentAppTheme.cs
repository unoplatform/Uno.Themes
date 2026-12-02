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
		var seedBefore = SemanticThemeHelper.PrimarySeed;
		var platformFill = await GetAccentButtonFill();
		try
		{
			SemanticThemeHelper.PrimarySeed = SeedRed;
			Assert.AreNotEqual(platformFill, await GetAccentButtonFill(), "the seed should recolor the accent button");
		}
		finally
		{
			SemanticThemeHelper.PrimarySeed = seedBefore;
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

			// The button is created after the seed: an accent button already on screen when an app-level seed
			// is first set keeps the platform fill (reported separately, not guarded here).
			SemanticThemeHelper.PrimarySeed = SeedRed;
			var seeded = await ShowAccentButton();
			var seededFill = await GetFill(seeded);
			Assert.AreNotEqual(platformFill, seededFill, "the seed should recolor the accent button");
			Assert.AreEqual(SeededAccentFill(root.ActualTheme), seededFill, "the accent button should use its branch's seeded fill");

			root.RequestedTheme = other;
			var seededOtherFill = await GetFill(seeded);
			Assert.AreNotEqual(platformOtherFill, seededOtherFill, "after the flip the accent button must keep the seed, not the platform accent");
			Assert.AreEqual(SeededAccentFill(other), seededOtherFill, "after the flip the accent button must use the other branch's seeded fill");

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

	/// <summary>
	/// The app theme's own seeded accent fill for <paramref name="theme"/>: its Light or Default (dark) branch,
	/// last merged dictionary first. A <c>TryGetValue</c> lookup would resolve the ambient branch only.
	/// </summary>
	private static Color SeededAccentFill(ElementTheme theme)
	{
		var branch = theme == ElementTheme.Light ? "Light" : "Default";
		var brush = Assert.IsInstanceOfType<SolidColorBrush>(FindOwnBranchValue(SemanticThemeHelper.GetTheme(), branch, "AccentFillColorDefaultBrush"),
			$"the seeded app theme should hold AccentFillColorDefaultBrush in its {branch} branch");
		return brush.Color;
	}

	private static object? FindOwnBranchValue(ResourceDictionary dictionary, string branch, string key)
	{
		if (dictionary.ThemeDictionaries.TryGetValue(branch, out var value) && value is ResourceDictionary own)
		{
			try
			{
				foreach (var entry in own)
				{
					if (Equals(entry.Key, key))
					{
						return entry.Value;
					}
				}
			}
			catch (NotSupportedException)
			{
				// A XAML-backed dictionary is not enumerable on Uno; the accent layer is built in code.
			}
		}
		for (var i = dictionary.MergedDictionaries.Count - 1; i >= 0; i--)
		{
			if (FindOwnBranchValue(dictionary.MergedDictionaries[i], branch, key) is { } merged)
			{
				return merged;
			}
		}
		return null;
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
		return Assert.IsInstanceOfType<SolidColorBrush>(button.Background).Color;
	}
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

	private static async Task<Color> GetAccentButtonFill()
	{
		var button = new Button { Content = "accent", Style = (Style)Application.Current.Resources["AccentButtonStyle"] };
		try
		{
			UnitTestsUIContentHelper.Content = button;
			await UnitTestsUIContentHelper.WaitForLoaded(button);
			await UnitTestsUIContentHelper.WaitForIdle();
			return Assert.IsInstanceOfType<SolidColorBrush>(button.Background).Color;
		}
		finally
		{
			UnitTestsUIContentHelper.Content = null;
		}
	}
}

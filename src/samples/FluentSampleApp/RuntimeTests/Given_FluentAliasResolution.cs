using Microsoft.VisualStudio.TestTools.UnitTesting;
using Uno.UI.RuntimeTests;

namespace Uno.Themes.Samples.RuntimeTests;

/// <summary>
/// Guards the platform mechanism the Fluent theme adapter relies on (first
/// written as spike S1 of specs/05-fluent-theme, spec.md §14.1): a ResourceDictionary
/// loaded via an ms-appx Source URI whose <c>StaticResource</c> aliases target
/// keys provided by XamlControlsResources merged as an app-scope sibling.
/// specs/lessons.md documents eager cross-dictionary alias resolution as a
/// real failure mode on Uno; these tests are the permanent mechanism guard.
/// </summary>
[TestClass]
public class Given_FluentAliasResolution
{
	private const string AliasDictionarySource =
		"ms-appx:///RuntimeTests/FluentAliasResolution.xaml";

	private static ResourceDictionary LoadAliasDictionary()
		=> new ResourceDictionary { Source = new Uri(AliasDictionarySource) };

	private static Grid CreateContainerWithAliasDictionary()
	{
		var container = new Grid();
		container.Resources.MergedDictionaries.Add(LoadAliasDictionary());
		return container;
	}

	// ─────────────────────────────────────────────────────────────────────
	// Style alias to an XCR key resolves to the XCR instance
	// ─────────────────────────────────────────────────────────────────────

	[TestMethod]
	[RunsOnUIThread]
	[DataRow("AliasToAccentButtonStyle", "AccentButtonStyle")]
	[DataRow("AliasToDefaultButtonStyle", "DefaultButtonStyle")]
	public void When_StyleAlias_ToXcrKey_ResolvesToSameInstance(string aliasKey, string xcrKey)
	{
		var container = CreateContainerWithAliasDictionary();

		var aliased = Assert.IsInstanceOfType<Style>(container.Resources[aliasKey], $"{aliasKey} should resolve to a Style");
		Assert.AreEqual(typeof(Button), aliased.TargetType);

		Assert.IsTrue(
			Application.Current.Resources.TryGetValue(xcrKey, out var xcrValue),
			$"{xcrKey} should be available from XamlControlsResources");
		Assert.AreSame(xcrValue, aliased, $"{aliasKey} should reference the same instance as {xcrKey}");
	}

	// ─────────────────────────────────────────────────────────────────────
	// The aliased style produces accent-button visuals
	// ─────────────────────────────────────────────────────────────────────

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_AliasApplied_RendersLikeAccentButton()
	{
		var container = CreateContainerWithAliasDictionary();

		var aliasButton = new Button { Content = "alias", Style = (Style)container.Resources["AliasToAccentButtonStyle"] };
		var accentButton = new Button { Content = "accent", Style = (Style)Application.Current.Resources["AccentButtonStyle"] };
		var standardButton = new Button { Content = "standard", Style = (Style)container.Resources["AliasToDefaultButtonStyle"] };

		var panel = new StackPanel();
		panel.Children.Add(aliasButton);
		panel.Children.Add(accentButton);
		panel.Children.Add(standardButton);
		container.Children.Add(panel);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(aliasButton);
		await UnitTestsUIContentHelper.WaitForLoaded(standardButton);
		await UnitTestsUIContentHelper.WaitForIdle();

		var aliasBg = Assert.IsInstanceOfType<SolidColorBrush>(aliasButton.Background, "aliased accent button should have a SolidColorBrush background");
		var accentBg = Assert.IsInstanceOfType<SolidColorBrush>(accentButton.Background, "accent button should have a SolidColorBrush background");
		var standardBg = Assert.IsInstanceOfType<SolidColorBrush>(standardButton.Background, "standard button should have a SolidColorBrush background");

		Assert.AreEqual(accentBg.Color, aliasBg.Color, "alias must render with the accent background");
		Assert.AreNotEqual(standardBg.Color, aliasBg.Color, "accent and standard backgrounds must differ");
	}

	// ─────────────────────────────────────────────────────────────────────
	// Alias chaining is NOT supported on Uno (spike finding)
	// ─────────────────────────────────────────────────────────────────────

	[TestMethod]
	[RunsOnUIThread]
	public void When_AliasOfAlias_DoesNotResolve()
	{
		var container = CreateContainerWithAliasDictionary();

		var direct = Assert.IsInstanceOfType<Style>(container.Resources["AliasToAccentButtonStyle"], "direct alias to an XCR key must resolve");

		// Spike S1 finding (2026-07-14): an alias whose ResourceKey is itself an
		// alias in the same dictionary does NOT resolve on Uno ("Couldn't
		// statically resolve resource" at parse time). Design consequence
		// (spec D16): every semantic key must alias a concrete style key
		// directly — never another alias. If this assertion ever fails, the
		// platform constraint has been lifted; revisit D16 before relying on it.
#if HAS_UNO // WinUI resolves alias chains; D16 is an Uno constraint.
		container.Resources.TryGetValue("AliasOfAliasButtonStyle", out var chained);
		Assert.IsFalse(chained is Style,
			"alias chaining unexpectedly resolved — revisit specs/05-fluent-theme/spec.md D16");
#endif
	}

	// ─────────────────────────────────────────────────────────────────────
	// Setters-only bridge style BasedOn an XCR style
	// ─────────────────────────────────────────────────────────────────────

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_BasedOnXcrStyle_BridgeStyleApplies()
	{
		var container = CreateContainerWithAliasDictionary();

		var bridge = Assert.IsInstanceOfType<Style>(container.Resources["BridgeBasedOnDefaultButtonStyle"], "bridge style should resolve");
		Assert.IsTrue(
			Application.Current.Resources.TryGetValue("DefaultButtonStyle", out var defaultStyle),
			"DefaultButtonStyle should be available from XamlControlsResources");
		Assert.AreSame(defaultStyle, bridge.BasedOn, "bridge style should be BasedOn the XCR style instance");

		var button = new Button { Content = "subtle", Style = bridge };
		container.Children.Add(button);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(button);
		await UnitTestsUIContentHelper.WaitForIdle();

		var background = Assert.IsInstanceOfType<SolidColorBrush>(button.Background, "bridge-styled button should have a SolidColorBrush background");
		Assert.AreEqual(Colors.Transparent, background.Color, "bridge setter must win over the BasedOn background at rest");
	}

	// ─────────────────────────────────────────────────────────────────────
	// Per-theme-branch color aliases do NOT pick up their own
	// branch's value (spike finding; the failure mode of specs/lessons.md)
	// ─────────────────────────────────────────────────────────────────────

	[TestMethod]
	[RunsOnUIThread]
	public void When_ThemeBranchColorAlias_BranchesResolveAmbientTheme()
	{
		var dictionary = LoadAliasDictionary();

		var light = (ResourceDictionary)dictionary.ThemeDictionaries["Light"];
		var dark = (ResourceDictionary)dictionary.ThemeDictionaries["Default"];

		Assert.IsTrue(light.TryGetValue("BranchAliasOnSurfaceColor", out var lightValue), "Light branch alias should resolve");
		Assert.IsTrue(dark.TryGetValue("BranchAliasOnSurfaceColor", out var darkValue), "Dark branch alias should resolve");

		// Spike S1 finding (2026-07-14), matching specs/lessons.md: per-branch
		// <StaticResource> aliases resolve eagerly against the AMBIENT theme,
		// so both branches carry the same value instead of each branch's own
		// value. Design consequence (spec D6): FluentTheme's color palette is
		// built in code (mechanism C), never via per-branch XAML aliases. If
		// this assertion ever fails, branch-correct aliasing has started
		// working; revisit D6 before relying on it.
		Assert.AreEqual((Windows.UI.Color)lightValue, (Windows.UI.Color)darkValue,
			"branch aliases unexpectedly resolved per-branch — revisit specs/05-fluent-theme/spec.md D6");
	}

	[TestMethod]
	[RunsOnUIThread]
	public void When_ThemeBranchBrushReferencesAliasedColor_BrushResolves()
	{
		var container = CreateContainerWithAliasDictionary();

		var brush = Assert.IsInstanceOfType<SolidColorBrush>(container.Resources["BranchAliasOnSurfaceBrush"], "brush built from an aliased color should resolve");
		Assert.AreNotEqual(default(Windows.UI.Color), brush.Color, "brush color should carry the aliased value");
	}

	// ─────────────────────────────────────────────────────────────────────
	// FontFamily alias to the platform-default Fluent font
	// ─────────────────────────────────────────────────────────────────────

	[TestMethod]
	[RunsOnUIThread]
	public void When_FontFamilyAlias_ResolvesToContentControlThemeFontFamily()
	{
		var container = CreateContainerWithAliasDictionary();

		var aliased = Assert.IsInstanceOfType<FontFamily>(container.Resources["AliasToContentControlThemeFontFamily"], "FontFamily alias should resolve");

		Assert.IsTrue(
			Application.Current.Resources.TryGetValue("ContentControlThemeFontFamily", out var xcrValue),
			"ContentControlThemeFontFamily should be available");
		var target = Assert.IsInstanceOfType<FontFamily>(xcrValue);
		Assert.AreEqual(target.Source, aliased.Source, "alias should carry the platform-default font source");
	}

	// ─────────────────────────────────────────────────────────────────────
	// Core XCR style keys the v1 mapping hard-depends on (S3-core)
	// ─────────────────────────────────────────────────────────────────────

	[TestMethod]
	[RunsOnUIThread]
	[DataRow("AccentButtonStyle")]
	[DataRow("DefaultButtonStyle")]
	[DataRow("DefaultTextBoxStyle")]
	[DataRow("DefaultCheckBoxStyle")]
	[DataRow("DefaultContentDialogStyle")]
	public void When_CoreXcrStyleKey_IsPresent(string key)
	{
		Assert.IsTrue(
			Application.Current.Resources.TryGetValue(key, out var value),
			$"{key} should be provided by XamlControlsResources");
		Assert.IsInstanceOfType(value, typeof(Style), $"{key} should be a Style");
	}

	// Platform keys the adapter depends on: a key XamlControlsResources stops providing fails here.

	/// <summary>Built-in styles the adapter aliases (SemanticStyles.xaml).</summary>
	private static readonly string[] _platformStyleKeys =
	{
		"AccentButtonStyle", "DefaultButtonStyle", "DefaultToggleButtonStyle", "DefaultTextBoxStyle",
		"DefaultPasswordBoxStyle", "DefaultComboBoxStyle", "DefaultComboBoxItemStyle",
		"DefaultCheckBoxStyle", "DefaultRadioButtonStyle", "DefaultToggleSwitchStyle",
		"DefaultSliderStyle", "DefaultProgressBarStyle", "DefaultListViewItemStyle",
		"DefaultContentDialogStyle", "DefaultAppBarButtonStyle", "DefaultHyperlinkButtonStyle",
		"DefaultCalendarViewStyle", "DefaultDatePickerStyle", "DefaultFlyoutPresenterStyle",
		"DefaultMenuFlyoutPresenterStyle", "DefaultMenuFlyoutItemStyle", "DefaultMenuFlyoutSubItemStyle",
		"DefaultToggleMenuFlyoutItemStyle", "DefaultRadioMenuFlyoutItemStyle",
		"DefaultMediaTransportControlsStyle",
	};

	/// <summary>Platform tokens the adapter aliases or reads (palette, accent, fonts).</summary>
	private static readonly string[] _platformTokenKeys =
	{
		"SystemAccentColor", "SystemAccentColorLight1", "SystemAccentColorLight2",
		"SystemAccentColorLight3", "SystemAccentColorDark1", "SystemAccentColorDark2",
		"SystemAccentColorDark3", "TextFillColorPrimary", "TextFillColorSecondary",
		"TextFillColorInverse", "TextOnAccentFillColorPrimary", "TextOnAccentFillColorSecondary",
		"SolidBackgroundFillColorBase", "SolidBackgroundFillColorSecondary",
		"SolidBackgroundFillColorTertiary", "ControlStrongStrokeColorDefault",
		"DividerStrokeColorDefault", "SubtleFillColorSecondary", "SystemFillColorCritical",
		"SystemFillColorCriticalBackground", "ContentControlThemeFontFamily",
	};

	[TestMethod]
	[RunsOnUIThread]
	public void When_ProbingPlatformKeys_TheAdapterReliesOn_AllResolve()
	{
		// A missing key silently degrades the theme on Uno, so every one must be provided by the
		// platform (XamlControlsResources).
		var missing = new List<string>();
		foreach (var key in _platformStyleKeys.Concat(_platformTokenKeys))
		{
			if (!Application.Current.Resources.TryGetValue(key, out var value) || value is null)
			{
				missing.Add(key);
			}
		}

		Assert.AreEqual(0, missing.Count, "Platform keys not found: " + string.Join(", ", missing));
	}
}

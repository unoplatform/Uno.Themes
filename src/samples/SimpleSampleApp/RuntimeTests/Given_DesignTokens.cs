using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Shapes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Uno.Simple;
using Uno.Themes;
using Uno.Themes.Samples.Helpers;
using Uno.UI.RuntimeTests;

namespace Uno.Themes.Samples.RuntimeTests;

/// <summary>
/// Verifies design token APIs for SimpleTheme: spacing scale, shape scale,
/// thickness companions, fixed tokens, runtime switching, and visual integration.
/// </summary>
[TestClass]
public class Given_DesignTokens
{
	[TestMethod]
	[RunsOnUIThread]
	[DataRow(-1.0)]
	[DataRow(double.NaN)]
	[DataRow(double.PositiveInfinity)]
	[DataRow(double.NegativeInfinity)]
	[DataRow(double.MaxValue)]
	public void When_CornerRadiusIsInvalid_SemanticAndNativeTokensUseValidDefaults(double radius)
	{
		foreach (BaseTheme theme in new BaseTheme[] { new SimpleTheme(), new Uno.Fluent.FluentTheme() })
		{
			theme.DefaultCornerRadius = radius;
			Assert.AreEqual(0.0, (double)theme["Radius0"]);
			Assert.AreEqual(4.0, (double)theme["Radius100"]);
			Assert.AreEqual(new CornerRadius(20), (CornerRadius)theme["Radius500CornerRadius"]);
			if (theme is Uno.Fluent.FluentTheme)
			{
				Assert.AreEqual(new CornerRadius(4), (CornerRadius)theme["ControlCornerRadius"]);
			}
			theme.DefaultCornerRadius = 0;
			Assert.AreEqual(new CornerRadius(0), (CornerRadius)theme["Radius500CornerRadius"], "Zero is an explicit valid shape setting.");
			theme.DefaultCornerRadius = 6;
			Assert.AreEqual(new CornerRadius(30), (CornerRadius)theme["Radius500CornerRadius"]);
		}
	}

	// ─────────────────────────────────────────────────────────────────────
	// Helpers
	// ─────────────────────────────────────────────────────────────────────

	private static (Grid container, SimpleTheme theme) CreateThemedContainer(
		Density density = Density.Regular,
		double cornerRadius = 4.0,
		double spacing = double.NaN)
	{
		var theme = new SimpleTheme
		{
			DefaultDensity = density,
			DefaultCornerRadius = cornerRadius,
			DefaultSpacing = spacing,
		};
		var container = new Grid();
		container.Resources.MergedDictionaries.Add(theme);
		return (container, theme);
	}

	private static T GetResource<T>(Grid container, string key)
	{
		if (container.Resources.TryGetValue(key, out var value) && value is T typed)
		{
			return typed;
		}

		Assert.Fail($"Resource '{key}' not found or not of type {typeof(T).Name}");
		return default!;
	}

	private static bool TryGetResource<T>(Grid container, string key, out T result)
	{
		if (container.Resources.TryGetValue(key, out var value) && value is T typed)
		{
			result = typed;
			return true;
		}
		result = default!;
		return false;
	}

	// ═══════════════════════════════════════════════════════════════════════
	// 1. SPACING SCALE — formula: base × multiplier (representative subset)
	// ═══════════════════════════════════════════════════════════════════════

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(Density.Compact, "Space0", 0.0)]    // zero is always zero
	[DataRow(Density.Compact, "Space100", 6.0)]  // base=6 × 1
	[DataRow(Density.Compact, "Space400", 24.0)] // base=6 × 4
	[DataRow(Density.Regular, "Space100", 8.0)]  // base=8 × 1 (M3 space100 = 8dp)
	[DataRow(Density.Regular, "Space200", 16.0)] // base=8 × 2
	[DataRow(Density.Regular, "Space025", 2.0)]  // base=8 × 0.25
	[DataRow(Density.Regular, "Space125", 10.0)] // base=8 × 1.25
	[DataRow(Density.Regular, "Space900", 72.0)] // base=8 × 9
	[DataRow(Density.Regular, "Space2000", 160.0)] // base=8 × 20
	[DataRow(Density.Comfy, "Space100", 10.0)]   // base=10 × 1
	[DataRow(Density.Comfy, "Space050", 5.0)]    // base=10 × 0.5
	[DataRow(Density.Comfy, "Space800", 80.0)]   // base=10 × 8
	public void When_DensitySet_Then_SpaceTokenHasCorrectValue(
		Density density, string tokenKey, double expected)
	{
		var (container, _) = CreateThemedContainer(density);
		var actual = GetResource<double>(container, tokenKey);
		Assert.AreEqual(expected, actual, 0.001,
			$"{tokenKey} at {density}: expected {expected}, got {actual}");
	}

	// ═══════════════════════════════════════════════════════════════════════
	// 2. THICKNESS COMPANIONS (uniform, horizontal, directional)
	// ═══════════════════════════════════════════════════════════════════════

	[TestMethod]
	[RunsOnUIThread]
	public void When_DensitySet_Then_ThicknessCompanionsAreCorrect()
	{
		var (container, _) = CreateThemedContainer(Density.Regular);

		// Uniform: all sides equal
		Assert.AreEqual(new Thickness(16), GetResource<Thickness>(container, "Space200Thickness"));

		// Horizontal: left/right only
		Assert.AreEqual(new Thickness(32, 0, 32, 0), GetResource<Thickness>(container, "Space400HorizontalThickness"));

		// Vertical
		Assert.AreEqual(new Thickness(0, 8, 0, 8), GetResource<Thickness>(container, "Space100VerticalThickness"));

		// Directional singles
		Assert.AreEqual(new Thickness(0, 16, 0, 0), GetResource<Thickness>(container, "Space200TopThickness"));
		Assert.AreEqual(new Thickness(0, 0, 0, 16), GetResource<Thickness>(container, "Space200BottomThickness"));
		Assert.AreEqual(new Thickness(8, 0, 0, 0), GetResource<Thickness>(container, "Space100LeftThickness"));
		Assert.AreEqual(new Thickness(0, 0, 8, 0), GetResource<Thickness>(container, "Space100RightThickness"));
	}

	[TestMethod]
	[RunsOnUIThread]
	public void When_HighScaleVariants_Then_NoDirectionalCompanions()
	{
		var (container, _) = CreateThemedContainer(Density.Regular);

		// Variants above 900 have uniform Thickness but no directional ones
		Assert.IsTrue(TryGetResource<Thickness>(container, "Space1200Thickness", out _));
		Assert.IsFalse(TryGetResource<Thickness>(container, "Space1200HorizontalThickness", out _));
		Assert.IsFalse(TryGetResource<Thickness>(container, "Space1200VerticalThickness", out _));
	}

	// ═══════════════════════════════════════════════════════════════════════
	// 3. SHAPE SCALE — formula: base × multiplier
	// ═══════════════════════════════════════════════════════════════════════

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(4.0, "Radius0", 0.0)]
	[DataRow(4.0, "Radius100", 4.0)]
	[DataRow(4.0, "Radius200", 8.0)]
	[DataRow(4.0, "Radius500", 20.0)]
	[DataRow(6.0, "Radius100", 6.0)]
	[DataRow(6.0, "Radius300", 18.0)]
	[DataRow(4.0, "RadiusFull", 9999.0)]
	[DataRow(10.0, "RadiusFull", 9999.0)]
	public void When_CornerRadiusSet_Then_RadiusTokenHasCorrectValue(
		double baseRadius, string tokenKey, double expected)
	{
		var (container, _) = CreateThemedContainer(cornerRadius: baseRadius);
		var actual = GetResource<double>(container, tokenKey);
		Assert.AreEqual(expected, actual, 0.001,
			$"{tokenKey} at base={baseRadius}: expected {expected}, got {actual}");
	}

	[TestMethod]
	[RunsOnUIThread]
	public void When_CornerRadiusSet_Then_CornerRadiusCompanionsExist()
	{
		var (container, _) = CreateThemedContainer(cornerRadius: 4.0);

		Assert.AreEqual(new CornerRadius(0), GetResource<CornerRadius>(container, "Radius0CornerRadius"));
		Assert.AreEqual(new CornerRadius(4), GetResource<CornerRadius>(container, "Radius100CornerRadius"));
		Assert.AreEqual(new CornerRadius(8), GetResource<CornerRadius>(container, "Radius200CornerRadius"));
		Assert.AreEqual(new CornerRadius(9999), GetResource<CornerRadius>(container, "RadiusFullCornerRadius"));
	}

	// ═══════════════════════════════════════════════════════════════════════
	// 4. FIXED TOKENS — invariant across densities
	// ═══════════════════════════════════════════════════════════════════════

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(Density.Compact)]
	[DataRow(Density.Regular)]
	[DataRow(Density.Comfy)]
	public void When_DensityChanges_Then_FixedTokensAreConstant(Density density)
	{
		var (container, _) = CreateThemedContainer(density);

		Assert.AreEqual(32.0, GetResource<double>(container, "ControlHeightSmall"), 0.001);
		Assert.AreEqual(40.0, GetResource<double>(container, "ControlHeightMedium"), 0.001);
		Assert.AreEqual(44.0, GetResource<double>(container, "ControlHeightMediumLarge"), 0.001);
		Assert.AreEqual(48.0, GetResource<double>(container, "ControlHeightLarge"), 0.001);
		Assert.AreEqual(16.0, GetResource<double>(container, "IconSizeSmall"), 0.001);
		Assert.AreEqual(24.0, GetResource<double>(container, "IconSizeMedium"), 0.001);
		Assert.AreEqual(32.0, GetResource<double>(container, "IconSizeLarge"), 0.001);
		Assert.AreEqual(48.0, GetResource<double>(container, "TouchTargetMinSize"), 0.001);
	}

	// ═══════════════════════════════════════════════════════════════════════
	// 5. RUNTIME SWITCHING — of the *token resources* only.
	//
	// These assert that assigning DefaultDensity / DefaultCornerRadius regenerates the Space* and
	// Radius* resources. They deliberately do NOT assert anything about rendered controls, because
	// controls do not restyle: the per-control keys that consume these tokens (ButtonCornerRadius,
	// ButtonPadding, …) are resolved once when the theme's control-style dictionaries are parsed,
	// and CornerRadius/Thickness are values with no live instance to update. Both properties are
	// documented as construction-time settings (see BaseTheme and doc/design-tokens.md); to change
	// them at runtime an app must recreate its root content.
	//
	// Do not "extend" these into control-level assertions expecting them to pass.
	// ═══════════════════════════════════════════════════════════════════════

	[TestMethod]
	[RunsOnUIThread]
	public void When_DensitySwitchedAtRuntime_Then_SpacingTokensUpdate()
	{
		var (container, theme) = CreateThemedContainer(Density.Regular);
		Assert.AreEqual(8.0, GetResource<double>(container, "Space100"), 0.001);

		theme.DefaultDensity = Density.Compact;
		Assert.AreEqual(6.0, GetResource<double>(container, "Space100"), 0.001);

		theme.DefaultDensity = Density.Comfy;
		Assert.AreEqual(10.0, GetResource<double>(container, "Space100"), 0.001);
	}

	[TestMethod]
	[RunsOnUIThread]
	public void When_CornerRadiusSwitchedAtRuntime_Then_ShapeTokensUpdate()
	{
		var (container, theme) = CreateThemedContainer(cornerRadius: 4.0);
		Assert.AreEqual(8.0, GetResource<double>(container, "Radius200"), 0.001);

		theme.DefaultCornerRadius = 6.0;
		Assert.AreEqual(12.0, GetResource<double>(container, "Radius200"), 0.001);

		// RadiusFull remains constant
		Assert.AreEqual(9999.0, GetResource<double>(container, "RadiusFull"), 0.001);
	}

	// ═══════════════════════════════════════════════════════════════════════
	// 6. INDEPENDENCE — changing one axis doesn't affect the other
	// ═══════════════════════════════════════════════════════════════════════

	[TestMethod]
	[RunsOnUIThread]
	public void When_DensityChanges_Then_ShapeTokensAreUnaffected()
	{
		var (container, theme) = CreateThemedContainer(Density.Regular, cornerRadius: 4.0);
		Assert.AreEqual(8.0, GetResource<double>(container, "Radius200"), 0.001);

		theme.DefaultDensity = Density.Compact;
		Assert.AreEqual(8.0, GetResource<double>(container, "Radius200"), 0.001);
	}

	[TestMethod]
	[RunsOnUIThread]
	public void When_CornerRadiusChanges_Then_SpacingTokensAreUnaffected()
	{
		var (container, theme) = CreateThemedContainer(Density.Regular, cornerRadius: 4.0);
		Assert.AreEqual(16.0, GetResource<double>(container, "Space200"), 0.001);

		theme.DefaultCornerRadius = 10.0;
		Assert.AreEqual(16.0, GetResource<double>(container, "Space200"), 0.001);
	}

	// ═══════════════════════════════════════════════════════════════════════
	// 7. EDGE CASES
	// ═══════════════════════════════════════════════════════════════════════

	[TestMethod]
	[RunsOnUIThread]
	public void When_InvalidDensityEnum_Then_FallsBackToRegular()
	{
		var theme = new SimpleTheme { DefaultDensity = (Density)99 };
		var container = new Grid();
		container.Resources.MergedDictionaries.Add(theme);

		Assert.AreEqual(8.0, GetResource<double>(container, "Space100"), 0.001,
			"Invalid Density should fall back to base=8.0");
	}

	[TestMethod]
	[RunsOnUIThread]
	public void When_CornerRadiusIsZero_Then_AllRadiusTokensAreZeroExceptFull()
	{
		var (container, _) = CreateThemedContainer(cornerRadius: 0.0);

		Assert.AreEqual(0.0, GetResource<double>(container, "Radius100"), 0.001);
		Assert.AreEqual(0.0, GetResource<double>(container, "Radius500"), 0.001);
		Assert.AreEqual(9999.0, GetResource<double>(container, "RadiusFull"), 0.001);
	}

	// ═══════════════════════════════════════════════════════════════════════
	// SHAPE — directional companions, validation and size-capped radii
	// (unoplatform/Uno.Themes#1747)
	// ═══════════════════════════════════════════════════════════════════════

	private static readonly double[] ShapeBases = { 0.0, 2.0, 4.0, 8.0, 16.0 };

	// A per-control key is a StaticResource alias, which resolves from the scope doing the lookup:
	// read from a detached dictionary it reaches the application's theme, not this one. So these
	// are read the way a template reads them, by an element loaded under the themed container.
	private static async Task<T> LoadProbe<T>(double baseRadius, string xaml)
		where T : FrameworkElement
	{
		var (container, _) = CreateThemedContainer(cornerRadius: baseRadius);
		var probe = (T)XamlReader.Load(xaml);
		container.Children.Add(probe);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(probe);
		await UnitTestsUIContentHelper.WaitForIdle();

		return probe;
	}

	private static async Task<CornerRadius> ResolveCornerRadius(double baseRadius, string key)
		=> (await LoadProbe<Border>(baseRadius,
			$"<Border xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Width='40' Height='40' CornerRadius='{{ThemeResource {key}}}' />")).CornerRadius;

	private static async Task<double> ResolveRadius(double baseRadius, string key)
		=> (await LoadProbe<Rectangle>(baseRadius,
			$"<Rectangle xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' Width='40' Height='40' RadiusX='{{ThemeResource {key}}}' />")).RadiusX;

	[TestMethod]
	[RunsOnUIThread]
	public void When_CornerRadiusSet_Then_DirectionalCompanionsExist()
	{
		var (container, _) = CreateThemedContainer(cornerRadius: 6.0);

		Assert.AreEqual(new CornerRadius(12, 12, 0, 0), GetResource<CornerRadius>(container, "Radius200TopCornerRadius"));
		Assert.AreEqual(new CornerRadius(12, 0, 0, 12), GetResource<CornerRadius>(container, "Radius200LeftCornerRadius"));
		Assert.AreEqual(new CornerRadius(0, 0, 12, 12), GetResource<CornerRadius>(container, "Radius200BottomCornerRadius"));
		Assert.AreEqual(new CornerRadius(12, 0, 0, 0), GetResource<CornerRadius>(container, "Radius200TopLeftCornerRadius"));
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(double.NaN)]
	[DataRow(double.PositiveInfinity)]
	[DataRow(double.NegativeInfinity)]
	[DataRow(-4.0)]
	public void When_CornerRadiusIsInvalid_Then_FallsBackToDefault(double invalid)
	{
		var (container, _) = CreateThemedContainer(cornerRadius: invalid);

		Assert.AreEqual(4.0, GetResource<double>(container, "Radius100"), 0.001);
		Assert.AreEqual(new CornerRadius(8), GetResource<CornerRadius>(container, "Radius200CornerRadius"));
		Assert.AreEqual(8.0, GetResource<double>(container, "SimpleShapeControl"), 0.001,
			"A capped radius must fall back to its base-4 value too.");
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow("SimpleShapeControl", 2.0, 10.0)]
	[DataRow("SimpleShapeItem", 1.0, 10.0)]
	[DataRow("SimpleShapeMenuItem", 2.0, 9.0)]
	[DataRow("SimpleShapeContainer", 2.0, 16.0)]
	[DataRow("SimpleShapeCheckBox", 1.0, 4.0)]
	[DataRow("SimpleShapeAvatar", 2.0, 8.0)]
	[DataRow("SimpleShapeAvatarSmall", 1.0, 6.0)]
	[DataRow("SimpleShapePill", 5.0, 20.0)]
	[DataRow("SimpleShapeSwitchTrack", 3.0, 12.0)]
	[DataRow("SimpleShapeCalendar", 4.0, 24.0)]
	[DataRow("SimpleShapeTrack", 0.5, 2.0)]
	[DataRow("SimpleShapeSliderFill", 1.0, 4.0)]
	public void When_CornerRadiusChanges_Then_CappedRadiusKeepsControlShape(string key, double multiplier, double cap)
	{
		Assert.IsTrue(4.0 * multiplier <= cap, $"{key}: the cap must not change what the default base of 4 renders.");

		foreach (var baseRadius in ShapeBases)
		{
			var (container, _) = CreateThemedContainer(cornerRadius: baseRadius);
			var expected = Math.Min(baseRadius * multiplier, cap);

			Assert.AreEqual(expected, GetResource<double>(container, key), 0.001, $"{key} at base={baseRadius}");
			Assert.AreEqual(new CornerRadius(expected), GetResource<CornerRadius>(container, key + "CornerRadius"),
				$"{key}CornerRadius at base={baseRadius}");
		}
	}

	// The per-control keys keep their name and type and follow the capped radius: today's value at
	// 4, square at 0, and never past the control's size at 16.
	[TestMethod]
	[RunsOnUIThread]
	[DataRow("SimpleButtonCornerRadius", 8.0, 10.0)]
	[DataRow("SimpleToggleButtonCornerRadius", 8.0, 10.0)]
	[DataRow("SimpleCheckBoxCornerRadius", 4.0, 4.0)]
	[DataRow("SimpleAutoSuggestBoxCornerRadius", 20.0, 20.0)]
	[DataRow("SimpleContentDialogCornerRadius", 8.0, 16.0)]
	[DataRow("SimpleExpanderCornerRadius", 8.0, 16.0)]
	[DataRow("FilledTextBoxCornerRadius", 8.0, 10.0)]
	[DataRow("OutlinedPasswordBoxCornerRadius", 8.0, 10.0)]
	[DataRow("ComboBoxCornerRadius", 8.0, 10.0)]
	[DataRow("DatePickerCornerRadius", 8.0, 10.0)]
	[DataRow("CalendarDatePickerFlyoutPresenterCornerRadius", 16.0, 24.0)]
	public async Task When_CornerRadiusChanges_Then_ControlKeyKeepsItsShape(string key, double atDefault, double atLarge)
	{
		Assert.AreEqual(new CornerRadius(0), await ResolveCornerRadius(0.0, key), $"{key} at base=0");
		Assert.AreEqual(new CornerRadius(atDefault), await ResolveCornerRadius(4.0, key), $"{key} at base=4");
		Assert.AreEqual(new CornerRadius(atLarge), await ResolveCornerRadius(16.0, key), $"{key} at base=16");
	}

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_CornerRadiusChanges_Then_SliderFillFollowsTheScale()
	{
		Assert.AreEqual(new CornerRadius(4, 0, 0, 4), await ResolveCornerRadius(4.0, "SliderHorizontalFillCornerRadius"));
		Assert.AreEqual(new CornerRadius(0, 0, 4, 4), await ResolveCornerRadius(4.0, "SliderVerticalFillCornerRadius"));
		Assert.AreEqual(new CornerRadius(0), await ResolveCornerRadius(0.0, "SliderHorizontalFillCornerRadius"));

		// Half the 8px fill and the 4px track: past that the rounded end becomes a point.
		Assert.AreEqual(new CornerRadius(4, 0, 0, 4), await ResolveCornerRadius(16.0, "SliderHorizontalFillCornerRadius"));
		Assert.AreEqual(new CornerRadius(2), await ResolveCornerRadius(16.0, "SliderCornerRadius"));
		Assert.AreEqual(12.0, await ResolveRadius(4.0, "SimpleToggleSwitchTrackRadius"), 0.001);
		Assert.AreEqual(0.0, await ResolveRadius(0.0, "SimpleToggleSwitchTrackRadius"), 0.001);
	}

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_CornerRadiusIsLarge_Then_CheckBoxStaysASquare()
	{
		var (container, _) = CreateThemedContainer(cornerRadius: 16.0);
		var checkBox = new CheckBox { Content = "probe", Style = (Style)container.Resources["SimpleCheckBoxStyle"] };
		container.Children.Add(checkBox);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(checkBox);
		await UnitTestsUIContentHelper.WaitForIdle();

		var box = checkBox.FindFirstDescendant<Rectangle>(x => x.Name == "CheckBoxBorder");
		Assert.IsNotNull(box, "The Simple CheckBox template must have a CheckBoxBorder rectangle.");

		// A quarter of the 16px box. At half (8) the box is a circle and reads as a RadioButton.
		Assert.AreEqual(4.0, box.RadiusX, 0.001);
		Assert.AreEqual(4.0, box.RadiusY, 0.001);
	}

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_CornerRadiusIsLarge_Then_ToggleSwitchTrackStaysAPill()
	{
		var (container, _) = CreateThemedContainer(cornerRadius: 10.0);
		var toggle = new ToggleSwitch { Style = (Style)container.Resources["SimpleToggleSwitchStyle"] };
		container.Children.Add(toggle);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(toggle);
		await UnitTestsUIContentHelper.WaitForIdle();

		var track = toggle.FindFirstDescendant<Rectangle>(x => x.Name == "OuterBorder");
		Assert.IsNotNull(track, "The Simple ToggleSwitch template must have an OuterBorder rectangle.");

		// Half the track height. Past it the Rectangle clamps X and Y apart and the pill becomes an ellipse.
		Assert.AreEqual(track.ActualHeight / 2, track.RadiusX, 0.001);
		Assert.AreEqual(track.ActualHeight / 2, track.RadiusY, 0.001);
	}

	// The icon buttons are fixed 40px circles at every DefaultCornerRadius. They used RadiusFull (9999),
	// which only draws a circle while the button is square: Uno and WinUI fit an oversized radius to each
	// edge apart, so it becomes half the width by half the height (unoplatform/Uno.Themes#1789).
	[TestMethod]
	[RunsOnUIThread]
	[DataRow("SimpleIconButtonStyle", 0.0)]
	[DataRow("SimpleIconButtonStyle", 4.0)]
	[DataRow("SimpleIconButtonStyle", 16.0)]
	[DataRow("SimpleIconToggleButtonStyle", 0.0)]
	[DataRow("SimpleIconToggleButtonStyle", 4.0)]
	[DataRow("SimpleIconToggleButtonStyle", 16.0)]
	public async Task When_IconButtonLoaded_Then_RadiusIsHalfItsSide(string styleKey, double baseRadius)
	{
		var (container, _) = CreateThemedContainer(cornerRadius: baseRadius);
		var style = (Style)container.Resources[styleKey];
		Control button = style.TargetType == typeof(ToggleButton)
			? new ToggleButton { Content = "+", Style = style }
			: new Button { Content = "+", Style = style };
		container.Children.Add(button);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(button);
		await UnitTestsUIContentHelper.WaitForIdle();

		Assert.AreEqual(40.0, button.ActualHeight, 0.001, $"{styleKey} is a fixed 40px square.");
		Assert.AreEqual(new CornerRadius(button.ActualHeight / 2), button.CornerRadius,
			$"{styleKey} at base={baseRadius}: a circle is half its side, not an unbounded radius.");
	}

	// ═══════════════════════════════════════════════════════════════════════
	// 8. DEFAULT SPACING — base unit; the density mode scales it (×0.75/×1/×1.25)
	// ═══════════════════════════════════════════════════════════════════════

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(6.0, "Space0", 0.0)]     // zero is always zero
	[DataRow(6.0, "Space050", 3.0)]   // base=6 × 0.5
	[DataRow(6.0, "Space100", 6.0)]   // base=6 × 1
	[DataRow(6.0, "Space400", 24.0)]  // base=6 × 4
	[DataRow(2.5, "Space200", 5.0)]   // fractional base
	[DataRow(0.0, "Space100", 0.0)]   // zero is a valid base
	public void When_DefaultSpacingSet_Then_SpaceTokenHasCorrectValue(
		double spacing, string tokenKey, double expected)
	{
		var (container, _) = CreateThemedContainer(Density.Regular, spacing: spacing);
		var actual = GetResource<double>(container, tokenKey);
		Assert.AreEqual(expected, actual, 0.001,
			$"{tokenKey} at DefaultSpacing={spacing}: expected {expected}, got {actual}");
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(Density.Compact, 6.0, 4.5)]  // 6 × 0.75
	[DataRow(Density.Regular, 6.0, 6.0)]  // 6 × 1
	[DataRow(Density.Comfy, 6.0, 7.5)]    // 6 × 1.25
	[DataRow(Density.Compact, 8.0, 6.0)]  // 8 × 0.75
	public void When_DefaultSpacingAndDensitySet_Then_TheyCompose(
		Density density, double spacing, double expectedBase)
	{
		// Density is a mode over the spacing base unit, not a competing setting:
		// effective base = DefaultSpacing × density factor.
		var (container, _) = CreateThemedContainer(density, spacing: spacing);
		Assert.AreEqual(expectedBase, GetResource<double>(container, "Space100"), 0.001);
		Assert.AreEqual(expectedBase * 2, GetResource<double>(container, "Space200"), 0.001);
	}

	[TestMethod]
	[RunsOnUIThread]
	public void When_DefaultSpacingSet_Then_ThicknessCompanionsDeriveFromIt()
	{
		var (container, _) = CreateThemedContainer(Density.Regular, spacing: 6.0);

		Assert.AreEqual(new Thickness(12), GetResource<Thickness>(container, "Space200Thickness"));
		Assert.AreEqual(new Thickness(6, 0, 6, 0), GetResource<Thickness>(container, "Space100HorizontalThickness"));
		Assert.AreEqual(new Thickness(0, 6, 0, 0), GetResource<Thickness>(container, "Space100TopThickness"));
	}

	[TestMethod]
	[RunsOnUIThread]
	public void When_DefaultSpacingChangedAtRuntime_Then_DensityModeStillApplies()
	{
		var (container, theme) = CreateThemedContainer(Density.Comfy);
		Assert.AreEqual(10.0, GetResource<double>(container, "Space100"), 0.001,
			"Default base (8) × Comfy (1.25) should be 10");

		theme.DefaultSpacing = 6.0;
		Assert.AreEqual(7.5, GetResource<double>(container, "Space100"), 0.001,
			"New base (6) × Comfy (1.25) should be 7.5");

		theme.DefaultSpacing = double.NaN;
		Assert.AreEqual(10.0, GetResource<double>(container, "Space100"), 0.001,
			"An invalid base (NaN) should restore the default base (8) × Comfy (1.25)");
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(double.NaN)]
	[DataRow(-1.0)]
	[DataRow(double.PositiveInfinity)]
	[DataRow(double.NegativeInfinity)]
	public void When_DefaultSpacingInvalid_Then_FallsBackToDefaultBase(double invalid)
	{
		var (container, _) = CreateThemedContainer(Density.Comfy, spacing: invalid);
		Assert.AreEqual(10.0, GetResource<double>(container, "Space100"), 0.001,
			$"DefaultSpacing={invalid} should fall back to the default base (8) × Comfy (1.25)");
	}

	[TestMethod]
	[RunsOnUIThread]
	public void When_DefaultSpacingChanges_Then_ShapeTokensAreUnaffected()
	{
		var (container, theme) = CreateThemedContainer(spacing: 6.0, cornerRadius: 4.0);
		Assert.AreEqual(8.0, GetResource<double>(container, "Radius200"), 0.001);

		theme.DefaultSpacing = 10.0;
		Assert.AreEqual(8.0, GetResource<double>(container, "Radius200"), 0.001);
	}

	[TestMethod]
	[RunsOnUIThread]
	public void When_DefaultSpacingSet_Then_FixedTokensAreConstant()
	{
		var (container, _) = CreateThemedContainer(spacing: 10.0);

		Assert.AreEqual(40.0, GetResource<double>(container, "ControlHeightMedium"), 0.001);
		Assert.AreEqual(24.0, GetResource<double>(container, "IconSizeMedium"), 0.001);
		Assert.AreEqual(48.0, GetResource<double>(container, "TouchTargetMinSize"), 0.001);
	}

	// ═══════════════════════════════════════════════════════════════════════
	// 9. VISUAL INTEGRATION — render actual controls, verify layout values
	// ═══════════════════════════════════════════════════════════════════════

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_SimpleButton_AtRegularDensity_Then_PaddingAndCornerRadiusAreCorrect()
	{
		var (container, _) = CreateThemedContainer(Density.Regular, cornerRadius: 4.0);

		var style = container.Resources["SimpleBaseButtonStyle"] as Style;
		Assert.IsNotNull(style, "SimpleBaseButtonStyle should exist");

		var button = new Button { Content = "Test", Style = style };
		container.Children.Add(button);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(button);
		await UnitTestsUIContentHelper.WaitForIdle();

		// Padding = SimpleSpace150Thickness = Space150Thickness = Thickness(12) at Regular (8×1.5=12)
		Assert.AreEqual(new Thickness(12), button.Padding,
			"Simple button Padding should be Space150Thickness (uniform 12) at Regular density");

		// CornerRadius = SimpleRadius200CornerRadius = Radius200CornerRadius = CornerRadius(8) at base=4
		Assert.AreEqual(new CornerRadius(8), button.CornerRadius,
			"Simple button CornerRadius should be Radius200CornerRadius (4×2=8)");
	}

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_SimpleButton_AtRegularDensity_Then_MinHeightMatchesToken()
	{
		var (container, _) = CreateThemedContainer(Density.Regular, cornerRadius: 4.0);

		var style = container.Resources["SimpleBaseButtonStyle"] as Style;
		Assert.IsNotNull(style, "SimpleBaseButtonStyle should exist");

		var button = new Button { Content = "Height", Style = style };
		container.Children.Add(button);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(button);
		await UnitTestsUIContentHelper.WaitForIdle();

		// MinHeight = ControlHeightMedium = 40
		Assert.AreEqual(40.0, button.MinHeight, 0.001,
			"Simple button MinHeight should be ControlHeightMedium (40)");
	}

	// ═══════════════════════════════════════════════════════════════════════
	// 10. RUNTIME SEAM — the scale measures move controls, not only tokens.
	// Regenerated Space*/Radius* keys reach a control only if its style reads them through
	// {ThemeResource}; a {StaticResource} setter snapshots the value at parse time. Asserted on
	// the application theme (the scope a designer edits), restored in finally.
	// ═══════════════════════════════════════════════════════════════════════

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_ScaleMeasuresChangeAtRuntime_Then_RealizedButtonFollows()
	{
		var theme = SemanticThemeHelper.GetTheme();
		Assert.IsNotNull(theme, "The Simple sample app must have a BaseTheme in its application resources.");

		var originalSpacing = theme.DefaultSpacing;
		var originalRadius = theme.DefaultCornerRadius;
		var originalDensity = theme.DefaultDensity;

		var root = new Grid();
		var button = new Button
		{
			Content = "probe",
			Style = (Style)Application.Current.Resources["SimpleFilledButtonStyle"],
		};
		root.Children.Add(button);

		UnitTestsUIContentHelper.Content = root;
		await UnitTestsUIContentHelper.WaitForLoaded(button);
		await UnitTestsUIContentHelper.WaitForIdle();

		try
		{
			// Padding = Space150Thickness, CornerRadius = Radius200CornerRadius at the app's defaults.
			var paddingBefore = button.Padding;
			var radiusBefore = button.CornerRadius;

			theme.DefaultSpacing = 10;          // Space150 = 15 at Regular
			theme.DefaultCornerRadius = 1;      // Radius200 = 2
			theme.DefaultDensity = Density.Compact; // Space150 = 10 × 0.75 × 1.5 = 11.25

			// Setters re-resolve on a theme-change pass — the public route to content already realized.
			root.RequestedTheme = ElementTheme.Light;
			await UnitTestsUIContentHelper.WaitForIdle();
			root.RequestedTheme = ElementTheme.Dark;
			await UnitTestsUIContentHelper.WaitForIdle();

			Assert.AreEqual(new Thickness(11.25), button.Padding,
				$"A realized button must re-resolve Space150Thickness after the spacing changes (was {paddingBefore}).");
			Assert.AreEqual(new CornerRadius(2), button.CornerRadius,
				$"A realized button must re-resolve Radius200CornerRadius after the radius changes (was {radiusBefore}).");

			// A control created after the change picks the new scale up without any pass.
			var later = new Button
			{
				Content = "later",
				Style = (Style)Application.Current.Resources["SimpleFilledButtonStyle"],
			};
			root.Children.Add(later);
			await UnitTestsUIContentHelper.WaitForLoaded(later);
			await UnitTestsUIContentHelper.WaitForIdle();

			Assert.AreEqual(new Thickness(11.25), later.Padding, "A button created after the change must use the new spacing.");
			Assert.AreEqual(new CornerRadius(2), later.CornerRadius, "A button created after the change must use the new radius.");
		}
		finally
		{
			theme.DefaultSpacing = originalSpacing;
			theme.DefaultCornerRadius = originalRadius;
			theme.DefaultDensity = originalDensity;
			root.RequestedTheme = ElementTheme.Default;
			UnitTestsUIContentHelper.Content = null;
		}
	}

	// ═══════════════════════════════════════════════════════════════════════
	// CONTROL SIZES — spacing tokens are for padding, gaps and margins only
	// ═══════════════════════════════════════════════════════════════════════

	[TestMethod]
	[RunsOnUIThread]
	[DataRow("SimpleCheckBoxSize", 16.0)]
	[DataRow("SimpleRadioButtonSize", 16.0)]
	[DataRow("SimpleRadioButtonDotSize", 8.0)]
	[DataRow("SliderThumbWidth", 16.0)]
	[DataRow("SliderThumbHeight", 16.0)]
	[DataRow("SliderTrackThickness", 4.0)]
	[DataRow("SliderFillThickness", 8.0)]
	[DataRow("SimpleToggleSwitchThumbSize", 16.0)]
	[DataRow("SimpleExpanderMinHeight", 48.0)]
	[DataRow("SimpleExpanderChevronGlyphSize", 12.0)]
	[DataRow("SimpleProgressBarHeight", 4.0)]
	public void When_DefaultSpacingChanges_Then_ControlSizeKeysStayFixed(string key, double expected)
	{
		foreach (var spacing in new[] { 0.0, double.NaN, 64.0 })
		{
			var theme = new SimpleTheme { DefaultSpacing = spacing };
			var container = new Grid();
			container.Resources.MergedDictionaries.Add(theme);

			Assert.AreEqual(expected, GetResource<double>(container, key), 0.001,
				$"{key} must not follow DefaultSpacing (DefaultSpacing={spacing})");
		}
	}

	// ═══════════════════════════════════════════════════════════════════════
	// LAYER REUSE — a rebuild regenerates only the layers whose input changed (#1786)
	// ═══════════════════════════════════════════════════════════════════════

	/// <summary>The generated layer of <paramref name="theme"/> declaring <paramref name="tokenKey"/>.</summary>
	private static ResourceDictionary FindTokenLayer(SimpleTheme theme, string tokenKey)
	{
		foreach (var merged in theme.MergedDictionaries)
		{
			if (merged.ThemeDictionaries.TryGetValue("Default", out var themed)
				&& themed is ResourceDictionary dictionary
				&& dictionary.ContainsKey(tokenKey))
			{
				return merged;
			}
		}

		Assert.Fail($"No generated layer declares '{tokenKey}'");
		return null!;
	}

	[TestMethod]
	[RunsOnUIThread]
	public void When_ColorsChange_Then_TokenLayersAreReused()
	{
		// Arrange
		var theme = new SimpleTheme();
		var spacing = FindTokenLayer(theme, "Space100");
		var shape = FindTokenLayer(theme, "Radius100");
		var cappedRadii = FindTokenLayer(theme, "SimpleShapeControl");
		var density = FindTokenLayer(theme, "TouchTargetMinSize");

		// Act: the usual App.xaml shape assigns Colors after construction, then a seed changes.
		theme.Colors = new ThemeColors { PrimarySeed = Microsoft.UI.Colors.Purple };
		theme.Colors.PrimarySeed = Microsoft.UI.Colors.Teal;

		// Assert
		Assert.AreSame(spacing, FindTokenLayer(theme, "Space100"), "A color change must not regenerate the spacing scale");
		Assert.AreSame(shape, FindTokenLayer(theme, "Radius100"), "A color change must not regenerate the shape scale");
		Assert.AreSame(cappedRadii, FindTokenLayer(theme, "SimpleShapeControl"), "A color change must not regenerate the capped radii");
		Assert.AreSame(density, FindTokenLayer(theme, "TouchTargetMinSize"), "A color change must not regenerate the density tokens");
	}

	[TestMethod]
	[RunsOnUIThread]
	public void When_ATokenInputChanges_Then_OnlyItsLayerIsRegenerated()
	{
		// Arrange
		var (container, theme) = CreateThemedContainer();
		var spacing = FindTokenLayer(theme, "Space100");
		var shape = FindTokenLayer(theme, "Radius100");

		// Act
		theme.DefaultSpacing = 6;

		// Assert
		Assert.AreNotSame(spacing, FindTokenLayer(theme, "Space100"), "A new DefaultSpacing must regenerate the spacing scale");
		Assert.AreEqual(6.0, GetResource<double>(container, "Space100"), 0.001);
		Assert.AreSame(shape, FindTokenLayer(theme, "Radius100"), "A spacing change must not regenerate the shape scale");

		// Act: density shares the spacing layer; radius drives the shape scale and the capped radii.
		spacing = FindTokenLayer(theme, "Space100");
		theme.DefaultDensity = Density.Compact;
		theme.DefaultCornerRadius = 8;

		// Assert
		Assert.AreNotSame(spacing, FindTokenLayer(theme, "Space100"), "A new DefaultDensity must regenerate the spacing scale");
		Assert.AreEqual(4.5, GetResource<double>(container, "Space100"), 0.001);
		Assert.AreNotSame(shape, FindTokenLayer(theme, "Radius100"), "A new DefaultCornerRadius must regenerate the shape scale");
		Assert.AreEqual(8.0, GetResource<double>(container, "Radius100"), 0.001);
		Assert.AreEqual(10.0, GetResource<double>(container, "SimpleShapeControl"), 0.001,
			"The capped radii must be regenerated with the shape scale (min(8 × 2, 10))");
	}

	[TestMethod]
	[RunsOnUIThread]
	public void When_FontFamilyIsSet_Then_TypefaceLayerIsReusedUntilItChanges()
	{
		// Arrange
		var chosen = new FontFamily("Segoe UI");
		var theme = new SimpleTheme { DefaultFontFamily = chosen };
		var typefaces = FindTypefaceLayer(theme, "BodySmallFontFamily", chosen);
		var aliases = FindTypefaceLayer(theme, "SimpleButtonFontFamily", chosen);

		// Act
		theme.Colors = new ThemeColors { PrimarySeed = Microsoft.UI.Colors.Purple };

		// Assert
		Assert.AreSame(typefaces, FindTypefaceLayer(theme, "BodySmallFontFamily", chosen), "A color change must not regenerate the typeface scale");
		Assert.AreSame(aliases, FindTypefaceLayer(theme, "SimpleButtonFontFamily", chosen), "A color change must not regenerate the typeface aliases");

		// Act
		var other = new FontFamily("Arial");
		theme.DefaultFontFamily = other;

		// Assert
		Assert.AreNotSame(typefaces, FindTypefaceLayer(theme, "BodySmallFontFamily", other), "A new DefaultFontFamily must regenerate the typeface scale");
		Assert.AreNotSame(aliases, FindTypefaceLayer(theme, "SimpleButtonFontFamily", other), "A new DefaultFontFamily must regenerate the typeface aliases");
	}

	// The theme's own Fonts.xaml declares the same keys, so the generated layer is told apart by
	// the family instance it carries.
	private static ResourceDictionary FindTypefaceLayer(SimpleTheme theme, string key, FontFamily family)
	{
		foreach (var merged in theme.MergedDictionaries)
		{
			if (merged.ThemeDictionaries.TryGetValue("Default", out var themed)
				&& themed is ResourceDictionary dictionary
				&& dictionary.TryGetValue(key, out var value)
				&& ReferenceEquals(value, family))
			{
				return merged;
			}
		}

		Assert.Fail($"No generated layer sets '{key}' to the theme's font family");
		return null!;
	}
}

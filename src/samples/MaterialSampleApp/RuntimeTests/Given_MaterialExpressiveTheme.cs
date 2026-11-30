#nullable enable

using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Uno.Material;
using Uno.Themes.Samples.Helpers;
using Uno.UI.RuntimeTests;

namespace Uno.Themes.Samples.RuntimeTests;

/// <summary>
/// Verifies the Material v3 opt-in: <see cref="MaterialExpressiveTheme"/> loads the v3 style set and
/// its semantic aliases, while <see cref="MaterialTheme"/> stays on v2.
/// </summary>
[TestClass]
public class Given_MaterialExpressiveTheme
{
	[TestMethod]
	[RunsOnUIThread]
	[DataRow(false, "v2")]
	[DataRow(true, "v3")]
	public void When_ThemeCreated_Then_ItLoadsItsVersionStyleSet(bool isExpressive, string version)
	{
		MaterialTheme theme = isExpressive ? new MaterialExpressiveTheme() : new MaterialTheme();

		StringAssert.EndsWith(theme.Source?.OriginalString, $"/Generated/mergedpages.{version}.xaml");
		Assert.IsTrue(
			theme.MergedDictionaries.OfType<SemanticResources>()
				.Any(d => d.Source?.OriginalString.EndsWith($"/Styles/Controls/{version}/SemanticStyles.xaml") == true),
			$"The {version} semantic aliases should be merged as SemanticResources");
	}

	[TestMethod]
	[RunsOnUIThread]
	public void When_ExpressiveThemeCreated_Then_GeneratedMotionTokensResolve()
	{
		// Generated from the Material tokens by build/material-tokens (Styles/Application/v3/Tokens/Motion.xaml).
		var theme = new MaterialExpressiveTheme();

		Assert.IsTrue(theme.TryGetValue("MaterialMotionDurationShort1", out var duration), "MaterialMotionDurationShort1 should resolve");
		Assert.AreEqual(TimeSpan.FromMilliseconds(50), ((Duration)duration).TimeSpan);
		Assert.IsTrue(theme.TryGetValue("MaterialMotionEasingEmphasizedDecelerateKeySpline", out var easing), "MaterialMotionEasingEmphasizedDecelerateKeySpline should resolve");
		Assert.AreEqual("0.05,0.7,0.1,1", easing);
		Assert.IsTrue(theme.TryGetValue("MaterialMotionSpringExpressiveFastSpatialDamping", out var damping), "MaterialMotionSpringExpressiveFastSpatialDamping should resolve");
		Assert.AreEqual(0.6, (double)damping, 1e-9);
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(false, 0.08, 0.12, 0.12, 0.16, 0.32)]
	[DataRow(true, 0.08, 0.10, 0.10, 0.16, 0.38)]
	public void When_ThemeCreated_Then_StateOpacitiesFollowItsVersion(
		bool isExpressive, double hover, double focused, double pressed, double dragged, double low)
	{
		// v3 takes M3's state-layer opacities (focus and pressed 0.10) and its disabled-content
		// opacity (0.38) from Styles/Application/v3/Tokens/StateLayers.xaml; v2 keeps its own.
		MaterialTheme theme = isExpressive ? new MaterialExpressiveTheme() : new MaterialTheme();
		var container = new Grid();
		container.Resources.MergedDictionaries.Add(theme);

		foreach (var (state, expected) in new[] { ("Hover", hover), ("Focused", focused), ("Pressed", pressed), ("Dragged", dragged), ("Low", low) })
		{
			Assert.IsTrue(container.Resources.TryGetValue($"{state}Opacity", out var opacity), $"{state}Opacity should resolve");
			Assert.AreEqual(expected, (double)opacity, 1e-9, $"{state}Opacity");

			// The brushes are written from the color layers, not from the resource above, so both must agree.
			Assert.IsTrue(container.Resources.TryGetValue($"OnSurface{state}Brush", out var brush), $"OnSurface{state}Brush should resolve");
			Assert.AreEqual(expected, ((SolidColorBrush)brush).Opacity, 1e-9, $"OnSurface{state}Brush");
		}
	}

	[TestMethod]
	[RunsOnUIThread]
	public void When_ExpressiveThemeHasColorOverride_Then_ItBeatsTheV3Opacities()
	{
		// The v3 opacities are a palette layer under the constructor override, not merged into it.
		var theme = new MaterialExpressiveTheme(colorOverride: new ResourceDictionary { ["PressedOpacity"] = 0.2 });
		var container = new Grid();
		container.Resources.MergedDictionaries.Add(theme);

		Assert.AreEqual(0.2, (double)container.Resources["PressedOpacity"], 1e-9, "PressedOpacity");
		Assert.AreEqual(0.2, ((SolidColorBrush)container.Resources["PrimaryPressedBrush"]).Opacity, 1e-9, "PrimaryPressedBrush");
		Assert.AreEqual(0.10, (double)container.Resources["FocusedOpacity"], 1e-9, "An opacity the override leaves alone keeps its v3 value.");
	}

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_CheckBoxIsDisabled_Then_ItsLabelUsesTheVersionDisabledContentOpacity()
	{
		// The disabled-foreground key is a StaticResource alias, which resolves against the app's
		// theme, so this asserts against the version the head runs (both CI legs run it).
		var checkBox = new CheckBox { Content = "Disabled", IsEnabled = false };
		UnitTestsUIContentHelper.Content = checkBox;
		await UnitTestsUIContentHelper.WaitForLoaded(checkBox);
		await UnitTestsUIContentHelper.WaitForIdle();

		var presenter = checkBox.FindFirstDescendant<ContentPresenter>(p => p.Name == "ContentPresenter");
		Assert.IsNotNull(presenter, "The CheckBox template should have a ContentPresenter part");

		var foreground = presenter.Foreground as SolidColorBrush;
		Assert.IsNotNull(foreground, "The disabled label should be painted with a SolidColorBrush");
		Assert.AreEqual(MaterialThemeVersion.IsExpressive ? 0.38 : 0.32, foreground.Opacity, 1e-9,
			$"Disabled CheckBox label opacity (v{(MaterialThemeVersion.IsExpressive ? 3 : 2)})");
	}

	[TestMethod]
	[RunsOnUIThread]
	public void When_ExpressiveThemeCreated_Then_GeneratedElevationLevelsResolve()
	{
		var theme = new MaterialExpressiveTheme();

		foreach (var (level, dp) in new[] { (0, 0.0), (1, 1.0), (2, 3.0), (3, 6.0), (4, 8.0), (5, 12.0) })
		{
			Assert.IsTrue(theme.TryGetValue($"MaterialElevationLevel{level}", out var value), $"MaterialElevationLevel{level} should resolve");
			Assert.AreEqual(dp, (double)value, 1e-9, $"MaterialElevationLevel{level}");
		}
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow("MaterialTitleMediumEmphasized", 16.0, 700)]
	[DataRow("MaterialBodyLargeEmphasized", 16.0, 500)]
	public async Task When_EmphasizedTextStyleApplied_Then_ItKeepsTheRoleSizeAtTheHeavierWeight(string styleKey, double size, int weight)
	{
		var container = new Grid();
		container.Resources.MergedDictionaries.Add(new MaterialExpressiveTheme());
		var text = new TextBlock { Text = "Emphasized", Style = (Style)container.Resources[styleKey] };
		container.Children.Add(text);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(text);

		Assert.AreEqual(size, text.FontSize, 1e-9, $"{styleKey} FontSize");
		Assert.AreEqual(weight, (int)text.FontWeight.Weight, $"{styleKey} FontWeight");
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow("MaterialContentDialogBackground", "SurfaceContainerHighColor")]
	[DataRow("DatePickerFlyoutPresenterBackground", "SurfaceContainerHighColor")]
	[DataRow("FabSurfaceBackground", "SurfaceContainerHighColor")]
	[DataRow("ComboBoxDropDownBackground", "SurfaceContainerColor")]
	[DataRow("NavigationViewPaneBackground", "SurfaceContainerLowColor")]
	[DataRow("CalendarDatePickerBackground", "SurfaceContainerHighestColor")]
	[DataRow("ProgressBarBackground", "SecondaryContainerColor")]
	[DataRow("SliderTrackFill", "SecondaryContainerColor")]
	[DataRow("MaterialContentDialogSmokeLayerBackground", "ScrimColor")]
	public void When_ExpressiveThemeCreated_Then_SurfacesUseTheirM3ContainerRole(string key, string role)
	{
		// The container roles have the same values in v2 and v3, so a container-scoped v3 theme is valid on both CI legs.
		var container = new Grid();
		container.Resources.MergedDictionaries.Add(new MaterialExpressiveTheme());

		Assert.IsTrue(container.Resources.TryGetValue(key, out var brush), $"{key} should resolve");
		Assert.AreEqual((Windows.UI.Color)container.Resources[role], ((SolidColorBrush)brush).Color, $"{key} should use {role}");
	}

	[TestMethod]
	[RunsOnUIThread]
	public void When_ExpressiveThemeCreated_Then_TheDialogScrimIs32Percent()
	{
		var theme = new MaterialExpressiveTheme();

		Assert.IsTrue(theme.TryGetValue("MaterialContentDialogSmokeLayerOpacity", out var opacity), "The v3 dialog scrim opacity should resolve");
		Assert.AreEqual(0.32, (double)opacity, 1e-9);
	}

	[TestMethod]
	[RunsOnUIThread]
	public void When_HeadStarted_Then_AppThemeMatchesSelectedVersion()
	{
		// Guards the CI leg that runs this suite on v3: if the version selection stopped reaching the
		// app theme, every app-level test would silently run on v2 again.
		var theme = SampleThemeHelper.GetTheme();

		Assert.IsInstanceOfType<MaterialTheme>(theme);
		Assert.AreEqual(
			MaterialThemeVersion.IsExpressive,
			theme is MaterialExpressiveTheme,
			$"{MaterialThemeVersion.EnvironmentVariable}={Environment.GetEnvironmentVariable(MaterialThemeVersion.EnvironmentVariable)} but the app theme is {theme?.GetType().Name}");
	}
}

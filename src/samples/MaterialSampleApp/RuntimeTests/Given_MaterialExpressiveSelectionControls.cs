#nullable enable

using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Uno.Material;
using Uno.Themes.Samples.Helpers;
using Uno.UI.RuntimeTests;
using Windows.UI;

namespace Uno.Themes.Samples.RuntimeTests;

/// <summary>
/// Verifies the Material 3 Expressive ToggleSwitch and CheckBox of the v3 style set. The color keys are
/// StaticResource aliases, which resolve against the app's theme, so each test asserts the version the
/// head runs (both CI legs run them).
/// </summary>
[TestClass]
public class Given_MaterialExpressiveSelectionControls
{
	[TestMethod]
	[RunsOnUIThread]
	public async Task When_ToggleSwitchIsOff_Then_ItUsesTheVersionTrackAndHandle()
	{
		var toggle = new ToggleSwitch();
		UnitTestsUIContentHelper.Content = toggle;
		await UnitTestsUIContentHelper.WaitForLoaded(toggle);
		await UnitTestsUIContentHelper.WaitForIdle();

		var track = toggle.FindFirstDescendant<Rectangle>(r => r.Name == "OuterBorder");
		var handle = toggle.FindFirstDescendant<Ellipse>(e => e.Name == "KnobOff");
		Assert.IsNotNull(track, "The template should have an OuterBorder track");
		Assert.IsNotNull(handle, "The template should have a KnobOff handle");

		var v3 = MaterialThemeVersion.IsExpressive;
		AssertColor(v3 ? "SurfaceContainerHighestColor" : "SurfaceVariantColor", track.Fill, "unselected track");
		AssertColor(v3 ? "OutlineColor" : "OnSurfaceVariantColor", handle.Fill, "unselected handle");

		// md.comp.switch: 52 x 32 track, 16 unselected handle.
		Assert.AreEqual(52, track.ActualWidth, 0.5, "track width");
		Assert.AreEqual(32, track.ActualHeight, 0.5, "track height");
		Assert.AreEqual(16, handle.ActualWidth, 0.5, "unselected handle size");
	}

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_CheckedCheckBoxIsDisabled_Then_ItsGlyphUsesTheVersionColor()
	{
		var checkBox = new CheckBox { IsChecked = true, IsEnabled = false };
		UnitTestsUIContentHelper.Content = checkBox;
		await UnitTestsUIContentHelper.WaitForLoaded(checkBox);
		await UnitTestsUIContentHelper.WaitForIdle();

		var glyph = checkBox.FindFirstDescendant<Microsoft.UI.Xaml.Shapes.Path>(p => p.Name == "CheckGlyph");
		Assert.IsNotNull(glyph, "The template should have a CheckGlyph");
		AssertColor(MaterialThemeVersion.IsExpressive ? "SurfaceColor" : "OnPrimaryColor", glyph.Fill, "disabled check glyph");

		// md.comp.checkbox: 18px box with a 2px corner.
		var box = checkBox.FindFirstDescendant<Grid>(g => g.Name == "BackgroundBorder");
		Assert.IsNotNull(box, "The template should have a BackgroundBorder");
		Assert.AreEqual(18, box.ActualWidth, 0.5, "box size");
		Assert.AreEqual(new CornerRadius(2), checkBox.CornerRadius, "box corner");
	}

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_SliderRendered_Then_ItIsTheExpressiveSlider()
	{
		// md.comp.slider: 16px tracks, a 4 x 44 handle with a 6px gap on each side, a 4px stop indicator.
		var host = new StackPanel { Width = 300 };
		host.Resources.MergedDictionaries.Add(new MaterialExpressiveTheme());
		var slider = new Slider { Minimum = 0, Maximum = 100, Value = 50, Style = (Style)host.Resources["MaterialSliderStyle"] };
		host.Children.Add(slider);

		UnitTestsUIContentHelper.Content = host;
		await UnitTestsUIContentHelper.WaitForLoaded(slider);
		await UnitTestsUIContentHelper.WaitForIdle();

		FrameworkElement Part(string name) => slider.FindFirstDescendant<FrameworkElement>(e => e.Name == name)
			?? throw new AssertFailedException($"The Slider template should have a {name} part");
		double Left(FrameworkElement e) => e.TransformToVisual(slider).TransformPoint(default).X;

		var active = Part("HorizontalActiveTrack");
		var inactive = Part("HorizontalInactiveTrack");
		var thumb = Part("HorizontalThumb");
		var handle = thumb.FindFirstDescendant<Border>(b => b.Name == "Handle");
		Assert.IsNotNull(handle, "The thumb template should have a Handle");

		Assert.AreEqual(44, Part("HorizontalTemplate").ActualHeight, 0.5, "slider height");
		Assert.AreEqual(16, active.ActualHeight, 0.5, "active track height");
		Assert.AreEqual(16, inactive.ActualHeight, 0.5, "inactive track height");
		Assert.AreEqual(4, handle.ActualWidth, 0.5, "handle width");
		Assert.AreEqual(44, handle.ActualHeight, 0.5, "handle height");
		Assert.AreEqual(6, Left(handle) - (Left(active) + active.ActualWidth), 0.5, "gap before the handle");
		Assert.AreEqual(6, Left(inactive) - (Left(handle) + handle.ActualWidth), 0.5, "gap after the handle");
		Assert.AreEqual(4, Part("HorizontalStopIndicator").ActualWidth, 0.5, "stop indicator size");

		// SecondaryContainer has the same value in v2 and v3, so a container-scoped v3 theme is valid on both CI legs.
		Assert.AreEqual((Color)host.Resources["SecondaryContainerColor"], ((SolidColorBrush)((Border)inactive).Background).Color, "inactive track");
	}

	private static void AssertColor(string roleKey, Brush? actual, string what)
	{
		var brush = actual as SolidColorBrush;
		Assert.IsNotNull(brush, $"The {what} should be a SolidColorBrush");
		Assert.AreEqual((Color)Application.Current.Resources[roleKey], brush.Color, $"The {what} should be {roleKey}");
	}
}

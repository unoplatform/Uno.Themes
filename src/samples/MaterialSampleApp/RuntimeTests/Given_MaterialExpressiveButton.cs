#nullable enable

using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Uno.Material;
using Uno.Themes.Samples.Helpers;
using Uno.UI.RuntimeTests;
using Windows.UI;

namespace Uno.Themes.Samples.RuntimeTests;

/// <summary>
/// Verifies the Material 3 Expressive buttons of the v3 style set: the XSmall to XLarge sizes, the
/// square shape, and the Expressive colors. Expected values are the <c>md.comp.button.*</c> tokens.
/// </summary>
[TestClass]
public class Given_MaterialExpressiveButton
{
	[TestMethod]
	[RunsOnUIThread]
	[DataRow("XSmall", 32.0, 12.0, 16.0, 20.0, 4.0, 14.0)]
	[DataRow("Small", 40.0, 16.0, 20.0, 20.0, 8.0, 14.0)]
	[DataRow("Medium", 56.0, 24.0, 28.0, 24.0, 8.0, 16.0)]
	[DataRow("Large", 96.0, 48.0, 48.0, 32.0, 12.0, 24.0)]
	[DataRow("XLarge", 136.0, 64.0, 68.0, 40.0, 16.0, 32.0)]
	public async Task When_SizeStyleApplied_Then_TheButtonRendersThatSize(
		string size, double height, double padding, double radius, double iconSize, double iconSpacing, double fontSize)
	{
		var container = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left };
		container.Resources.MergedDictionaries.Add(new MaterialExpressiveTheme());
		var button = new Button { Content = "Label", Style = (Style)container.Resources[$"MaterialFilledButton{size}Style"] };
		ControlExtensions.SetIcon(button, new SymbolIcon(Symbol.Add));
		container.Children.Add(button);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(button);
		await UnitTestsUIContentHelper.WaitForIdle();

		Assert.AreEqual(height, button.ActualHeight, 0.5, $"{size} height");
		Assert.AreEqual(new Thickness(padding, 0, padding, 0), button.Padding, $"{size} padding");
		Assert.AreEqual(new CornerRadius(radius), button.CornerRadius, $"{size} corner radius (round: half the height)");
		Assert.AreEqual(fontSize, button.FontSize, 1e-9, $"{size} label size");

		var icon = button.FindFirstDescendant<Viewbox>(v => v.Name == "IconViewbox");
		Assert.IsNotNull(icon, "The template should host the icon in IconViewbox");
		Assert.AreEqual(iconSize, icon.ActualWidth, 0.5, $"{size} icon size");

		var spacer = button.FindFirstDescendant<Border>(b => b.Name == "IconSpacer");
		Assert.IsNotNull(spacer, "The template should have an IconSpacer");
		Assert.AreEqual(iconSpacing, spacer.ActualWidth, 0.5, $"{size} icon-label space");
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow("XSmall", 12.0)]
	[DataRow("Small", 12.0)]
	[DataRow("Medium", 16.0)]
	[DataRow("Large", 28.0)]
	[DataRow("XLarge", 28.0)]
	public void When_SquareShapeRequested_Then_EachSizeHasItsM3Corner(string size, double radius)
	{
		var theme = new MaterialExpressiveTheme();

		Assert.IsTrue(theme.TryGetValue($"MaterialShapeButton{size}SquareCornerRadius", out var value), $"{size} square radius should resolve");
		Assert.AreEqual(new CornerRadius(radius), (CornerRadius)value);
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow("OutlinedButtonStyle", "Foreground", "OnSurfaceVariantColor", "PrimaryColor")]
	[DataRow("OutlinedButtonStyle", "BorderBrush", "OutlineVariantColor", "OutlineColor")]
	[DataRow("ElevatedButtonStyle", "Background", "SurfaceContainerLowColor", "SurfaceColor")]
	[DataRow("FilledButtonStyle", "Background", "PrimaryColor", "PrimaryColor")]
	public async Task When_ButtonRendered_Then_ItUsesTheVersionColors(string styleKey, string property, string v3Color, string v2Color)
	{
		// The lightweight color keys are StaticResource aliases, which resolve against the app's theme,
		// so this asserts the version the head runs (both CI legs run it).
		var button = new Button { Content = "Label", Style = (Style)Application.Current.Resources[styleKey] };
		UnitTestsUIContentHelper.Content = button;
		await UnitTestsUIContentHelper.WaitForLoaded(button);
		await UnitTestsUIContentHelper.WaitForIdle();

		var brush = property switch
		{
			"Foreground" => button.Foreground,
			"BorderBrush" => button.BorderBrush,
			_ => button.Background,
		} as SolidColorBrush;
		Assert.IsNotNull(brush, $"{styleKey} {property} should be a SolidColorBrush");

		var expectedKey = MaterialThemeVersion.IsExpressive ? v3Color : v2Color;
		Assert.AreEqual((Color)Application.Current.Resources[expectedKey], brush.Color, $"{styleKey} {property} should be {expectedKey}");
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow("XSmall", 32.0, 20.0, 16.0)]
	[DataRow("Small", 40.0, 24.0, 20.0)]
	[DataRow("Medium", 56.0, 24.0, 28.0)]
	[DataRow("Large", 96.0, 32.0, 48.0)]
	[DataRow("XLarge", 136.0, 40.0, 68.0)]
	public async Task When_IconButtonSizeApplied_Then_ItRendersThatSize(string size, double container, double iconSize, double radius)
	{
		var host = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left };
		host.Resources.MergedDictionaries.Add(new MaterialExpressiveTheme());
		var button = new Button { Content = new SymbolIcon(Symbol.Add), Style = (Style)host.Resources[$"MaterialFilledIconButton{size}Style"] };
		host.Children.Add(button);

		UnitTestsUIContentHelper.Content = host;
		await UnitTestsUIContentHelper.WaitForLoaded(button);
		await UnitTestsUIContentHelper.WaitForIdle();

		Assert.AreEqual(container, button.ActualWidth, 0.5, $"{size} width (default width equals the height)");
		Assert.AreEqual(container, button.ActualHeight, 0.5, $"{size} height");
		Assert.AreEqual(new CornerRadius(radius), button.CornerRadius, $"{size} corner radius");

		var icon = button.FindFirstDescendant<Viewbox>(v => v.Name == "IconViewbox");
		Assert.IsNotNull(icon, "The template should host the icon in IconViewbox");
		Assert.AreEqual(iconSize, icon.ActualWidth, 0.5, $"{size} icon size");
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow("Filled", "PrimaryColor", "OnPrimaryColor", null)]
	[DataRow("FilledTonal", "SecondaryContainerColor", "OnSecondaryContainerColor", null)]
	[DataRow("Outlined", null, null, "OutlineVariantColor")]
	public async Task When_IconButtonKindRendered_Then_ItUsesItsM3Colors(string kind, string? container, string? icon, string? outline)
	{
		// These roles have the same values in v2 and v3, so a container-scoped v3 theme is valid on both CI legs.
		var host = new StackPanel();
		host.Resources.MergedDictionaries.Add(new MaterialExpressiveTheme());
		var button = new Button { Content = new SymbolIcon(Symbol.Add), Style = (Style)host.Resources[$"Material{kind}IconButtonStyle"] };
		host.Children.Add(button);

		UnitTestsUIContentHelper.Content = host;
		await UnitTestsUIContentHelper.WaitForLoaded(button);
		await UnitTestsUIContentHelper.WaitForIdle();

		Color Role(string key) => (Color)host.Resources[key];
		if (container is not null)
		{
			Assert.AreEqual(Role(container), ((SolidColorBrush)button.Background).Color, $"{kind} container");
		}
		if (icon is not null)
		{
			Assert.AreEqual(Role(icon), ((SolidColorBrush)button.Foreground).Color, $"{kind} icon");
		}
		if (outline is not null)
		{
			Assert.AreEqual(Role(outline), ((SolidColorBrush)button.BorderBrush).Color, $"{kind} outline");
			Assert.AreEqual(new Thickness(1), button.BorderThickness, $"{kind} outline width");
		}
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow("MaterialSmallFabStyle", 40.0, 24.0, 12.0)]
	[DataRow("MaterialFabStyle", 56.0, 24.0, 16.0)]
	[DataRow("MaterialMediumFabStyle", 80.0, 28.0, 20.0)]
	[DataRow("MaterialLargeFabStyle", 96.0, 36.0, 28.0)]
	public async Task When_FabSizeApplied_Then_ItRendersTheM3Size(string styleKey, double container, double icon, double radius)
	{
		var host = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left };
		host.Resources.MergedDictionaries.Add(new MaterialExpressiveTheme());
		var fab = new Button { Style = (Style)host.Resources[styleKey] };
		ControlExtensions.SetIcon(fab, new SymbolIcon(Symbol.Add));
		host.Children.Add(fab);

		UnitTestsUIContentHelper.Content = host;
		await UnitTestsUIContentHelper.WaitForLoaded(fab);
		await UnitTestsUIContentHelper.WaitForIdle();

		// The ElevatedView around the container reserves room for the shadow, so measure the container itself.
		var root = fab.FindFirstDescendant<Grid>(g => g.Name == "Root");
		Assert.IsNotNull(root, "The FAB template should have a Root container");
		Assert.AreEqual(container, root.ActualWidth, 0.5, $"{styleKey} width");
		Assert.AreEqual(container, root.ActualHeight, 0.5, $"{styleKey} height");
		Assert.AreEqual(icon, ControlExtensions.GetIconWidth(fab), 1e-9, $"{styleKey} icon size");
		Assert.AreEqual(new CornerRadius(radius), fab.CornerRadius, $"{styleKey} corner radius");
	}

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_OutlinedButtonIsDisabled_Then_ItKeepsItsOutline()
	{
		var button = new Button { Content = "Label", IsEnabled = false, Style = (Style)Application.Current.Resources["OutlinedButtonStyle"] };
		UnitTestsUIContentHelper.Content = button;
		await UnitTestsUIContentHelper.WaitForLoaded(button);
		await UnitTestsUIContentHelper.WaitForIdle();

		var root = button.FindFirstDescendant<Grid>(g => g.Name == "Root");
		Assert.IsNotNull(root, "The template should have a Root part");

		var border = root.BorderBrush as SolidColorBrush;
		Assert.IsNotNull(border, "The disabled outline should be a SolidColorBrush");
		Assert.IsTrue(border.Color.A * border.Opacity > 0, "A disabled outlined button must keep a visible outline.");
		if (MaterialThemeVersion.IsExpressive)
		{
			Assert.AreEqual((Color)Application.Current.Resources["OutlineVariantColor"], border.Color, "v3 disabled outline is OutlineVariant");
		}
	}

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_FilledButtonIsDisabled_Then_ItsLabelUsesTheVersionDisabledContentOpacity()
	{
		var button = new Button { Content = "Label", IsEnabled = false, Style = (Style)Application.Current.Resources["FilledButtonStyle"] };
		UnitTestsUIContentHelper.Content = button;
		await UnitTestsUIContentHelper.WaitForLoaded(button);
		await UnitTestsUIContentHelper.WaitForIdle();

		var presenter = button.FindFirstDescendant<ContentPresenter>(p => p.Name == "ContentPresenter");
		Assert.IsNotNull(presenter, "The template should have a ContentPresenter part");

		var foreground = presenter.Foreground as SolidColorBrush;
		Assert.IsNotNull(foreground, "The disabled label should be painted with a SolidColorBrush");
		Assert.AreEqual(MaterialThemeVersion.IsExpressive ? 0.38 : 0.12, foreground.Opacity, 1e-9, "Disabled label opacity");
	}
}

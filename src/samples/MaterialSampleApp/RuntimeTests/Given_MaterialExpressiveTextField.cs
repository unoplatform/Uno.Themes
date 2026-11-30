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
/// Verifies the Material 3 Expressive text fields of the v3 style set: supporting text from the
/// built-in <c>Description</c> property (unoplatform/Uno.Themes#1400), the filled container color and
/// the outlined focus width.
/// </summary>
[TestClass]
public class Given_MaterialExpressiveTextField
{
	[TestMethod]
	[RunsOnUIThread]
	[DataRow("MaterialFilledTextBoxStyle", false)]
	[DataRow("MaterialOutlinedTextBoxStyle", false)]
	[DataRow("MaterialFilledPasswordBoxStyle", true)]
	[DataRow("MaterialOutlinedPasswordBoxStyle", true)]
	public async Task When_DescriptionIsSet_Then_SupportingTextShowsBelowTheField(string styleKey, bool password)
	{
		var host = new StackPanel { Width = 300 };
		host.Resources.MergedDictionaries.Add(new MaterialExpressiveTheme());
		var style = (Style)host.Resources[styleKey];
		Control withText = password
			? new PasswordBox { Style = style, Description = "Supporting text" }
			: new TextBox { Style = style, Description = "Supporting text" };
		Control without = password ? new PasswordBox { Style = style } : new TextBox { Style = style };
		host.Children.Add(withText);
		host.Children.Add(without);

		UnitTestsUIContentHelper.Content = host;
		await UnitTestsUIContentHelper.WaitForLoaded(withText);
		await UnitTestsUIContentHelper.WaitForIdle();

		var presenter = withText.FindFirstDescendant<ContentPresenter>(p => p.Name == "DescriptionPresenter");
		Assert.IsNotNull(presenter, $"{styleKey} should have a DescriptionPresenter part");
		Assert.AreEqual(Visibility.Visible, presenter.Visibility, "Setting Description should show the supporting text");
		Assert.AreEqual(12, presenter.FontSize, 1e-9, "Supporting text is Body Small");

		// The field keeps its height; the supporting text sits 4px below it.
		var top = presenter.TransformToVisual(withText).TransformPoint(default).Y;
		Assert.AreEqual(without.ActualHeight + 4, top, 1.0, "Supporting text should start 4px below the field");
		Assert.IsTrue(withText.ActualHeight > without.ActualHeight, "The supporting text adds to the control's height");

		var hidden = without.FindFirstDescendant<ContentPresenter>(p => p.Name == "DescriptionPresenter");
		Assert.IsTrue(hidden is null || hidden.Visibility == Visibility.Collapsed, "Without Description the supporting text stays collapsed");
		Assert.AreEqual(without.MinHeight, without.ActualHeight, 0.5, "Without Description the control is the field alone");
	}

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_FilledTextBoxRendered_Then_ItsContainerIsSurfaceContainerHighest()
	{
		// SurfaceContainerHighest has the same value in v2 and v3, so a container-scoped v3 theme is valid on both CI legs.
		var host = new StackPanel { Width = 300 };
		host.Resources.MergedDictionaries.Add(new MaterialExpressiveTheme());
		var textBox = new TextBox { Style = (Style)host.Resources["MaterialFilledTextBoxStyle"] };
		host.Children.Add(textBox);

		UnitTestsUIContentHelper.Content = host;
		await UnitTestsUIContentHelper.WaitForLoaded(textBox);
		await UnitTestsUIContentHelper.WaitForIdle();

		var root = textBox.FindFirstDescendant<Grid>(g => g.Name == "Root");
		Assert.IsNotNull(root, "The template should have a Root part");
		Assert.AreEqual((Color)host.Resources["SurfaceContainerHighestColor"], ((SolidColorBrush)root.Background).Color);
	}

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_OutlinedTextBoxIsFocused_Then_ItsOutlineIs3pxWide()
	{
		var host = new StackPanel { Width = 300 };
		host.Resources.MergedDictionaries.Add(new MaterialExpressiveTheme());
		var textBox = new TextBox { Style = (Style)host.Resources["MaterialOutlinedTextBoxStyle"] };
		host.Children.Add(textBox);

		UnitTestsUIContentHelper.Content = host;
		await UnitTestsUIContentHelper.WaitForLoaded(textBox);
		textBox.Focus(FocusState.Programmatic);
		await UnitTestsUIContentHelper.WaitForIdle();

		var outline = textBox.FindFirstDescendant<Border>(b => b.Name == "BorderBorder");
		Assert.IsNotNull(outline, "The template should have a BorderBorder part");
		Assert.AreNotEqual(FocusState.Unfocused, textBox.FocusState, "Sanity: the TextBox should be focused");
		Assert.AreEqual(new Thickness(3), outline.BorderThickness, "md.comp.outlined-text-field.focus.outline.width is 3");
	}
}

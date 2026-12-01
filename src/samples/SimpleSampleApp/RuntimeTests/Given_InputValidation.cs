#nullable enable

// Uno targets only: input validation is an Uno Platform feature. On WinAppSDK the Validation properties
// exist (Uno.UI.Extras) but have no effect: the Simple styles' validation setters and templates load unused.
#if HAS_UNO
using System.Collections;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Uno.Simple;
using Uno.Themes.Samples.Helpers;
using Uno.UI.RuntimeTests;
// Aliases, not `using Uno.UI.Xaml.Controls`: that namespace also declares a ComboBox, which would clash with
// Microsoft.UI.Xaml.Controls.ComboBox.
using InputValidationKind = Uno.UI.Xaml.Controls.InputValidationKind;
using InputValidationMode = Uno.UI.Xaml.Controls.InputValidationMode;
using Validation = Uno.UI.Xaml.Controls.Validation;

namespace Uno.Themes.Samples.RuntimeTests;

/// <summary>
/// Verifies the input validation visuals of the Simple input styles: the error templates resolve, a control
/// whose INotifyDataErrorInfo source reports errors reaches the Compact/Inline error states and shows the
/// ErrorPresenter and error ring, clearing the errors hides them again, and a control with no errors lays
/// out exactly as one without validation.
/// </summary>
/// <remarks>
/// FeatureConfiguration.InputValidation is off by default and process-wide: each test that validates turns it on
/// through <see cref="EnableInputValidation"/>, which puts the previous value back once the test is done.
/// </remarks>
[TestClass]
public class Given_InputValidation
{
	private const string ErrorMessage = "Value is invalid.";

	// Leak guard state lives in fields: locals would keep the tracked control reachable while the GC runs.
	private ErrorSource? _longLivedSource;
	private WeakReference<Control>? _removedControl;

	/// <summary>Snapshots FeatureConfiguration.InputValidation.IsEnabled and puts it back on dispose.</summary>
	private static IDisposable PreserveInputValidationFlag()
	{
		var wasEnabled = Uno.UI.FeatureConfiguration.InputValidation.IsEnabled;
		return new ActionDisposable(() => Uno.UI.FeatureConfiguration.InputValidation.IsEnabled = wasEnabled);
	}

	/// <summary>
	/// Turns input validation on until disposed. Uno reads the switch when each binding is set and on every
	/// validation state change, so it must stay on for as long as the test's controls validate.
	/// </summary>
	private static IDisposable EnableInputValidation()
	{
		var scope = PreserveInputValidationFlag();
		Uno.UI.FeatureConfiguration.InputValidation.IsEnabled = true;
		return scope;
	}

	private static Grid CreateThemedContainer(ElementTheme theme = ElementTheme.Default)
	{
		var container = new Grid { Width = 400, RequestedTheme = theme };
		container.Resources.MergedDictionaries.Add(new SimpleTheme());
		return container;
	}

	private static Control CreateControl(string styleKey, ResourceDictionary resources)
	{
		Control control = styleKey switch
		{
			"SimpleOutlinedTextBoxStyle" or "SimpleFilledTextBoxStyle" => new TextBox(),
			"SimpleOutlinedPasswordBoxStyle" or "SimpleFilledPasswordBoxStyle" => new PasswordBox(),
			"SimpleAutoSuggestBoxStyle" => new AutoSuggestBox(),
			"SimpleComboBoxStyle" => new ComboBox(),
			_ => throw new ArgumentOutOfRangeException(nameof(styleKey), styleKey, null),
		};
		control.Style = (Style)resources[styleKey];
		return control;
	}

	/// <summary>Binds the property each control type validates, the way an app would: through its DataContext.</summary>
	private static void BindValidatedProperty(Control control, ErrorSource source)
	{
		var property = control switch
		{
			TextBox => TextBox.TextProperty,
			PasswordBox => PasswordBox.PasswordProperty,
			AutoSuggestBox => AutoSuggestBox.TextProperty,
			ComboBox => ComboBox.SelectedItemProperty,
			_ => throw new ArgumentOutOfRangeException(nameof(control)),
		};

		control.DataContext = source;
		control.SetBinding(property, new Binding { Path = new PropertyPath(nameof(ErrorSource.Value)), Mode = BindingMode.TwoWay });
	}

	private static FrameworkElement? FindPart(Control control, string name) =>
		control.EnumerateDescendants().OfType<FrameworkElement>().FirstOrDefault(x => x.Name == name);

	/// <summary>A 1px Border painted with ErrorBrush: once in the tree, its Background tracks the theme it sits in.</summary>
	private static Border CreateErrorBrushProbe() => (Border)XamlReader.Load("""
		<Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
				Width="1"
				Height="1"
				Background="{ThemeResource ErrorBrush}" />
		""");

	/// <summary>Gets the name of the current state of a visual state group declared on the control's template root.</summary>
	private static string? GetCurrentState(Control control, string groupName) =>
		VisualTreeHelper.GetChild(control, 0) is FrameworkElement root
			? VisualStateManager.GetVisualStateGroups(root).FirstOrDefault(x => x.Name == groupName)?.CurrentState?.Name
			: null;

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(ElementTheme.Light)]
	[DataRow(ElementTheme.Dark)]
	public async Task When_ThemeApplied_Then_ErrorTemplatesResolve(ElementTheme theme)
	{
		// Arrange
		var container = CreateThemedContainer(theme);

		// Act
		var errorTemplate = container.Resources["SimpleInputValidationErrorTemplate"] as DataTemplate;
		var iconTemplate = container.Resources["DefaultCompactErrorIconTemplate"] as DataTemplate;

		// Assert
		Assert.IsNotNull(errorTemplate, "SimpleInputValidationErrorTemplate should resolve");
		Assert.IsNotNull(iconTemplate, "DefaultCompactErrorIconTemplate should resolve");
		Assert.IsInstanceOfType(errorTemplate.LoadContent(), typeof(ItemsControl));
		Assert.AreEqual(28d, container.Resources["SimpleInputValidationErrorIconColumnWidth"], "SimpleInputValidationErrorIconColumnWidth should resolve");
		Assert.AreEqual(20d, container.Resources["SimpleInputValidationInlineErrorsMinHeight"], "SimpleInputValidationInlineErrorsMinHeight should resolve");
		Assert.AreEqual(0.12, container.Resources["SimpleInputValidationErrorBackgroundOpacity"], "SimpleInputValidationErrorBackgroundOpacity should resolve");

		var icon = iconTemplate.LoadContent() as FontIcon;
		Assert.IsNotNull(icon, "The compact error icon should be a FontIcon");
		Assert.IsInstanceOfType(ToolTipService.GetToolTip(icon), typeof(ToolTip), "The framework fills the icon's ToolTip with the errors");

		// The icon is painted with the theme's own ErrorBrush, in either theme.
		var probe = CreateErrorBrushProbe();
		container.Children.Add(probe);
		container.Children.Add(icon);
		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(icon);
		await UnitTestsUIContentHelper.WaitForIdle();

		var expected = (probe.Background as SolidColorBrush)?.Color;
		Assert.IsNotNull(expected, "ErrorBrush should resolve to a SolidColorBrush");
		Assert.AreEqual(expected, (icon.Foreground as SolidColorBrush)?.Color, "The icon should use the theme's ErrorBrush");
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow("SimpleOutlinedTextBoxStyle", InputValidationKind.Compact)]
	[DataRow("SimpleOutlinedTextBoxStyle", InputValidationKind.Inline)]
	[DataRow("SimpleFilledTextBoxStyle", InputValidationKind.Compact)]
	[DataRow("SimpleFilledTextBoxStyle", InputValidationKind.Inline)]
	[DataRow("SimpleOutlinedPasswordBoxStyle", InputValidationKind.Compact)]
	[DataRow("SimpleOutlinedPasswordBoxStyle", InputValidationKind.Inline)]
	[DataRow("SimpleFilledPasswordBoxStyle", InputValidationKind.Compact)]
	[DataRow("SimpleFilledPasswordBoxStyle", InputValidationKind.Inline)]
	[DataRow("SimpleAutoSuggestBoxStyle", InputValidationKind.Compact)]
	[DataRow("SimpleAutoSuggestBoxStyle", InputValidationKind.Inline)]
	[DataRow("SimpleComboBoxStyle", InputValidationKind.Compact)]
	[DataRow("SimpleComboBoxStyle", InputValidationKind.Inline)]
	public async Task When_SourceReportsErrors_Then_ErrorStateShowsAndClears(string styleKey, InputValidationKind kind)
	{
		using var inputValidation = EnableInputValidation();

		// Arrange
		var container = CreateThemedContainer();
		var control = CreateControl(styleKey, container.Resources);
		var source = new ErrorSource(ErrorMessage);
		Validation.SetMode(control, InputValidationMode.Auto);
		Validation.SetKind(control, kind);
		BindValidatedProperty(control, source);
		container.Children.Add(control);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(control);
		await UnitTestsUIContentHelper.WaitForIdle();

		// Assert: in error
		Assert.IsTrue(Validation.GetHasErrors(control), "The source's error should reach the control");

		var presenter = FindPart(control, "ErrorPresenter");
		var ring = FindPart(control, "ErrorBorderElement");
		Assert.IsNotNull(presenter, "ErrorPresenter should be realized while in error");
		Assert.IsNotNull(ring, "ErrorBorderElement should be part of the template");
		Assert.AreEqual(Visibility.Visible, presenter.Visibility, "ErrorPresenter should show while in error");
		Assert.AreEqual(Visibility.Visible, ring.Visibility, "The error ring should show while in error");

		var presenterRoot = (Grid)VisualTreeHelper.GetParent(presenter);
		if (kind == InputValidationKind.Compact)
		{
			Assert.AreEqual(1, Grid.GetColumn(presenter), "Compact: the icon sits in the icon column");
			Assert.IsTrue(presenter.ActualWidth > 0, "Compact: the icon column should have opened");

			var icon = (presenter as ContentPresenter)?.Content as FrameworkElement;
			Assert.IsNotNull(icon, "Compact: ErrorPresenter should hold the error icon");
			var simpleIcon = ((DataTemplate)container.Resources["DefaultCompactErrorIconTemplate"]).LoadContent() as FontIcon;
			Assert.AreEqual(simpleIcon?.Glyph, (icon as FontIcon)?.Glyph, "Compact: the icon should be the Simple theme's, not the framework's");
			var toolTip = ToolTipService.GetToolTip(icon) as ToolTip;
			Assert.IsNotNull(toolTip?.Content, "Compact: the icon's tooltip should carry the errors");
		}
		else
		{
			Assert.AreEqual(presenterRoot.RowDefinitions.Count - 1, Grid.GetRow(presenter), "Inline: the errors sit in the last row");
			Assert.AreEqual(0, Grid.GetColumn(presenter), "Inline: the errors span from the first column");

			// The error text is painted by the error template itself: the presenter's Foreground doesn't reach it.
			var probe = CreateErrorBrushProbe();
			container.Children.Add(probe);
			await UnitTestsUIContentHelper.WaitForIdle();
			var text = presenter.EnumerateDescendants().OfType<TextBlock>().FirstOrDefault(x => x.Text == ErrorMessage);
			Assert.IsNotNull(text, "Inline: ErrorPresenter should hold the error text");
			Assert.AreEqual((probe.Background as SolidColorBrush)?.Color, (text.Foreground as SolidColorBrush)?.Color, "Inline: the error text should use the theme's ErrorBrush");
			container.Children.Remove(probe);
		}

		var tint = FindPart(control, "ErrorBackgroundElement");
		Assert.AreEqual(Visibility.Visible, tint?.Visibility, "The error tint should show while in error");

		// The field's own stroke gives way to the ring (ComboBox keeps it: its ring covers it instead).
		var resting = FindRestingStroke(control);
		if (resting is not null)
		{
			Assert.AreEqual(Visibility.Collapsed, resting.Visibility, "The field's own stroke should give way to the error ring while in error");
		}

		// Act: the source clears its errors
		source.SetErrors();
		await UnitTestsUIContentHelper.WaitForIdle();

		// Assert: back to clean
		Assert.IsFalse(Validation.GetHasErrors(control), "The control should no longer be in error");
		Assert.AreEqual(Visibility.Collapsed, presenter.Visibility, "ErrorPresenter should hide once the errors clear");
		Assert.AreEqual(Visibility.Collapsed, ring.Visibility, "The error ring should hide once the errors clear");
		Assert.AreEqual(Visibility.Collapsed, tint?.Visibility, "The error tint should hide once the errors clear");
		if (resting is not null)
		{
			Assert.AreEqual(Visibility.Visible, resting.Visibility, "The field's own stroke should come back once the errors clear");
		}
	}

	/// <summary>The part drawing the field's own stroke, which the error states swap for the ring; null for ComboBox.</summary>
	private static FrameworkElement? FindRestingStroke(Control control) => control switch
	{
		AutoSuggestBox => FindPart(control, "BorderStrokeElement"),
		ComboBox => null,
		_ => FindPart(control, "BorderElement"),
	};

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(false, InputValidationKind.Compact)]
	[DataRow(false, InputValidationKind.Inline)]
	[DataRow(true, InputValidationKind.Compact)]
	[DataRow(true, InputValidationKind.Inline)]
	public async Task When_AutoSuggestBoxWithHeaderInError_Then_ErrorRingFitsTheField(bool elementHeader, InputValidationKind kind)
	{
		using var inputValidation = EnableInputValidation();

		// Arrange: an AutoSuggestBox in error, with a text header or an element header
		var container = CreateThemedContainer();
		var control = (AutoSuggestBox)CreateControl("SimpleAutoSuggestBoxStyle", container.Resources);
		control.Header = elementHeader ? new StackPanel { Children = { new TextBlock { Text = "Header" }, new TextBlock { Text = "Second line" } } } : "Header";
		Validation.SetMode(control, InputValidationMode.Auto);
		Validation.SetKind(control, kind);
		BindValidatedProperty(control, new ErrorSource(ErrorMessage));
		container.Children.Add(control);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(control);
		await UnitTestsUIContentHelper.WaitForIdle();

		// Assert: the ring has the bounds of the field (the inner TextBox's BorderElement), not of field and header
		var ring = FindPart(control, "ErrorBorderElement");
		var field = FindPart(control, "BorderElement");
		Assert.IsNotNull(ring, "ErrorBorderElement should be part of the template");
		Assert.IsNotNull(field, "The inner TextBox should have its BorderElement");
		Assert.AreEqual(Visibility.Visible, ring.Visibility, "The error ring should show while in error");

		var ringBounds = GetBounds(ring, control);
		var fieldBounds = GetBounds(field, control);
		Assert.AreEqual(fieldBounds.Y, ringBounds.Y, 0.5, "The error ring should start where the field starts");
		Assert.AreEqual(fieldBounds.Height, ringBounds.Height, 0.5, "The error ring should be as tall as the field");
		Assert.AreEqual(fieldBounds.X, ringBounds.X, 0.5, "The error ring should start at the field's left edge");
		Assert.AreEqual(fieldBounds.Width, ringBounds.Width, 0.5, "The error ring should be as wide as the field");
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow("FixedWidth")]
	[DataRow("StretchedVertically")]
	public async Task When_SizedAutoSuggestBoxInCompactError_Then_FieldFitsBesideTheIcon(string sizing)
	{
		using var inputValidation = EnableInputValidation();

		// Arrange: an AutoSuggestBox in Compact error, with an explicit Width or stretched in a tall container
		var container = CreateThemedContainer();
		var control = (AutoSuggestBox)CreateControl("SimpleAutoSuggestBoxStyle", container.Resources);
		if (sizing == "FixedWidth")
		{
			control.Width = 300;
			control.HorizontalAlignment = HorizontalAlignment.Left;
		}
		else
		{
			container.Height = 160;
			control.VerticalAlignment = VerticalAlignment.Stretch;
		}

		Validation.SetMode(control, InputValidationMode.Auto);
		Validation.SetKind(control, InputValidationKind.Compact);
		BindValidatedProperty(control, new ErrorSource(ErrorMessage));
		container.Children.Add(control);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(control);
		await UnitTestsUIContentHelper.WaitForIdle();

		// Assert: the field ends where the icon column starts, the ring covers exactly the field, the icon is centered on it
		var field = FindPart(control, "BorderElement");
		var ring = FindPart(control, "ErrorBorderElement");
		var presenter = FindPart(control, "ErrorPresenter");
		Assert.IsNotNull(field);
		Assert.IsNotNull(ring);
		Assert.IsNotNull(presenter);

		var iconColumn = ((Grid)VisualTreeHelper.GetParent(presenter)).ColumnDefinitions[1].ActualWidth;
		Assert.IsTrue(iconColumn > 0, "The icon column should have opened");

		var fieldBounds = GetBounds(field, control);
		var ringBounds = GetBounds(ring, control);
		var iconBounds = GetBounds(presenter, control);
		Assert.AreEqual(control.ActualWidth - iconColumn, fieldBounds.Right, 0.5, "The field should end where the icon column starts, not run under it");
		Assert.AreEqual(fieldBounds.X, ringBounds.X, 0.5, "The error ring should start at the field's left edge");
		Assert.AreEqual(fieldBounds.Y, ringBounds.Y, 0.5, "The error ring should start at the field's top edge");
		Assert.AreEqual(fieldBounds.Width, ringBounds.Width, 0.5, "The error ring should be as wide as the field");
		Assert.AreEqual(fieldBounds.Height, ringBounds.Height, 0.5, "The error ring should be as tall as the field");
		Assert.AreEqual(fieldBounds.Y + fieldBounds.Height / 2, iconBounds.Y + iconBounds.Height / 2, 1, "The icon should be centered on the field");
	}

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_ControlSetsItsOwnErrorTemplate_Then_InlineErrorsUseIt()
	{
		using var inputValidation = EnableInputValidation();

		// Arrange: a Simple TextBox whose ErrorTemplate is replaced on the control, as the docs recommend
		var container = CreateThemedContainer();
		var control = CreateControl("SimpleOutlinedTextBoxStyle", container.Resources);
		var custom = (DataTemplate)XamlReader.Load("""
			<DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
				<TextBlock Text="custom" />
			</DataTemplate>
			""");
		Validation.SetErrorTemplate(control, custom);
		Validation.SetMode(control, InputValidationMode.Auto);
		Validation.SetKind(control, InputValidationKind.Inline);
		BindValidatedProperty(control, new ErrorSource(ErrorMessage));
		container.Children.Add(control);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(control);
		await UnitTestsUIContentHelper.WaitForIdle();

		// Assert
		var presenter = FindPart(control, "ErrorPresenter") as ContentPresenter;
		Assert.IsNotNull(presenter, "ErrorPresenter should be realized while in error");
		Assert.AreEqual("custom", (presenter.Content as TextBlock)?.Text, "The inline errors should use the control's own ErrorTemplate");
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow("SimpleOutlinedTextBoxStyle")]
	[DataRow("SimpleOutlinedPasswordBoxStyle")]
	[DataRow("SimpleAutoSuggestBoxStyle")]
	[DataRow("SimpleComboBoxStyle")]
	public async Task When_ValidationResourcesOverridden_Then_TemplatesUseThem(string styleKey)
	{
		using var inputValidation = EnableInputValidation();

		// Arrange: lightweight overrides above the theme, as an app or page would declare them
		var container = CreateThemedContainer();
		container.Resources["SimpleInputValidationErrorIconColumnWidth"] = 40d;
		container.Resources["SimpleInputValidationErrorBackgroundOpacity"] = 0.3;
		var compact = CreateControl(styleKey, container.Resources);
		Validation.SetMode(compact, InputValidationMode.Auto);
		BindValidatedProperty(compact, new ErrorSource(ErrorMessage));

		var inlineContainer = CreateThemedContainer();
		inlineContainer.Resources["SimpleInputValidationInlineErrorsMinHeight"] = 32d;
		var inline = CreateControl(styleKey, inlineContainer.Resources);
		Validation.SetMode(inline, InputValidationMode.Auto);
		Validation.SetKind(inline, InputValidationKind.Inline);
		BindValidatedProperty(inline, new ErrorSource());
		var plain = CreateControl(styleKey, inlineContainer.Resources);

		container.Children.Add(compact);
		var inlinePanel = new StackPanel();
		inlinePanel.Children.Add(inline);
		inlinePanel.Children.Add(plain);
		inlineContainer.Children.Add(inlinePanel);
		var root = new StackPanel();
		root.Children.Add(container);
		root.Children.Add(inlineContainer);

		UnitTestsUIContentHelper.Content = root;
		await UnitTestsUIContentHelper.WaitForLoaded(compact);
		await UnitTestsUIContentHelper.WaitForLoaded(inline);
		await UnitTestsUIContentHelper.WaitForLoaded(plain);
		await UnitTestsUIContentHelper.WaitForIdle();

		// Assert
		var presenter = FindPart(compact, "ErrorPresenter");
		Assert.IsNotNull(presenter);
		var iconColumn = ((Grid)VisualTreeHelper.GetParent(presenter)).ColumnDefinitions[1].ActualWidth;
		Assert.AreEqual(40, iconColumn, 0.5, "The compact icon column should open to the overridden width");
		Assert.AreEqual(0.3, FindPart(compact, "ErrorBackgroundElement")?.Opacity ?? 0, 0.001, "The error tint should use the overridden opacity");
		Assert.AreEqual(plain.ActualHeight + 32, inline.ActualHeight, 0.5, "The inline error row should reserve the overridden height");
	}

	private static Rect GetBounds(FrameworkElement element, UIElement relativeTo) =>
		element.TransformToVisual(relativeTo).TransformBounds(new Rect(0, 0, element.ActualWidth, element.ActualHeight));

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(InputValidationKind.Compact)]
	[DataRow(InputValidationKind.Inline)]
	public async Task When_ShownAfterBeingCollapsed_Then_ErrorStateShows(InputValidationKind kind)
	{
		using var inputValidation = EnableInputValidation();

		// Arrange: a control already in error, loaded inside a collapsed panel
		var container = CreateThemedContainer();
		var control = CreateControl("SimpleOutlinedTextBoxStyle", container.Resources);
		Validation.SetMode(control, InputValidationMode.Auto);
		Validation.SetKind(control, kind);
		BindValidatedProperty(control, new ErrorSource(ErrorMessage));
		var panel = new StackPanel { Visibility = Visibility.Collapsed };
		panel.Children.Add(control);
		container.Children.Add(panel);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForIdle();
		Assert.IsTrue(panel.IsLoaded, "The collapsed panel should be loaded");
		await UnitTestsUIContentHelper.WaitForIdle();

		// Act
		panel.Visibility = Visibility.Visible;
		await UnitTestsUIContentHelper.WaitForLoaded(control);
		await UnitTestsUIContentHelper.WaitForIdle();

		// Assert
		Assert.IsTrue(Validation.GetHasErrors(control));
		Assert.AreEqual(Visibility.Visible, FindPart(control, "ErrorPresenter")?.Visibility, "ErrorPresenter should show once the control is shown");
		Assert.AreEqual(Visibility.Visible, FindPart(control, "ErrorBorderElement")?.Visibility, "The error ring should show once the control is shown");
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow("SimpleOutlinedTextBoxStyle", InputValidationKind.Compact)]
	[DataRow("SimpleOutlinedTextBoxStyle", InputValidationKind.Inline)]
	[DataRow("SimpleFilledTextBoxStyle", InputValidationKind.Compact)]
	[DataRow("SimpleFilledTextBoxStyle", InputValidationKind.Inline)]
	[DataRow("SimpleOutlinedPasswordBoxStyle", InputValidationKind.Compact)]
	[DataRow("SimpleOutlinedPasswordBoxStyle", InputValidationKind.Inline)]
	[DataRow("SimpleFilledPasswordBoxStyle", InputValidationKind.Compact)]
	[DataRow("SimpleFilledPasswordBoxStyle", InputValidationKind.Inline)]
	[DataRow("SimpleAutoSuggestBoxStyle", InputValidationKind.Compact)]
	[DataRow("SimpleAutoSuggestBoxStyle", InputValidationKind.Inline)]
	[DataRow("SimpleComboBoxStyle", InputValidationKind.Compact)]
	[DataRow("SimpleComboBoxStyle", InputValidationKind.Inline)]
	public async Task When_NoErrors_Then_ValidationTakesNoSpaceButTheInlineRow(string styleKey, InputValidationKind kind)
	{
		using var inputValidation = EnableInputValidation();

		// Arrange: a clean validated control and an unvalidated one, both with a header
		var container = CreateThemedContainer();
		var validated = CreateControl(styleKey, container.Resources);
		var plain = CreateControl(styleKey, container.Resources);
		SetHeader(validated, "Header");
		SetHeader(plain, "Header");
		Validation.SetMode(validated, InputValidationMode.Auto);
		Validation.SetKind(validated, kind);
		BindValidatedProperty(validated, new ErrorSource());

		var panel = new StackPanel();
		panel.Children.Add(validated);
		panel.Children.Add(plain);
		container.Children.Add(panel);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(validated);
		await UnitTestsUIContentHelper.WaitForLoaded(plain);
		await UnitTestsUIContentHelper.WaitForIdle();

		// Assert: the icon column stays closed, and only Inline reserves its error row, by design
		Assert.IsFalse(Validation.GetHasErrors(validated));
		var reservedRow = kind == InputValidationKind.Inline ? (double)container.Resources["SimpleInputValidationInlineErrorsMinHeight"] : 0;
		Assert.AreEqual(plain.ActualWidth, validated.ActualWidth, 0.5, "A clean validated control should be as wide as an unvalidated one");
		Assert.AreEqual(plain.ActualHeight + reservedRow, validated.ActualHeight, 0.5, "A clean validated control should be as tall as an unvalidated one, plus the Inline error row");

		var field = GetBounds(FindPart(validated, "BorderElement") ?? throw new AssertFailedException("BorderElement should be part of the template"), validated);
		Assert.AreEqual(validated.ActualWidth, field.Right, 0.5, "The field should reach the control's right edge: the icon column takes no space");
		Assert.AreEqual(validated.ActualHeight - reservedRow, field.Bottom, 0.5, "Only the Inline error row should sit under the field");
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow("SimpleOutlinedTextBoxStyle")]
	[DataRow("SimpleFilledTextBoxStyle")]
	[DataRow("SimpleOutlinedPasswordBoxStyle")]
	[DataRow("SimpleFilledPasswordBoxStyle")]
	[DataRow("SimpleAutoSuggestBoxStyle")]
	[DataRow("SimpleComboBoxStyle")]
	public async Task When_FeatureDisabled_Then_StylesRenderAsWithoutValidation(string styleKey)
	{
		// Arrange: the app never turned input validation on (the default), yet the control opts in and its source
		// reports errors. The switch must be off while the bindings are set and the templates are applied.
		using var inputValidation = PreserveInputValidationFlag();
		Uno.UI.FeatureConfiguration.InputValidation.IsEnabled = false;

		var container = CreateThemedContainer();
		var validated = CreateControl(styleKey, container.Resources);
		var plain = CreateControl(styleKey, container.Resources);
		Validation.SetMode(validated, InputValidationMode.Auto);
		Validation.SetKind(validated, InputValidationKind.Inline);
		BindValidatedProperty(validated, new ErrorSource(ErrorMessage));

		var panel = new StackPanel();
		panel.Children.Add(validated);
		panel.Children.Add(plain);
		container.Children.Add(panel);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(validated);
		await UnitTestsUIContentHelper.WaitForLoaded(plain);
		await UnitTestsUIContentHelper.WaitForIdle();

		// Assert: no errors, no validation state, no error parts, and the size of a control without validation
		Assert.IsFalse(Validation.GetHasErrors(validated), "The source's errors should not reach the control");
		Assert.IsNull(GetCurrentState(validated, "InputValidationEnabledStates"), "The control should not enter a validation state");
		Assert.IsNull(GetCurrentState(validated, "InputValidationErrorStates"), "The control should not enter an error state");
		Assert.IsNull(FindLoadedPart(validated, "ErrorPresenter"), "ErrorPresenter should not load");
		Assert.AreEqual(Visibility.Collapsed, FindLoadedPart(validated, "ErrorBorderElement")?.Visibility ?? Visibility.Collapsed, "The error ring should not show");
		Assert.AreEqual(Visibility.Collapsed, FindLoadedPart(validated, "ErrorBackgroundElement")?.Visibility ?? Visibility.Collapsed, "The error tint should not show");
		Assert.AreEqual(plain.ActualWidth, validated.ActualWidth, 0.5, "The control should be as wide as one without validation: no icon column");
		Assert.AreEqual(plain.ActualHeight, validated.ActualHeight, 0.5, "The control should be as tall as one without validation: no Inline error row");
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow("SimpleOutlinedTextBoxStyle")]
	[DataRow("SimpleFilledTextBoxStyle")]
	[DataRow("SimpleOutlinedPasswordBoxStyle")]
	[DataRow("SimpleFilledPasswordBoxStyle")]
	[DataRow("SimpleAutoSuggestBoxStyle")]
	[DataRow("SimpleComboBoxStyle")]
	public async Task When_InErrorThenFocusedDisabledAndThemeSwitched_Then_ErrorLookStays(string styleKey)
	{
		using var inputValidation = EnableInputValidation();

		// Arrange: a control in Compact error, next to a probe that tracks the theme's ErrorBrush
		var container = CreateThemedContainer(ElementTheme.Light);
		var control = CreateControl(styleKey, container.Resources);
		Validation.SetMode(control, InputValidationMode.Auto);
		BindValidatedProperty(control, new ErrorSource(ErrorMessage));
		var probe = CreateErrorBrushProbe();
		var panel = new StackPanel();
		panel.Children.Add(control);
		panel.Children.Add(probe);
		container.Children.Add(panel);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(control);
		await UnitTestsUIContentHelper.WaitForIdle();

		var ring = (Border?)FindPart(control, "ErrorBorderElement");
		var tint = FindPart(control, "ErrorBackgroundElement");
		Assert.IsNotNull(ring);
		Assert.IsNotNull(tint);
		void AssertErrorLook(string when)
		{
			Assert.AreEqual(Visibility.Visible, ring.Visibility, $"The error ring should stay {when}");
			Assert.AreEqual(Visibility.Visible, tint.Visibility, $"The error tint should stay {when}");
			Assert.AreEqual((probe.Background as SolidColorBrush)?.Color, (ring.BorderBrush as SolidColorBrush)?.Color, $"The error ring should use the theme's ErrorBrush {when}");
		}

		AssertErrorLook("in error");

		// Act + Assert: focused (the common states must not clear it)
		control.Focus(FocusState.Programmatic);
		await UnitTestsUIContentHelper.WaitForIdle();
		AssertErrorLook("while focused");

		// Act + Assert: disabled, then enabled again
		control.IsEnabled = false;
		await UnitTestsUIContentHelper.WaitForIdle();
		AssertErrorLook("while disabled");
		control.IsEnabled = true;

		// Act + Assert: the theme switches while in error
		var lightError = (probe.Background as SolidColorBrush)?.Color;
		container.RequestedTheme = ElementTheme.Dark;
		await UnitTestsUIContentHelper.WaitForIdle();
		Assert.AreNotEqual(lightError, (probe.Background as SolidColorBrush)?.Color, "The probe should follow the theme");
		AssertErrorLook("after switching to Dark");
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow("SimpleOutlinedTextBoxStyle")]
	[DataRow("SimpleFilledTextBoxStyle")]
	[DataRow("SimpleOutlinedPasswordBoxStyle")]
	[DataRow("SimpleFilledPasswordBoxStyle")]
	[DataRow("SimpleComboBoxStyle")]
	public async Task When_FirstErrorAfterThemeSwitch_Then_ErrorPartsLoadInTheCurrentTheme(string styleKey)
	{
		using var inputValidation = EnableInputValidation();

		// Arrange: a clean control in Light, next to a probe that tracks the theme's ErrorBrush.
		// (Not the AutoSuggestBox: its inner TextBox draws the error look from a binding, so it always loads it.)
		var container = CreateThemedContainer(ElementTheme.Light);
		var control = CreateControl(styleKey, container.Resources);
		var source = new ErrorSource();
		Validation.SetMode(control, InputValidationMode.Auto);
		BindValidatedProperty(control, source);
		var probe = CreateErrorBrushProbe();
		var panel = new StackPanel();
		panel.Children.Add(control);
		panel.Children.Add(probe);
		container.Children.Add(panel);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(control);
		await UnitTestsUIContentHelper.WaitForIdle();

		// Assert: a control that has never been in error has not loaded its error ring and tint
		Assert.IsNull(FindLoadedPart(control, "ErrorBorderElement"), "A clean control should not load the error ring");
		Assert.IsNull(FindLoadedPart(control, "ErrorBackgroundElement"), "A clean control should not load the error tint");

		// Act: the theme switches, then the first error arrives
		container.RequestedTheme = ElementTheme.Dark;
		await UnitTestsUIContentHelper.WaitForIdle();
		source.SetErrors(ErrorMessage);
		await UnitTestsUIContentHelper.WaitForIdle();

		// Assert: the error state loaded both parts, painted with the Dark ErrorBrush
		var darkError = (probe.Background as SolidColorBrush)?.Color;
		var ring = FindLoadedPart(control, "ErrorBorderElement") as Border;
		var tint = FindLoadedPart(control, "ErrorBackgroundElement") as Border;
		Assert.IsNotNull(ring, "The error state should load the error ring");
		Assert.IsNotNull(tint, "The error state should load the error tint");
		Assert.AreEqual(Visibility.Visible, ring.Visibility, "The error ring should show");
		Assert.AreEqual(Visibility.Visible, tint.Visibility, "The error tint should show");
		Assert.AreEqual(darkError, (ring.BorderBrush as SolidColorBrush)?.Color, "The error ring should use the Dark ErrorBrush");
		Assert.AreEqual(darkError, (tint.Background as SolidColorBrush)?.Color, "The error tint should use the Dark ErrorBrush");
	}

	/// <summary>Finds a template part that is loaded: not there at all, or still an x:Load placeholder, gives null.</summary>
	private static FrameworkElement? FindLoadedPart(Control control, string name) =>
		FindPart(control, name) is { } part and not ElementStub ? part : null;

	private static void SetHeader(Control control, object header)
	{
		switch (control)
		{
			case TextBox textBox: textBox.Header = header; break;
			case PasswordBox passwordBox: passwordBox.Header = header; break;
			case AutoSuggestBox autoSuggestBox: autoSuggestBox.Header = header; break;
			case ComboBox comboBox: comboBox.Header = header; break;
			default: throw new ArgumentOutOfRangeException(nameof(control));
		}
	}

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_ModeDisabledThenAuto_Then_ValidationDisablesAndReturns()
	{
		using var inputValidation = EnableInputValidation();

		// Arrange: a control in error
		var container = CreateThemedContainer();
		var control = CreateControl("SimpleOutlinedTextBoxStyle", container.Resources);
		Validation.SetMode(control, InputValidationMode.Auto);
		BindValidatedProperty(control, new ErrorSource(ErrorMessage));
		container.Children.Add(control);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(control);
		await UnitTestsUIContentHelper.WaitForIdle();
		Assert.IsTrue(Validation.GetHasErrors(control));

		// Act: validation turned off
		Validation.SetMode(control, InputValidationMode.Disabled);
		await UnitTestsUIContentHelper.WaitForIdle();

		// Assert: the control leaves the enabled states. Like WinUI (CControl::EnsureValidationVisuals), the framework
		// leaves the error states group where it was, so the error visuals stay until validation is turned back on.
		// The ErrorPresenter is not asserted: WinUI unloads it (DeferErrors), while Uno cannot and keeps it visible.
		Assert.IsFalse(Validation.GetHasErrors(control), "A control that does not validate has no errors");
		Assert.AreEqual("ValidationDisabled", GetCurrentState(control, "InputValidationEnabledStates"));
		Assert.AreEqual("CompactErrors", GetCurrentState(control, "InputValidationErrorStates"), "The error states group is left as it was");

		// Act: validation turned back on
		Validation.SetMode(control, InputValidationMode.Auto);
		await UnitTestsUIContentHelper.WaitForIdle();

		// Assert: the source's error is presented again
		Assert.IsTrue(Validation.GetHasErrors(control), "The source's error should be picked up again");
		Assert.AreEqual("CompactValidationEnabled", GetCurrentState(control, "InputValidationEnabledStates"));
		Assert.AreEqual("CompactErrors", GetCurrentState(control, "InputValidationErrorStates"));
		Assert.AreEqual(Visibility.Visible, FindPart(control, "ErrorPresenter")?.Visibility, "ErrorPresenter should show again");
		Assert.AreEqual(Visibility.Visible, FindPart(control, "ErrorBorderElement")?.Visibility, "The error ring should show again");
	}

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_ControlRemoved_Then_LongLivedSourceDoesNotKeepItAlive()
	{
		using var inputValidation = EnableInputValidation();

		// Arrange: a source that outlives the control, as a view model typically does
		_longLivedSource = new ErrorSource(ErrorMessage);
		var container = CreateThemedContainer();
		UnitTestsUIContentHelper.Content = container;
		await AddValidatedControl(container, _longLivedSource);

		// Act: the control leaves the tree
		container.Children.Clear();
		await UnitTestsUIContentHelper.WaitForIdle();
		await CollectGarbage();

		// Assert
		Assert.IsNotNull(_removedControl);
		Assert.IsFalse(_removedControl.TryGetTarget(out _), "The source's ErrorsChanged subscription should not keep a removed control alive");
		GC.KeepAlive(_longLivedSource);
	}

	/// <summary>Creates, binds and loads the control in its own frame, so no local outlives it.</summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	private async Task AddValidatedControl(Grid container, ErrorSource source)
	{
		var control = CreateControl("SimpleOutlinedTextBoxStyle", container.Resources);
		Validation.SetMode(control, InputValidationMode.Auto);
		BindValidatedProperty(control, source);
		container.Children.Add(control);
		await UnitTestsUIContentHelper.WaitForLoaded(control);
		await UnitTestsUIContentHelper.WaitForIdle();

		Assert.IsTrue(Validation.GetHasErrors(control), "The control should be subscribed to the source");
		_removedControl = new WeakReference<Control>(control);
	}

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static async Task CollectGarbage()
	{
		for (var i = 0; i < 3; i++)
		{
			GC.Collect();
			GC.WaitForPendingFinalizers();
			await UnitTestsUIContentHelper.WaitForIdle();
		}
	}

	/// <summary>A one-property INotifyDataErrorInfo source whose errors are set by the test.</summary>
	private sealed class ErrorSource : INotifyPropertyChanged, INotifyDataErrorInfo
	{
		private string[] _errors;

		public ErrorSource(params string[] errors) => _errors = errors;

		public string? Value
		{
			get;
			set
			{
				field = value;
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
			}
		}

		public void SetErrors(params string[] errors)
		{
			_errors = errors;
			ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(nameof(Value)));
		}

		public bool HasErrors => _errors.Length != 0;

		public IEnumerable GetErrors(string? propertyName) =>
			string.IsNullOrEmpty(propertyName) || propertyName == nameof(Value) ? _errors : Array.Empty<string>();

		public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

		public event PropertyChangedEventHandler? PropertyChanged;
	}
}
#endif

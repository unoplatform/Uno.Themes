#nullable enable

// Uno targets only: input validation is an Uno Platform feature. On WinAppSDK the Validation properties
// exist (Uno.UI.Extras) but have no effect: the Material styles' validation setters and templates load unused.
#if HAS_UNO
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml.Shapes;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Uno.Material;
using Uno.Themes.Samples.Helpers;
using Uno.UI.RuntimeTests;
using Windows.UI;
using static Uno.Themes.Samples.RuntimeTests.InputValidationTestHelpers;
using Path = Microsoft.UI.Xaml.Shapes.Path;
// Aliases, not `using Uno.UI.Xaml.Controls`: that namespace also declares a ComboBox, which would clash with
// Microsoft.UI.Xaml.Controls.ComboBox.
using InputValidationKind = Uno.UI.Xaml.Controls.InputValidationKind;
using InputValidationMode = Uno.UI.Xaml.Controls.InputValidationMode;
using Validation = Uno.UI.Xaml.Controls.Validation;

namespace Uno.Themes.Samples.RuntimeTests;

/// <summary>
/// Verifies the input validation visuals of the Material v2 input styles: the error templates resolve, a control
/// whose INotifyDataErrorInfo source reports errors reaches the Compact/Inline error states and shows the
/// ErrorPresenter and the error outline (or, on the Filled styles, the error indicator), clearing the errors hides
/// them again, and a control with no errors lays out exactly as one without validation.
/// </summary>
/// <remarks>
/// The styles only exist in the Material library, which the Simple head (the usual runtime-test host) doesn't
/// reference, so the test lives in the Material sample app. FeatureConfiguration.InputValidation is off by default
/// and process-wide: each test that validates turns it on through <see cref="InputValidationTestHelpers.EnableInputValidation"/>, which puts the
/// previous value back once the test is done.
/// </remarks>
[TestClass]
public class Given_InputValidation
{
	private const string ErrorMessage = "Value is invalid.";

	private const string OutlinedTextBox = "MaterialOutlinedTextBoxStyle";
	private const string FilledTextBox = "MaterialFilledTextBoxStyle";
	private const string OutlinedPasswordBox = "MaterialOutlinedPasswordBoxStyle";
	private const string FilledPasswordBox = "MaterialFilledPasswordBoxStyle";
	private const string ComboBoxStyle = "MaterialComboBoxStyle";

	// Leak guard state lives in fields: locals would keep the tracked control reachable while the GC runs.
	private ErrorSource? _longLivedSource;
	private WeakReference<Control>? _removedControl;

	private static Grid CreateThemedContainer(ElementTheme theme = ElementTheme.Default)
	{
		var container = new Grid { Width = 400, RequestedTheme = theme };
		container.Resources.MergedDictionaries.Add(new MaterialTheme());
		return container;
	}

	private static Control CreateControl(string styleKey, ResourceDictionary resources)
	{
		Control control = styleKey switch
		{
			OutlinedTextBox or FilledTextBox => new TextBox(),
			OutlinedPasswordBox or FilledPasswordBox => new PasswordBox(),
			ComboBoxStyle => new ComboBox(),
			_ => throw new ArgumentOutOfRangeException(nameof(styleKey), styleKey, null),
		};
		control.Style = (Style)resources[styleKey];
		return control;
	}

	private static bool IsFilled(string styleKey) => styleKey is FilledTextBox or FilledPasswordBox;

	/// <summary>The key each style sets its MinHeight from: an unconstrained, clean control is exactly that tall.</summary>
	private static string MinHeightKey(string styleKey) => styleKey switch
	{
		OutlinedTextBox => "OutlinedTextBoxMinHeight",
		FilledTextBox => "FilledTextBoxMinHeight",
		OutlinedPasswordBox => "OutlinedPasswordBoxMinHeight",
		FilledPasswordBox => "FilledPasswordBoxMinHeight",
		ComboBoxStyle => "ComboBoxMinHeight",
		_ => throw new ArgumentOutOfRangeException(nameof(styleKey), styleKey, null),
	};

	/// <summary>The focused-stroke key each style's error outline or indicator takes its thickness from.</summary>
	private static string FocusedThicknessKey(string styleKey) => styleKey switch
	{
		OutlinedTextBox => "OutlinedTextBoxBorderThicknessFocused",
		FilledTextBox => "FilledTextBoxBorderThicknessFocused",
		OutlinedPasswordBox => "OutlinedPasswordBoxBorderThicknessFocused",
		FilledPasswordBox => "FilledPasswordBoxBorderHeightFocused",
		ComboBoxStyle => "ComboBoxOpenedBorderThickness",
		_ => throw new ArgumentOutOfRangeException(nameof(styleKey), styleKey, null),
	};

	/// <summary>The stroke an error part draws: an outline's uniform BorderThickness, or an indicator's height.</summary>
	private static double GetErrorStroke(FrameworkElement errorPart) => errorPart is Border outline
		? outline.BorderThickness.Top
		: errorPart.ActualHeight;

	/// <summary>A focused-stroke value of the key's own type (some are x:Double, some Thickness), for overriding it.</summary>
	private static object FocusedThicknessValue(object current, double value) =>
		current is Thickness ? new Thickness(value) : value;

	/// <summary>The part drawing the field's own stroke, which the error states swap for the error outline or indicator.</summary>
	private static FrameworkElement? FindRestingStroke(Control control, string styleKey) =>
		FindPart(control, IsFilled(styleKey) ? "NormalBorder" : "BorderBorder");

	/// <summary>
	/// The bounds of the template's field cell (first row and column of its root), relative to the control. It holds
	/// in and out of error, unlike the outlined styles' own outline, which collapses while in error.
	/// </summary>
	private static Rect GetFieldCell(Control control)
	{
		var root = (Grid)VisualTreeHelper.GetChild(control, 0);
		return new Rect(0, 0, root.ColumnDefinitions[0].ActualWidth, root.RowDefinitions[0].ActualHeight);
	}

	/// <summary>The color of the error outline (a Border) or of the Filled styles' error indicator (a Rectangle).</summary>
	private static Color? GetErrorColor(FrameworkElement errorPart) => errorPart switch
	{
		Border border => (border.BorderBrush as SolidColorBrush)?.Color,
		Shape shape => (shape.Fill as SolidColorBrush)?.Color,
		_ => null,
	};

	/// <summary>Sets what the style shows as its label: the Header, or the ComboBox's floating PlaceholderText.</summary>
	private static void SetLabel(Control control, string label)
	{
		switch (control)
		{
			case TextBox textBox: textBox.Header = label; break;
			case PasswordBox passwordBox: passwordBox.Header = label; break;
			case ComboBox comboBox: comboBox.PlaceholderText = label; break;
			default: throw new ArgumentOutOfRangeException(nameof(control));
		}
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(ElementTheme.Light)]
	[DataRow(ElementTheme.Dark)]
	public async Task When_ThemeApplied_Then_ErrorTemplatesResolve(ElementTheme theme)
	{
		// Arrange
		var container = CreateThemedContainer(theme);

		// Act
		var errorTemplate = container.Resources["MaterialInputValidationErrorTemplate"] as DataTemplate;
		var iconTemplate = container.Resources["DefaultCompactErrorIconTemplate"] as DataTemplate;

		// Assert
		Assert.IsNotNull(errorTemplate, "MaterialInputValidationErrorTemplate should resolve");
		Assert.IsNotNull(iconTemplate, "DefaultCompactErrorIconTemplate should resolve");
		Assert.IsInstanceOfType(errorTemplate.LoadContent(), typeof(ItemsControl));
		Assert.AreEqual(28d, container.Resources["MaterialInputValidationErrorIconColumnWidth"], "MaterialInputValidationErrorIconColumnWidth should resolve");
		Assert.AreEqual(20d, container.Resources["MaterialInputValidationInlineErrorsMinHeight"], "MaterialInputValidationInlineErrorsMinHeight should resolve");
		Assert.AreEqual(new Thickness(16, 4, 16, 0), container.Resources["MaterialInputValidationInlineErrorsMargin"], "MaterialInputValidationInlineErrorsMargin should resolve");

		var icon = iconTemplate.LoadContent() as Grid;
		Assert.IsNotNull(icon, "The compact error icon should be a Grid");
		Assert.IsInstanceOfType(ToolTipService.GetToolTip(icon), typeof(ToolTip), "The framework fills the icon's ToolTip with the errors");
		var glyph = icon.Children.OfType<Path>().SingleOrDefault();
		Assert.IsNotNull(glyph, "The compact error icon should draw the M3 error glyph");

		// The icon is painted with the theme's own ErrorBrush, in either theme.
		var probe = CreateErrorBrushProbe();
		container.Children.Add(probe);
		container.Children.Add(icon);
		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(icon);
		await UnitTestsUIContentHelper.WaitForIdle();

		var expected = (probe.Background as SolidColorBrush)?.Color;
		Assert.IsNotNull(expected, "ErrorBrush should resolve to a SolidColorBrush");
		Assert.AreEqual(expected, (glyph.Fill as SolidColorBrush)?.Color, "The icon should use the theme's ErrorBrush");
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(OutlinedTextBox, InputValidationKind.Compact)]
	[DataRow(OutlinedTextBox, InputValidationKind.Inline)]
	[DataRow(FilledTextBox, InputValidationKind.Compact)]
	[DataRow(FilledTextBox, InputValidationKind.Inline)]
	[DataRow(OutlinedPasswordBox, InputValidationKind.Compact)]
	[DataRow(OutlinedPasswordBox, InputValidationKind.Inline)]
	[DataRow(FilledPasswordBox, InputValidationKind.Compact)]
	[DataRow(FilledPasswordBox, InputValidationKind.Inline)]
	[DataRow(ComboBoxStyle, InputValidationKind.Compact)]
	[DataRow(ComboBoxStyle, InputValidationKind.Inline)]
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
		var probe = CreateErrorBrushProbe();
		var panel = new StackPanel();
		panel.Children.Add(control);
		panel.Children.Add(probe);
		container.Children.Add(panel);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(control);
		await UnitTestsUIContentHelper.WaitForIdle();

		// Assert: in error
		Assert.IsTrue(Validation.GetHasErrors(control), "The source's error should reach the control");

		var presenter = FindPart(control, "ErrorPresenter");
		var errorPart = FindPart(control, "ErrorBorderElement");
		Assert.IsNotNull(presenter, "ErrorPresenter should be realized while in error");
		Assert.IsNotNull(errorPart, "ErrorBorderElement should be part of the template");
		Assert.AreEqual(Visibility.Visible, presenter.Visibility, "ErrorPresenter should show while in error");
		Assert.AreEqual(Visibility.Visible, errorPart.Visibility, "The error outline should show while in error");

		var errorColor = (probe.Background as SolidColorBrush)?.Color;
		Assert.AreEqual(errorColor, GetErrorColor(errorPart), "The error outline should use the theme's ErrorBrush");

		// Drawn at the style's focused stroke, as M3 draws the error outline and active indicator.
		var focusedStroke = container.Resources[FocusedThicknessKey(styleKey)] switch
		{
			Thickness thickness => thickness.Top,
			double value => value,
			var other => throw new AssertFailedException($"Unexpected focused stroke {other}"),
		};
		Assert.AreEqual(focusedStroke, GetErrorStroke(errorPart), 0.5, "The error outline should take the style's focused thickness");

		var errorBounds = GetBounds(errorPart, control);
		var fieldBounds = GetFieldCell(control);
		Assert.AreEqual(fieldBounds.X, errorBounds.X, 0.5, "The error outline should start at the field's left edge");
		Assert.AreEqual(fieldBounds.Width, errorBounds.Width, 0.5, "The error outline should be as wide as the field");
		Assert.AreEqual(fieldBounds.Bottom, errorBounds.Bottom, 0.5, "The error outline should end at the field's bottom edge");

		var presenterRoot = (Grid)VisualTreeHelper.GetParent(presenter);
		if (kind == InputValidationKind.Compact)
		{
			Assert.AreEqual(1, Grid.GetColumn(presenter), "Compact: the icon sits in the icon column");
			Assert.IsTrue(presenter.ActualWidth > 0, "Compact: the icon column should have opened");

			var icon = (presenter as ContentPresenter)?.Content as Grid;
			Assert.IsNotNull(icon, "Compact: ErrorPresenter should hold the Material error icon, not the framework's");
			Assert.IsTrue(icon.Children.OfType<Path>().Any(), "Compact: the icon should draw the M3 error glyph");
			var toolTip = ToolTipService.GetToolTip(icon) as ToolTip;
			Assert.IsNotNull(toolTip?.Content, "Compact: the icon's tooltip should carry the errors");
			// The framework reuses the ErrorTemplate's content in the tooltip: the inline inset must not come with it.
			Assert.AreEqual(default(Thickness), (toolTip.Content as FrameworkElement)?.Margin, "Compact: the tooltip's errors should not take the inline margin");

			var iconBounds = GetBounds(presenter, control);
			Assert.AreEqual(fieldBounds.Right, iconBounds.X, 0.5, "Compact: the icon should sit beside the field, not over it");
			Assert.AreEqual(fieldBounds.Y + fieldBounds.Height / 2, iconBounds.Y + iconBounds.Height / 2, 1, "Compact: the icon should be centered on the field");
		}
		else
		{
			Assert.AreEqual(presenterRoot.RowDefinitions.Count - 1, Grid.GetRow(presenter), "Inline: the errors sit in the last row");
			Assert.AreEqual(0, Grid.GetColumn(presenter), "Inline: the errors span from the first column");

			// M3 supporting text: BodySmall in ErrorBrush, painted by the error template itself.
			var text = presenter.EnumerateDescendants().OfType<TextBlock>().FirstOrDefault(x => x.Text == ErrorMessage);
			Assert.IsNotNull(text, "Inline: ErrorPresenter should hold the error text");
			Assert.AreEqual(errorColor, (text.Foreground as SolidColorBrush)?.Color, "Inline: the error text should use the theme's ErrorBrush");
			Assert.AreEqual((double)container.Resources["BodySmallFontSize"], text.FontSize, "Inline: the error text should be BodySmall");

			var textBounds = GetBounds(text, control);
			Assert.AreEqual(fieldBounds.X + 16, textBounds.X, 0.5, "Inline: the error text should be inset 16px from the field's start");
			Assert.AreEqual(fieldBounds.Bottom + 4, textBounds.Y, 0.5, "Inline: the error text should sit 4px under the field");
		}

		// The field's own stroke gives way to the error outline.
		var resting = FindRestingStroke(control, styleKey);
		Assert.IsNotNull(resting);
		Assert.AreEqual(Visibility.Collapsed, resting.Visibility, "The field's own stroke should give way to the error outline while in error");

		// Act: the source clears its errors
		source.SetErrors();
		await UnitTestsUIContentHelper.WaitForIdle();

		// Assert: back to clean
		Assert.IsFalse(Validation.GetHasErrors(control), "The control should no longer be in error");
		Assert.AreEqual(Visibility.Collapsed, presenter.Visibility, "ErrorPresenter should hide once the errors clear");
		Assert.AreEqual(Visibility.Collapsed, errorPart.Visibility, "The error outline should hide once the errors clear");
		Assert.AreEqual(Visibility.Visible, resting.Visibility, "The field's own stroke should come back once the errors clear");
	}

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_ControlSetsItsOwnErrorTemplate_Then_InlineErrorsUseIt()
	{
		using var inputValidation = EnableInputValidation();

		// Arrange: a Material TextBox whose ErrorTemplate is replaced on the control, as the docs recommend
		var container = CreateThemedContainer();
		var control = CreateControl(OutlinedTextBox, container.Resources);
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
		var text = presenter.Content as TextBlock;
		Assert.IsNotNull(text, "ErrorPresenter should hold the custom template's content");
		Assert.AreEqual("custom", text.Text, "The inline errors should use the control's own ErrorTemplate");

		// The inline inset belongs to the template's error row, not to the default ErrorTemplate: a custom one gets it too.
		var fieldBounds = GetFieldCell(control);
		var textBounds = GetBounds(text, control);
		Assert.AreEqual(fieldBounds.X + 16, textBounds.X, 0.5, "A custom ErrorTemplate should be inset 16px from the field's start");
		Assert.AreEqual(fieldBounds.Bottom + 4, textBounds.Y, 0.5, "A custom ErrorTemplate should sit 4px under the field");
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(OutlinedTextBox)]
	[DataRow(FilledPasswordBox)]
	[DataRow(ComboBoxStyle)]
	public async Task When_ValidationResourcesOverridden_Then_TemplatesUseThem(string styleKey)
	{
		using var inputValidation = EnableInputValidation();

		// Arrange: lightweight overrides above the theme, as an app or page would declare them
		var container = CreateThemedContainer();
		container.Resources["MaterialInputValidationErrorIconColumnWidth"] = 40d;
		var compact = CreateControl(styleKey, container.Resources);
		Validation.SetMode(compact, InputValidationMode.Auto);
		BindValidatedProperty(compact, new ErrorSource(ErrorMessage));

		var inlineContainer = CreateThemedContainer();
		inlineContainer.Resources["MaterialInputValidationInlineErrorsMinHeight"] = 32d;
		inlineContainer.Resources["MaterialInputValidationInlineErrorsMargin"] = new Thickness(24, 8, 0, 0);
		var inline = CreateControl(styleKey, inlineContainer.Resources);
		Validation.SetMode(inline, InputValidationMode.Auto);
		Validation.SetKind(inline, InputValidationKind.Inline);
		BindValidatedProperty(inline, new ErrorSource());
		var inlineInError = CreateControl(styleKey, inlineContainer.Resources);
		Validation.SetMode(inlineInError, InputValidationMode.Auto);
		Validation.SetKind(inlineInError, InputValidationKind.Inline);
		BindValidatedProperty(inlineInError, new ErrorSource(ErrorMessage));
		var plain = CreateControl(styleKey, inlineContainer.Resources);

		container.Children.Add(compact);
		var inlinePanel = new StackPanel();
		inlinePanel.Children.Add(inline);
		inlinePanel.Children.Add(inlineInError);
		inlinePanel.Children.Add(plain);
		inlineContainer.Children.Add(inlinePanel);
		var root = new StackPanel();
		root.Children.Add(container);
		root.Children.Add(inlineContainer);

		UnitTestsUIContentHelper.Content = root;
		await UnitTestsUIContentHelper.WaitForLoaded(compact);
		await UnitTestsUIContentHelper.WaitForLoaded(inline);
		await UnitTestsUIContentHelper.WaitForLoaded(inlineInError);
		await UnitTestsUIContentHelper.WaitForLoaded(plain);
		await UnitTestsUIContentHelper.WaitForIdle();

		// Assert
		var presenter = FindPart(compact, "ErrorPresenter");
		Assert.IsNotNull(presenter);
		var iconColumn = ((Grid)VisualTreeHelper.GetParent(presenter)).ColumnDefinitions[1].ActualWidth;
		Assert.AreEqual(40, iconColumn, 0.5, "The compact icon column should open to the overridden width");
		Assert.AreEqual(plain.ActualHeight + 32, inline.ActualHeight, 0.5, "The inline error row should reserve the overridden height");

		var text = FindPart(inlineInError, "ErrorPresenter")?.EnumerateDescendants().OfType<TextBlock>().FirstOrDefault(x => x.Text == ErrorMessage);
		Assert.IsNotNull(text, "Inline: ErrorPresenter should hold the error text");
		var fieldBounds = GetFieldCell(inlineInError);
		var textBounds = GetBounds(text, inlineInError);
		Assert.AreEqual(fieldBounds.X + 24, textBounds.X, 0.5, "The inline errors should take the overridden margin's start");
		Assert.AreEqual(fieldBounds.Bottom + 8, textBounds.Y, 0.5, "The inline errors should take the overridden margin's top");
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(OutlinedTextBox)]
	[DataRow(FilledTextBox)]
	[DataRow(OutlinedPasswordBox)]
	[DataRow(FilledPasswordBox)]
	[DataRow(ComboBoxStyle)]
	public async Task When_FocusedThicknessOverridden_Then_ErrorStrokeFollows(string styleKey)
	{
		using var inputValidation = EnableInputValidation();

		// Arrange: the style's focused-stroke key overridden above the theme (every default is 2)
		var container = CreateThemedContainer();
		var key = FocusedThicknessKey(styleKey);
		container.Resources[key] = FocusedThicknessValue(container.Resources[key], 3);
		var control = CreateControl(styleKey, container.Resources);
		Validation.SetMode(control, InputValidationMode.Auto);
		BindValidatedProperty(control, new ErrorSource(ErrorMessage));
		container.Children.Add(control);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(control);
		await UnitTestsUIContentHelper.WaitForIdle();

		// Assert
		var errorPart = FindLoadedPart(control, "ErrorBorderElement");
		Assert.IsNotNull(errorPart, "The error state should load the error outline");
		Assert.AreEqual(3, GetErrorStroke(errorPart), 0.5, $"The error outline should follow {key}");

		// The Filled styles' error indicator is drawn over their focus indicator: both must follow the key, or a
		// focused control in error shows the focus color around the error indicator.
		if (IsFilled(styleKey))
		{
			var focusIndicator = FindPart(control, "FocusedBorder");
			Assert.IsNotNull(focusIndicator, "FocusedBorder should be part of the template");
			Assert.AreEqual(3, focusIndicator.ActualHeight, 0.5, $"The focus indicator should follow {key} too");
		}
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(InputValidationKind.Compact)]
	[DataRow(InputValidationKind.Inline)]
	public async Task When_ShownAfterBeingCollapsed_Then_ErrorStateShows(InputValidationKind kind)
	{
		using var inputValidation = EnableInputValidation();

		// Arrange: a control already in error, loaded inside a collapsed panel
		var container = CreateThemedContainer();
		var control = CreateControl(OutlinedTextBox, container.Resources);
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
		Assert.AreEqual(Visibility.Visible, FindPart(control, "ErrorBorderElement")?.Visibility, "The error outline should show once the control is shown");
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(OutlinedTextBox, InputValidationKind.Compact)]
	[DataRow(OutlinedTextBox, InputValidationKind.Inline)]
	[DataRow(FilledTextBox, InputValidationKind.Compact)]
	[DataRow(FilledTextBox, InputValidationKind.Inline)]
	[DataRow(OutlinedPasswordBox, InputValidationKind.Compact)]
	[DataRow(OutlinedPasswordBox, InputValidationKind.Inline)]
	[DataRow(FilledPasswordBox, InputValidationKind.Compact)]
	[DataRow(FilledPasswordBox, InputValidationKind.Inline)]
	[DataRow(ComboBoxStyle, InputValidationKind.Compact)]
	[DataRow(ComboBoxStyle, InputValidationKind.Inline)]
	public async Task When_NoErrors_Then_ValidationTakesNoSpaceButTheInlineRow(string styleKey, InputValidationKind kind)
	{
		using var inputValidation = EnableInputValidation();

		// Arrange: a clean validated control and an unvalidated one, both labelled
		var container = CreateThemedContainer();
		var validated = CreateControl(styleKey, container.Resources);
		var plain = CreateControl(styleKey, container.Resources);
		SetLabel(validated, "Label");
		SetLabel(plain, "Label");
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
		var reservedRow = kind == InputValidationKind.Inline ? (double)container.Resources["MaterialInputValidationInlineErrorsMinHeight"] : 0;
		var minHeight = (double)container.Resources[MinHeightKey(styleKey)];

		// Absolute sizes, not a comparison with the unvalidated control: both use the same template, so a change to
		// the clean layout would move them together. An unconstrained clean control is its style's MinHeight tall
		// and as wide as its container, as before validation support.
		Assert.AreEqual(minHeight, plain.ActualHeight, 0.5, "An unvalidated control should be its style's MinHeight tall");
		Assert.AreEqual(container.Width, plain.ActualWidth, 0.5, "An unvalidated control should fill its container");
		Assert.AreEqual(container.Width, validated.ActualWidth, 0.5, "A clean validated control should fill its container: no icon column");
		Assert.AreEqual(minHeight + reservedRow, validated.ActualHeight, 0.5, "A clean validated control should be its style's MinHeight tall, plus the Inline error row");

		// The field keeps the control's MinHeight: the Inline row adds to it rather than eating into it.
		var field = GetFieldCell(validated);
		var plainField = GetFieldCell(plain);
		Assert.AreEqual(container.Width, field.Width, 0.5, "The field should reach the control's right edge: the icon column takes no space");
		Assert.AreEqual(minHeight, field.Height, 0.5, "The field should be its style's MinHeight tall, with only the Inline error row under it");
		Assert.AreEqual(container.Width, plainField.Width, 0.5, "An unvalidated control's field should fill it");
		Assert.AreEqual(minHeight, plainField.Height, 0.5, "An unvalidated control's field should fill it");
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(OutlinedTextBox)]
	[DataRow(FilledTextBox)]
	[DataRow(OutlinedPasswordBox)]
	[DataRow(FilledPasswordBox)]
	[DataRow(ComboBoxStyle)]
	public async Task When_InlineWithFixedHeight_Then_ErrorRowComesOutOfTheField(string styleKey)
	{
		using var inputValidation = EnableInputValidation();

		// Arrange: an Inline control whose Height is fixed at its style's MinHeight, so there is no room to grow
		var container = CreateThemedContainer();
		var minHeight = (double)container.Resources[MinHeightKey(styleKey)];
		var control = CreateControl(styleKey, container.Resources);
		control.Height = minHeight;
		control.VerticalAlignment = VerticalAlignment.Top;
		Validation.SetMode(control, InputValidationMode.Auto);
		Validation.SetKind(control, InputValidationKind.Inline);
		BindValidatedProperty(control, new ErrorSource());
		container.Children.Add(control);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(control);
		await UnitTestsUIContentHelper.WaitForIdle();

		// Assert: the documented limitation. The control keeps its Height and the error row keeps its reserve, so the
		// field cell gets what is left and the field (which still asks for MinHeight) is clipped to it.
		var reservedRow = (double)container.Resources["MaterialInputValidationInlineErrorsMinHeight"];
		Assert.AreEqual(minHeight, control.ActualHeight, 0.5, "The control should keep its fixed Height");
		Assert.AreEqual(minHeight - reservedRow, GetFieldCell(control).Height, 0.5, "The error row should come out of the field cell");
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(OutlinedTextBox)]
	[DataRow(FilledTextBox)]
	[DataRow(OutlinedPasswordBox)]
	[DataRow(FilledPasswordBox)]
	[DataRow(ComboBoxStyle)]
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
		Assert.IsNull(FindLoadedPart(validated, "ErrorBorderElement"), "The error outline should not load");
		var minHeight = (double)container.Resources[MinHeightKey(styleKey)];
		Assert.AreEqual(container.Width, validated.ActualWidth, 0.5, "The control should fill its container: no icon column");
		Assert.AreEqual(minHeight, validated.ActualHeight, 0.5, "The control should be its style's MinHeight tall: no Inline error row");
		Assert.AreEqual(plain.ActualWidth, validated.ActualWidth, 0.5, "The control should be as wide as one without validation");
		Assert.AreEqual(plain.ActualHeight, validated.ActualHeight, 0.5, "The control should be as tall as one without validation");
	}

	[TestMethod]
	[RunsOnUIThread]
	[DataRow(OutlinedTextBox)]
	[DataRow(FilledTextBox)]
	[DataRow(OutlinedPasswordBox)]
	[DataRow(FilledPasswordBox)]
	[DataRow(ComboBoxStyle)]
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

		var errorPart = FindPart(control, "ErrorBorderElement");
		var resting = FindRestingStroke(control, styleKey);
		Assert.IsNotNull(errorPart);
		Assert.IsNotNull(resting);
		void AssertErrorLook(string when)
		{
			Assert.AreEqual(Visibility.Visible, errorPart.Visibility, $"The error outline should stay {when}");
			Assert.AreEqual(Visibility.Collapsed, resting.Visibility, $"The field's own stroke should stay hidden {when}");
			Assert.AreEqual((probe.Background as SolidColorBrush)?.Color, GetErrorColor(errorPart), $"The error outline should use the theme's ErrorBrush {when}");
		}

		AssertErrorLook("in error");

		// Act + Assert: focused (the common and focus states must not clear it)
		Assert.IsTrue(control.Focus(FocusState.Programmatic), "The control should take focus");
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
	[DataRow(OutlinedTextBox)]
	[DataRow(FilledTextBox)]
	[DataRow(OutlinedPasswordBox)]
	[DataRow(FilledPasswordBox)]
	[DataRow(ComboBoxStyle)]
	public async Task When_FirstErrorAfterThemeSwitch_Then_ErrorPartsLoadInTheCurrentTheme(string styleKey)
	{
		using var inputValidation = EnableInputValidation();

		// Arrange: a clean control in Light, next to a probe that tracks the theme's ErrorBrush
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

		// Assert: a control that has never been in error has not loaded its error parts
		Assert.IsNull(FindLoadedPart(control, "ErrorBorderElement"), "A clean control should not load the error outline");
		Assert.IsNull(FindLoadedPart(control, "ErrorPresenter"), "A clean control should not load ErrorPresenter");

		// Act: the theme switches, then the first error arrives
		container.RequestedTheme = ElementTheme.Dark;
		await UnitTestsUIContentHelper.WaitForIdle();
		source.SetErrors(ErrorMessage);
		await UnitTestsUIContentHelper.WaitForIdle();

		// Assert: the error state loaded the outline, painted with the Dark ErrorBrush
		var errorPart = FindLoadedPart(control, "ErrorBorderElement");
		Assert.IsNotNull(errorPart, "The error state should load the error outline");
		Assert.AreEqual(Visibility.Visible, errorPart.Visibility, "The error outline should show");
		Assert.AreEqual((probe.Background as SolidColorBrush)?.Color, GetErrorColor(errorPart), "The error outline should use the Dark ErrorBrush");
	}

	/// <summary>
	/// The Filled templates' visual state groups moved to a new template root, above <c>Root</c>, to hold the error
	/// column and row. Guards that their own states still reach the parts they set.
	/// </summary>
	[TestMethod]
	[RunsOnUIThread]
	[DataRow(FilledTextBox, "FilledTextBox")]
	[DataRow(FilledPasswordBox, "FilledPasswordBox")]
	public async Task When_FilledStyleDisabledThenFocused_Then_CommonStatesStillApply(string styleKey, string keyPrefix)
	{
		// Arrange: a disabled Filled control, next to probes that resolve the expected backgrounds
		var container = CreateThemedContainer();
		var control = CreateControl(styleKey, container.Resources);
		control.IsEnabled = false;
		Border CreateBackgroundProbe(string key) => (Border)XamlReader.Load($$"""
			<Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
					Width="1"
					Height="1"
					Background="{ThemeResource {{key}}}" />
			""");
		var disabledProbe = CreateBackgroundProbe($"{keyPrefix}BackgroundDisabled");
		var focusedProbe = CreateBackgroundProbe($"{keyPrefix}BackgroundFocused");
		var panel = new StackPanel();
		panel.Children.Add(control);
		panel.Children.Add(disabledProbe);
		panel.Children.Add(focusedProbe);
		container.Children.Add(panel);

		UnitTestsUIContentHelper.Content = container;
		await UnitTestsUIContentHelper.WaitForLoaded(control);
		await UnitTestsUIContentHelper.WaitForIdle();

		var root = FindPart(control, "Root") as Grid;
		var focusedScale = FindPart(control, "FocusedBorder")?.RenderTransform as ScaleTransform;
		Assert.IsNotNull(root, "Root should be part of the template");
		Assert.IsNotNull(focusedScale, "The focused indicator's ScaleTransform should be part of the template");
		void AssertBackground(Border probe, string when)
		{
			var expected = (SolidColorBrush)probe.Background;
			var actual = root.Background as SolidColorBrush;
			Assert.AreEqual(expected.Color, actual?.Color, $"Root should take the {when} background color");
			Assert.AreEqual(expected.Opacity, actual?.Opacity ?? double.NaN, 0.001, $"Root should take the {when} background opacity");
		}

		// Assert: disabled
		Assert.AreEqual("Disabled", GetCurrentState(control, "CommonStates"), "The control should be in the Disabled state");
		AssertBackground(disabledProbe, "disabled");

		// Act: enabled and focused
		control.IsEnabled = true;
		await UnitTestsUIContentHelper.WaitForIdle();
		Assert.IsTrue(control.Focus(FocusState.Programmatic), "The control should take focus");
		await UnitTestsUIContentHelper.WaitForIdle();

		// Assert: focused, with the focused indicator growing to full width
		Assert.AreEqual("Focused", GetCurrentState(control, "CommonStates"), "The control should be in the Focused state");
		AssertBackground(focusedProbe, "focused");
		Assert.IsTrue(await TestHelper.TryWaitFor(() => focusedScale.ScaleX == 1, TimeSpan.FromSeconds(2)), $"The focused indicator should scale to full width (ScaleX {focusedScale.ScaleX})");
	}

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_ModeDisabledThenAuto_Then_ValidationDisablesAndReturns()
	{
		using var inputValidation = EnableInputValidation();

		// Arrange: a control in error
		var container = CreateThemedContainer();
		var control = CreateControl(OutlinedTextBox, container.Resources);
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
		Assert.AreEqual(Visibility.Visible, FindPart(control, "ErrorBorderElement")?.Visibility, "The error outline should show again");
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
		var control = CreateControl(OutlinedTextBox, container.Resources);
		Validation.SetMode(control, InputValidationMode.Auto);
		BindValidatedProperty(control, source);
		container.Children.Add(control);
		await UnitTestsUIContentHelper.WaitForLoaded(control);
		await UnitTestsUIContentHelper.WaitForIdle();

		Assert.IsTrue(Validation.GetHasErrors(control), "The control should be subscribed to the source");
		_removedControl = new WeakReference<Control>(control);
	}
}
#endif

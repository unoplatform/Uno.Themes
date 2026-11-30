namespace Uno.Themes.Samples.Content.Controls;

[SamplePage(SampleCategory.Helpers, "Input Validation", Description = "TextBox, PasswordBox, AutoSuggestBox and ComboBox presenting INotifyDataErrorInfo errors through the theme's validation visual states.", SupportedDesigns = new[] { Design.Simple })]
public sealed partial class InputValidationSamplePage : Page
{
#if HAS_UNO
	// Input validation is off by default, and the switch is process-wide: one Uno.UI serves every head that
	// ThemesSampleApp hosts. This page turns it on only while it is shown, and puts the previous value back after.
	private readonly bool _wasInputValidationEnabled = Uno.UI.FeatureConfiguration.InputValidation.IsEnabled;
#endif

	public InputValidationSamplePage()
	{
#if HAS_UNO
		// Uno reads the switch when each binding is set, so it must be on before InitializeComponent registers the
		// page's bindings, and on whenever the page is shown again.
		Uno.UI.FeatureConfiguration.InputValidation.IsEnabled = true;
		Loaded += (_, _) => Uno.UI.FeatureConfiguration.InputValidation.IsEnabled = true;
		Unloaded += (_, _) => Uno.UI.FeatureConfiguration.InputValidation.IsEnabled = _wasInputValidationEnabled;
#endif

		this.InitializeComponent();
	}
}

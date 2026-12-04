namespace Uno.Themes.Samples.Content.Controls;

[SamplePage(SampleCategory.Helpers, "Input Validation", Description = "Input controls presenting INotifyDataErrorInfo errors through the theme's validation visual states.", SupportedDesigns = new[] { Design.Material, Design.Simple })]
public sealed partial class InputValidationSamplePage : Page
{
#if HAS_UNO
	// Input validation is off by default, and the switch is process-wide: one Uno.UI serves every head that
	// ThemesSampleApp hosts. This page turns it on only while it is shown, and puts the previous value back after.
	// Instances count themselves, so a second page created while the first is still loaded (navigating to it again)
	// neither snapshots the page's own "on" nor turns the switch off under the page still shown.
	private static int _instancesHoldingSwitch;
	private static bool _switchBeforeFirstInstance;
	private bool _holdsSwitch;
#endif

	public InputValidationSamplePage()
	{
#if HAS_UNO
		// Uno reads the switch when each binding is set, so it must be on before InitializeComponent registers the
		// page's bindings, and on whenever the page is shown again.
		HoldSwitch();
		Loaded += (_, _) => HoldSwitch();
		Unloaded += (_, _) => ReleaseSwitch();
#endif

		this.InitializeComponent();
	}

#if HAS_UNO
	private void HoldSwitch()
	{
		if (_holdsSwitch)
		{
			return;
		}

		_holdsSwitch = true;
		if (_instancesHoldingSwitch++ == 0)
		{
			_switchBeforeFirstInstance = Uno.UI.FeatureConfiguration.InputValidation.IsEnabled;
		}

		Uno.UI.FeatureConfiguration.InputValidation.IsEnabled = true;
	}

	private void ReleaseSwitch()
	{
		if (!_holdsSwitch)
		{
			return;
		}

		_holdsSwitch = false;
		if (--_instancesHoldingSwitch == 0)
		{
			Uno.UI.FeatureConfiguration.InputValidation.IsEnabled = _switchBeforeFirstInstance;
		}
	}
#endif
}

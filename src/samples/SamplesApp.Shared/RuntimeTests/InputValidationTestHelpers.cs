#nullable enable

// Uno targets only: input validation is an Uno Platform feature.
#if HAS_UNO
using System;
using System.Collections;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;
using Uno.Themes.Samples.Helpers;
using Uno.UI.RuntimeTests;
using Windows.Foundation;

namespace Uno.Themes.Samples.RuntimeTests;

/// <summary>
/// Helpers shared by the input validation runtime tests of each design system (Simple, Material): the
/// FeatureConfiguration.InputValidation switch, an INotifyDataErrorInfo source, the binding a validated control
/// gets, and lookups into the framework's validation template contract.
/// </summary>
internal static class InputValidationTestHelpers
{
	/// <summary>Snapshots FeatureConfiguration.InputValidation.IsEnabled and puts it back on dispose.</summary>
	public static IDisposable PreserveInputValidationFlag()
	{
		var wasEnabled = Uno.UI.FeatureConfiguration.InputValidation.IsEnabled;
		return new ActionDisposable(() => Uno.UI.FeatureConfiguration.InputValidation.IsEnabled = wasEnabled);
	}

	/// <summary>
	/// Turns input validation on until disposed. Uno reads the switch when each binding is set and on every
	/// validation state change, so it must stay on for as long as the test's controls validate.
	/// </summary>
	public static IDisposable EnableInputValidation()
	{
		var scope = PreserveInputValidationFlag();
		Uno.UI.FeatureConfiguration.InputValidation.IsEnabled = true;
		return scope;
	}

	/// <summary>Binds the property each control type validates, the way an app would: through its DataContext.</summary>
	public static void BindValidatedProperty(Control control, ErrorSource source)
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

	public static FrameworkElement? FindPart(Control control, string name) =>
		control.EnumerateDescendants().OfType<FrameworkElement>().FirstOrDefault(x => x.Name == name);

	/// <summary>Finds a template part that is loaded: not there at all, or still an x:Load placeholder, gives null.</summary>
	public static FrameworkElement? FindLoadedPart(Control control, string name) =>
		FindPart(control, name) is { } part and not ElementStub ? part : null;

	/// <summary>A 1px Border painted with ErrorBrush: once in the tree, its Background tracks the theme it sits in.</summary>
	public static Border CreateErrorBrushProbe() => (Border)XamlReader.Load("""
		<Border xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
				Width="1"
				Height="1"
				Background="{ThemeResource ErrorBrush}" />
		""");

	/// <summary>Gets the name of the current state of a visual state group declared on the control's template root.</summary>
	public static string? GetCurrentState(Control control, string groupName) =>
		VisualTreeHelper.GetChild(control, 0) is FrameworkElement root
			? VisualStateManager.GetVisualStateGroups(root).FirstOrDefault(x => x.Name == groupName)?.CurrentState?.Name
			: null;

	public static Rect GetBounds(FrameworkElement element, UIElement relativeTo) =>
		element.TransformToVisual(relativeTo).TransformBounds(new Rect(0, 0, element.ActualWidth, element.ActualHeight));

	/// <summary>Runs the GC in its own frame, so the caller's locals can't keep what it tracks alive.</summary>
	[MethodImpl(MethodImplOptions.NoInlining)]
	public static async Task CollectGarbage()
	{
		for (var i = 0; i < 3; i++)
		{
			GC.Collect();
			GC.WaitForPendingFinalizers();
			await UnitTestsUIContentHelper.WaitForIdle();
		}
	}

	/// <summary>A one-property INotifyDataErrorInfo source whose errors are set by the test.</summary>
	public sealed class ErrorSource : INotifyPropertyChanged, INotifyDataErrorInfo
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

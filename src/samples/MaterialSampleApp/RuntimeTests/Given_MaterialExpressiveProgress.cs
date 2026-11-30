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
using ProgressBar = Microsoft.UI.Xaml.Controls.ProgressBar;

namespace Uno.Themes.Samples.RuntimeTests;

/// <summary>
/// Verifies the Material 3 linear progress indicator of the v3 style set (md.comp.progress-indicator.linear).
/// </summary>
[TestClass]
public class Given_MaterialExpressiveProgress
{
	[TestMethod]
	[RunsOnUIThread]
	public async Task When_ProgressBarIsDeterminate_Then_TheTrackFollowsAGapAndEndsInAStopIndicator()
	{
		var host = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left };
		host.Resources.MergedDictionaries.Add(new MaterialExpressiveTheme());
		var bar = new ProgressBar { Width = 200, Value = 50, Style = (Style)host.Resources["MaterialProgressBarStyle"] };
		host.Children.Add(bar);

		UnitTestsUIContentHelper.Content = host;
		await UnitTestsUIContentHelper.WaitForLoaded(bar);
		await UnitTestsUIContentHelper.WaitForIdle();

		FrameworkElement Part(string name) => bar.FindFirstDescendant<FrameworkElement>(e => e.Name == name)
			?? throw new AssertFailedException($"The ProgressBar template should have a {name} part");
		double Left(FrameworkElement e) => e.TransformToVisual(bar).TransformPoint(default).X;

		var indicator = Part("DeterminateProgressBarIndicator");
		var track = (Border)Part("ProgressBarTrack");
		var stop = Part("StopIndicator");

		Assert.AreEqual(4, bar.ActualHeight, 0.5, "md.comp.progress-indicator.linear.height");
		Assert.AreEqual(100, indicator.ActualWidth, 1.0, "The indicator covers half the bar at 50%");
		Assert.AreEqual(4, Left(track) - (Left(indicator) + indicator.ActualWidth), 0.5, "track-active-indicator-space");
		Assert.AreEqual(200, Left(track) + track.ActualWidth, 0.5, "The track runs to the end of the bar");
		Assert.AreEqual(4, stop.ActualWidth, 0.5, "stop indicator size");
		Assert.AreEqual(Left(track) + track.ActualWidth, Left(stop) + stop.ActualWidth, 0.5, "The stop indicator sits at the end of the track");

		// These roles have the same values in v2 and v3, so a container-scoped v3 theme is valid on both CI legs.
		Assert.AreEqual((Color)host.Resources["SecondaryContainerColor"], ((SolidColorBrush)track.Background).Color, "track");
		Assert.AreEqual((Color)host.Resources["PrimaryColor"], ((SolidColorBrush)((Shape)stop).Fill).Color, "stop indicator");
	}

	[TestMethod]
	[RunsOnUIThread]
	public async Task When_ProgressBarIsIndeterminate_Then_TheTrackSpansTheBarWithoutAStopIndicator()
	{
		var host = new StackPanel { HorizontalAlignment = HorizontalAlignment.Left };
		host.Resources.MergedDictionaries.Add(new MaterialExpressiveTheme());
		var bar = new ProgressBar { Width = 200, IsIndeterminate = true, Style = (Style)host.Resources["MaterialProgressBarStyle"] };
		host.Children.Add(bar);

		UnitTestsUIContentHelper.Content = host;
		await UnitTestsUIContentHelper.WaitForLoaded(bar);
		await UnitTestsUIContentHelper.WaitForIdle();

		var track = bar.FindFirstDescendant<Border>(b => b.Name == "ProgressBarTrack");
		var stop = bar.FindFirstDescendant<Ellipse>(e => e.Name == "StopIndicator");
		Assert.IsNotNull(track, "The template should have a ProgressBarTrack");
		Assert.IsNotNull(stop, "The template should have a StopIndicator");

		Assert.AreEqual(200, track.ActualWidth, 0.5, "The indeterminate track spans the whole bar");
		Assert.AreEqual(Visibility.Collapsed, stop.Visibility, "The stop indicator marks a determinate end only");
	}
}

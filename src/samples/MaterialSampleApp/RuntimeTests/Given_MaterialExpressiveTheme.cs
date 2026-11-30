#nullable enable

using System;
using System.Linq;
using Microsoft.UI.Xaml;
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

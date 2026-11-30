using System.Text.Json.Nodes;

namespace Uno.Themes.MaterialTokens.Tests;

[TestClass]
public class Given_XamlEmitter
{
	private static readonly TokenMap EmptyMap = new() { Outputs = [], ColorRoles = new() { ["inverse-surface"] = "SurfaceInverse" } };

	private static string Element(string @as, TokenValue value, string? property = null)
		=> XamlEmitter.Element(new MapResource { Key = "K", Token = "t", As = @as, Property = property }, value, EmptyMap);

	[TestMethod]
	public void When_NumbersAreEmitted_Then_TheyUseInvariantFormatting()
	{
		Assert.AreEqual("<x:Double x:Key=\"K\">0.38</x:Double>", Element("Double", TokenValue.Number(0.38)));
		Assert.AreEqual("<Duration x:Key=\"K\">0:0:0.05</Duration>", Element("Duration", TokenValue.Duration(50)));
		Assert.AreEqual("<x:String x:Key=\"K\">0.05,0.7,0.1,1</x:String>", Element("KeySpline", TokenValue.Cubic(0.05, 0.7, 0.1, 1)));
		Assert.AreEqual("<Thickness x:Key=\"K\">1.5</Thickness>", Element("Thickness", TokenValue.Number(1.5)));
		Assert.AreEqual("<Thickness x:Key=\"K\">16,0,16,0</Thickness>", Element("HorizontalThickness", TokenValue.Number(16)));
	}

	[TestMethod]
	public void When_ShapesAreEmitted_Then_UniformCornersCollapseAndCircularShapesAreRejected()
	{
		Assert.AreEqual("<CornerRadius x:Key=\"K\">12</CornerRadius>", Element("CornerRadius", TokenValue.Shape("rounded", 12, 12, 12, 12)));
		Assert.AreEqual("<CornerRadius x:Key=\"K\">28,28,0,0</CornerRadius>", Element("CornerRadius", TokenValue.Shape("rounded", 28, 28, 0, 0)));
		Assert.ThrowsExactly<FormatException>(() => Element("CornerRadius", TokenValue.Shape("circular", 0, 0, 0, 0)));
	}

	[TestMethod]
	public void When_TypeStylePartsAreEmitted_Then_TheyMatchTheHandWrittenTypeScale()
	{
		var labelMedium = TokenValue.Typescale("Roboto", 12, 500, 16, 0.5);

		Assert.AreEqual("<x:Double x:Key=\"K\">12</x:Double>", Element("Double", labelMedium, "size"));
		Assert.AreEqual("<x:String x:Key=\"K\">Medium</x:String>", Element("FontWeight", labelMedium, "weight"));
		// 0.5 / 12 × 1000 = 41.67, truncated like Typography.xaml's LabelMediumCharacterSpacing.
		Assert.AreEqual("<x:Int32 x:Key=\"K\">41</x:Int32>", Element("CharacterSpacing", labelMedium));
	}

	[TestMethod]
	public void When_ColorRolesAreAliased_Then_UnoRoleNamesAreUsed()
	{
		Assert.AreEqual("<StaticResource x:Key=\"K\" ResourceKey=\"OnPrimaryContainerBrush\" />", Element("BrushAlias", TokenValue.ColorRole("on-primary-container")));
		Assert.AreEqual("<StaticResource x:Key=\"K\" ResourceKey=\"SurfaceInverseColor\" />", Element("ColorAlias", TokenValue.ColorRole("inverse-surface")));
	}

	[TestMethod]
	public void When_ThemedOutputIsRendered_Then_EachThemeReadsItsContext()
	{
		var tokens = Database(("md.sys.color.on-primary-container@light", TokenValue.ColorRole("on-primary")), ("md.sys.color.on-primary-container@dark", TokenValue.ColorRole("primary")));
		var map = new TokenMap
		{
			Outputs =
			[
				new MapOutput
				{
					File = "a.xaml",
					Description = "d",
					Themes = new() { ["Light"] = "light", ["Default"] = "dark" },
					Resources = [new MapResource { Key = "K", Token = "md.sys.color.on-primary-container", As = "BrushAlias" }],
				},
			],
		};

		var xaml = XamlEmitter.Render(map, tokens)["a.xaml"];

		StringAssert.Contains(xaml, "<ResourceDictionary x:Key=\"Light\">\n\t\t\t<StaticResource x:Key=\"K\" ResourceKey=\"OnPrimaryBrush\" />");
		StringAssert.Contains(xaml, "<ResourceDictionary x:Key=\"Default\">\n\t\t\t<StaticResource x:Key=\"K\" ResourceKey=\"PrimaryBrush\" />");
	}

	[TestMethod]
	public void When_MapIsInvalid_Then_EveryProblemIsReported()
	{
		var tokens = Database(("md.a", TokenValue.Number(1)));
		var map = new TokenMap
		{
			Outputs =
			[
				new MapOutput
				{
					File = "a.xaml",
					Description = "d",
					Resources =
					[
						new MapResource { Key = "A", Token = "md.missing", As = "Double" },
						new MapResource { Key = "B", Token = "md.a", As = "KeySpline" },
						new MapResource { Key = "B", Token = "md.a", As = "Double" },
					],
				},
			],
		};

		var error = Assert.ThrowsExactly<InvalidOperationException>(() => XamlEmitter.Render(map, tokens));

		StringAssert.Contains(error.Message, "A ← md.missing");
		StringAssert.Contains(error.Message, "B ← md.a: expected a cubic token");
		StringAssert.Contains(error.Message, "Key 'B' is generated more than once");
	}

	private static TokenDatabase Database(params (string Name, TokenValue Value)[] tokens) => new()
	{
		Sources = [new SourceInfo("flutter", "flutter/packages", "0123456789", "38.2.83", "BSD-3-Clause")],
		Issues = [],
		Tokens = new SortedDictionary<string, Token>(tokens.ToDictionary(t => t.Name, t => new Token { Name = t.Name, Value = t.Value, From = "flutter" }), StringComparer.Ordinal),
	};
}

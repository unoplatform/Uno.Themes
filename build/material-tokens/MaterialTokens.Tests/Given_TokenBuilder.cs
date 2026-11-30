namespace Uno.Themes.MaterialTokens.Tests;

[TestClass]
public class Given_TokenBuilder
{
	private static readonly SourceInfo[] Sources = [new("compose", "androidx/androidx", "c", "41.1.19", "Apache-2.0"), new("flutter", "flutter/packages", "f", "38.2.83", "BSD-3-Clause")];

	private static TokenDatabase Build(string flutter, string compose, string composeVersion = "41.1.19")
		=> TokenBuilder.Build(
			[DartTokenParser.Parse("f.dart", "// Version: 38.2.83\n" + flutter)],
			[KotlinTokenParser.Parse("c.kt", $"// VERSION: {composeVersion}\n" + compose)],
			Sources);

	private const string ColorRoles = """
		enum TokenColorRole {
		  /// md.sys.color.primary
		  primary,
		  /// md.sys.color.on-surface
		  onSurface,
		}
		""";

	[TestMethod]
	public void When_SourcesAgree_Then_TheTokenIsConfirmedByBoth()
	{
		var tokens = Build(ColorRoles + "\n" + """
			class TokenButtonFilled {
			  /// md.comp.button.filled.container.color
			  static const TokenColorRole containerColor = TokenColorRole.primary;
			}
			""", """
			internal object FilledButtonTokens {
			    inline val ContainerColor: ColorToken
			        get() = ColorSchemeKeyTokens.Primary
			}
			""");

		var token = tokens.Get("md.comp.button.filled.container.color");
		Assert.AreEqual("both", token.From);
		Assert.AreEqual(TokenValue.ColorRole("primary").Canonical, token.Value.Canonical);
		Assert.AreEqual(0, tokens.Tokens.Keys.Count(k => k.StartsWith("compose:", StringComparison.Ordinal)), "an aligned member is not also a Compose-only token");
	}

	[TestMethod]
	[DataRow("41.1.19", false, "compose")]
	[DataRow("41.1.19", true, "flutter")]
	[DataRow("v0_210", false, "flutter")]
	public void When_SourcesDisagree_Then_TheNewerUnflaggedValueWins(string composeVersion, bool outdated, string expectedFrom)
	{
		var marker = outdated ? "    // TODO(b/588071802): This value is outdated\n" : "";
		var tokens = Build("""
			class TokenButtonSmall {
			  /// md.comp.button.small.container.height
			  static const double containerHeight = 40.00;
			}
			""", $$"""
			internal object ButtonSmallTokens {
			{{marker}}    inline val ContainerHeight: androidx.compose.ui.unit.Dp
			        get() = 36.0.dp
			}
			""", composeVersion);

		var token = tokens.Get("md.comp.button.small.container.height");
		Assert.AreEqual(expectedFrom, token.From);
		Assert.AreEqual(expectedFrom == "compose" ? 36 : 40, token.Value.AsNumber());
		Assert.AreEqual(expectedFrom == "compose" ? 40 : 36, token.Other!.AsNumber(), "the losing value is kept for review");
	}

	[TestMethod]
	public void When_AnMdNameIsSharedByClasses_Then_EachGetsAContextFromItsClassName()
	{
		var tokens = Build("""
			class TokenColorLight {
			  /// md.sys.color.primary
			  static const String primary = '0xFF6750A4';
			}
			class TokenColorDarkHighContrast {
			  /// md.sys.color.primary
			  static const String primary = '0xFFF2EDFF';
			}
			class TokenMotion {
			  /// md.sys.motion.spring.fast.spatial.damping
			  static const double springFastSpatialDamping = 0.90;
			}
			class TokenMotionExpressive {
			  /// md.sys.motion.spring.fast.spatial.damping
			  static const double springFastSpatialDamping = 0.60;
			}
			""", "");

		Assert.AreEqual("#FF6750A4", tokens.Get("md.sys.color.primary@light").Value.Value.GetValue<string>());
		Assert.AreEqual("#FFF2EDFF", tokens.Get("md.sys.color.primary@dark-high-contrast").Value.Value.GetValue<string>());
		Assert.AreEqual(0.9, tokens.Get("md.sys.motion.spring.fast.spatial.damping@standard").Value.AsNumber());
		Assert.AreEqual(0.6, tokens.Get("md.sys.motion.spring.fast.spatial.damping@expressive").Value.AsNumber());
	}

	[TestMethod]
	[DataRow(true, "flutter", null)]
	[DataRow(false, "compose", "md.sys.shape.corner.medium")]
	public void When_SourcesDisagree_Then_TheRefBelongsToTheWinningValue(bool composeOutdated, string expectedFrom, string? expectedRef)
	{
		var marker = composeOutdated ? "    // TODO(b/588071802): This value is outdated\n" : "";
		var tokens = Build("""
			class TokenShape {
			  /// md.sys.shape.corner.medium
			  static const ShapeStruct cornerMedium = ShapeStruct(family: 'SHAPE_FAMILY_ROUNDED_CORNERS', topLeft: 12.00, topRight: 12.00, bottomLeft: 12.00, bottomRight: 12.00);
			}
			class TokenButtonSmall {
			  /// md.comp.button.small.selected.container.shape.square
			  static const ShapeStruct selectedContainerShapeSquare = ShapeStruct(family: 'SHAPE_FAMILY_CIRCULAR', topLeft: 0.00, topRight: 0.00, bottomLeft: 0.00, bottomRight: 0.00);
			}
			""", $$"""
			internal object ShapeTokens {
			    val CornerMedium = RoundedCornerShape(12.0.dp)
			}
			internal object ButtonSmallTokens {
			{{marker}}    inline val SelectedContainerShapeSquare: ShapeToken
			        get() = ShapeKeyTokens.CornerMedium
			}
			""");

		var token = tokens.Get("md.comp.button.small.selected.container.shape.square");
		Assert.AreEqual(expectedFrom, token.From);
		Assert.AreEqual(expectedRef, token.Ref, "a ref describing the losing value must not be kept");
	}

	[TestMethod]
	public void When_AFlutterTokenHasNoMdName_Then_ItIsReportedAsAnIssue()
	{
		var tokens = Build("""
			class TokenX {
			  static const double width = 4.00;
			}
			""", "");

		Assert.AreEqual(1, tokens.Issues.Count(i => i.Contains("TokenX.width: no /// md.* name", StringComparison.Ordinal)));
	}

	[TestMethod]
	public void When_ComposeReferencesAShapeKey_Then_TheShapeValueAndItsMdNameAreKept()
	{
		// Flutter inlines component shapes; only Compose says which system shape they are.
		var tokens = Build("""
			class TokenShape {
			  /// md.sys.shape.corner.medium
			  static const ShapeStruct cornerMedium = ShapeStruct(family: 'SHAPE_FAMILY_ROUNDED_CORNERS', topLeft: 12.00, topRight: 12.00, bottomLeft: 12.00, bottomRight: 12.00);
			}
			class TokenButtonSmall {
			  /// md.comp.button.small.container.shape.square
			  static const ShapeStruct containerShapeSquare = ShapeStruct(family: 'SHAPE_FAMILY_ROUNDED_CORNERS', topLeft: 12.00, topRight: 12.00, bottomLeft: 12.00, bottomRight: 12.00);
			}
			""", """
			internal object ShapeTokens {
			    val CornerMedium = RoundedCornerShape(12.0.dp)
			}
			internal object ShapeKeyTokens {
			    val CornerMedium = ShapeToken(12)
			}
			internal object ButtonSmallTokens {
			    inline val ContainerShapeSquare: ShapeToken
			        get() = ShapeKeyTokens.CornerMedium
			}
			""");

		var token = tokens.Get("md.comp.button.small.container.shape.square");
		Assert.AreEqual("both", token.From);
		Assert.AreEqual("md.sys.shape.corner.medium", token.Ref);
		Assert.IsFalse(tokens.Tokens.ContainsKey("compose:ShapeKeyTokens.CornerMedium"), "key objects are references, not tokens");
	}

	[TestMethod]
	public void When_ComposeDropsTheSetNameFromAMember_Then_TheMembersStillPair()
	{
		var tokens = Build("""
			class TokenList {
			  /// md.comp.list.list-item.between-space
			  static const double listItemBetweenSpace = 12.00;
			}
			""", """
			internal object ListTokens {
			    inline val ItemBetweenSpace: androidx.compose.ui.unit.Dp
			        get() = 12.0.dp
			    inline val ItemExpressiveGap: androidx.compose.ui.unit.Dp
			        get() = 2.0.dp
			}
			""");

		Assert.AreEqual("both", tokens.Get("md.comp.list.list-item.between-space").From);
		Assert.AreEqual(2, tokens.Get("compose:ListTokens.ItemExpressiveGap").Value.AsNumber(), "a member Flutter lacks stays available under its Compose name");
	}

	[TestMethod]
	public void When_TypeStylesDifferOnlyByFont_Then_TheyAgree()
	{
		// Compose leaves the font to the platform (FontFamily.SansSerif); Flutter names Roboto.
		var tokens = Build("""
			class TokenTypescale {
			  /// md.sys.typescale.label-large
			  static const TypescaleStruct labelLarge = TypescaleStruct(name: 'label-large', fontFamily: 'Roboto', fontSize: 14.00, fontWeight: 500, lineHeight: 20.00, letterSpacing: 0.10);
			}
			""", """
			internal object TypeScaleTokens {
			    inline val LabelLargeFont: androidx.compose.ui.text.font.FontFamily
			        get() = FontFamily.SansSerif
			    inline val LabelLargeLineHeight: androidx.compose.ui.unit.TextUnit
			        get() = 20.0.sp
			    inline val LabelLargeSize: androidx.compose.ui.unit.TextUnit
			        get() = 14.sp
			    inline val LabelLargeTracking: androidx.compose.ui.unit.TextUnit
			        get() = 0.1.sp
			    inline val LabelLargeWeight: androidx.compose.ui.text.font.FontWeight
			        get() = FontWeight.Medium
			}
			""");

		var token = tokens.Get("md.sys.typescale.label-large");
		Assert.AreEqual("both", token.From);
		Assert.AreEqual("Roboto", token.Value.Value["font"]!.GetValue<string>());
	}

	[TestMethod]
	public void When_AValueCannotBeInterpreted_Then_ItIsReportedAsAnIssue()
	{
		var tokens = Build("""
			class TokenX {
			  /// md.comp.x.width
			  static const double width = Unknown(4);
			}
			""", "");

		Assert.IsFalse(tokens.Tokens.ContainsKey("md.comp.x.width"));
		Assert.AreEqual(1, tokens.Issues.Count(i => i.Contains("TokenX.width", StringComparison.Ordinal)));
	}

	[TestMethod]
	public void When_DatabaseRoundTrips_Then_ItSerializesIdentically()
	{
		var tokens = Build(ColorRoles + "\n" + """
			class TokenButtonSmall {
			  /// md.comp.button.small.container.height
			  static const double containerHeight = 40.00;
			}
			""", """
			internal object ButtonSmallTokens {
			    inline val ContainerHeight: androidx.compose.ui.unit.Dp
			        get() = 36.0.dp
			}
			""");

		var json = tokens.Serialize();
		Assert.AreEqual(json, TokenDatabase.Deserialize(json).Serialize());
	}

	[TestMethod]
	[DataRow("IconButtonXSmall", "TokenIconButtonXsmall")]
	[DataRow("FilledButton", "TokenButtonFilled")]
	[DataRow("TypeScale", "TokenTypescale")]
	public void When_SetNamesDifferOnlyInWordOrderOrCase_Then_TheyAreTheSameSet(string compose, string flutter)
	{
		Assert.IsTrue(TokenBuilder.SameSet(flutter["Token".Length..], compose));
	}
}

namespace Uno.Themes.MaterialTokens.Tests;

[TestClass]
public class Given_TokenFileParsers
{
	// Excerpt of compose/material3/.../tokens/ButtonSmallTokens.kt (Apache-2.0, The Android Open Source Project).
	private const string ButtonSmallTokens = """
		// VERSION: 41.1.19
		// GENERATED CODE - DO NOT MODIFY BY HAND

		package androidx.compose.material3.tokens

		internal object ButtonSmallTokens {
		    // References
		    inline val ContainerShapeRound: ShapeToken
		        get() = ShapeKeyTokens.CornerFull

		    // TODO(b/588071802): This value is outdated, but updating it is a breaking visual change
		    inline val SelectedContainerShapeSquare: ShapeToken
		        get() = ShapeKeyTokens.CornerMedium

		    // Values
		    inline val ContainerHeight: androidx.compose.ui.unit.Dp
		        get() = 40.0.dp

		    inline val LeadingSpace: androidx.compose.ui.unit.Dp
		        get() = MeasurementTokens.Space200
		}
		""";

	// Excerpt of packages/material_ui/tool/gen_defaults/data/button_small.dart (BSD-3-Clause, The Flutter Authors).
	private const string ButtonSmallDart = """
		// Version: 38.2.83
		// dart format off

		class TokenButtonSmall {
		  /// md.comp.button.small.container.height
		  static const double containerHeight = 40.00;

		  /// md.comp.button.small.container.shape.round
		  static const ShapeStruct containerShapeRound = ShapeStruct(
		    family: 'SHAPE_FAMILY_CIRCULAR',
		    topLeft: 0.00,
		    topRight: 0.00,
		    bottomLeft: 0.00,
		    bottomRight: 0.00,
		  );

		  /// md.comp.button.small.pressed.container.corner-size.motion.spring.damping
		  static const double pressedContainerCornerSizeMotionSpringDamping =
		      TokenMotion.springFastSpatialDamping;
		}
		""";

	[TestMethod]
	public void When_KotlinObjectParsed_Then_ValuesUnitsAndOutdatedMarkersAreRead()
	{
		var file = KotlinTokenParser.Parse("ButtonSmallTokens.kt", ButtonSmallTokens);

		Assert.AreEqual("41.1.19", file.Version);
		CollectionAssert.AreEqual(new[] { "ContainerShapeRound", "SelectedContainerShapeSquare", "ContainerHeight", "LeadingSpace" }, file.Declarations.Select(d => d.Member).ToArray());
		Assert.AreEqual(new NumberExpr(40, "dp"), file.Declarations.Single(d => d.Member == "ContainerHeight").Expr);
		Assert.AreEqual("MeasurementTokens.Space200", file.Declarations.Single(d => d.Member == "LeadingSpace").Expr!.ToString());
		CollectionAssert.AreEqual(new[] { "SelectedContainerShapeSquare" }, file.Declarations.Where(d => d.Outdated).Select(d => d.Member).ToArray());
	}

	[TestMethod]
	public void When_KotlinPlainValAndConstValParsed_Then_TheirExpressionsAreRead()
	{
		var file = KotlinTokenParser.Parse("MotionTokens.kt", """
			internal object MotionTokens {
			    const val DurationShort1 = 50.0
			    val CornerExtraLargeTop = RoundedCornerShape(28.0.dp, 28.0.dp, 0.0.dp, 0.0.dp)
			    inline val EasingLegacyCubicBezier: CubicBezierEasing
			        get() = CubicBezierEasing(0.4f, 0.0f, 0.2f, 1.0f)
			}
			""");

		Assert.AreEqual(new NumberExpr(50), file.Declarations[0].Expr);
		var shape = (CallExpr)file.Declarations[1].Expr!;
		Assert.AreEqual("RoundedCornerShape", shape.Target.ToString());
		Assert.AreEqual(4, shape.Arguments.Count);
		var easing = (CallExpr)file.Declarations[2].Expr!;
		CollectionAssert.AreEqual(new[] { 0.4, 0.0, 0.2, 1.0 }, easing.Arguments.Select(a => ((NumberExpr)a.Value).Value).ToArray());
	}

	[TestMethod]
	public void When_DartClassParsed_Then_MdNamesMultiLineStructsAndContinuationsAreRead()
	{
		var file = DartTokenParser.Parse("button_small.dart", ButtonSmallDart);

		Assert.AreEqual("38.2.83", file.Version);
		CollectionAssert.AreEqual(
			new[] { "md.comp.button.small.container.height", "md.comp.button.small.container.shape.round", "md.comp.button.small.pressed.container.corner-size.motion.spring.damping" },
			file.Declarations.Select(d => d.MdName).ToArray());
		var shape = (CallExpr)file.Declarations[1].Expr!;
		Assert.AreEqual(new StringExpr("SHAPE_FAMILY_CIRCULAR"), shape.Named("family"));
		Assert.AreEqual("TokenMotion.springFastSpatialDamping", file.Declarations[2].Expr!.ToString());
	}

	[TestMethod]
	public void When_DartEnumParsed_Then_EachEntryKeepsItsMdName()
	{
		var file = DartTokenParser.Parse("color_role.dart", """
			enum TokenColorRole {
			  /// md.sys.color.on-primary-container
			  onPrimaryContainer,
			  /// md.sys.color.surface-container-high
			  surfaceContainerHigh;
			}
			""");

		CollectionAssert.AreEqual(new[] { "md.sys.color.on-primary-container", "md.sys.color.surface-container-high" }, file.Declarations.Select(d => d.MdName).ToArray());
	}

	[TestMethod]
	public void When_ExpressionHasAnUnknownForm_Then_TheDeclarationCarriesAnError()
	{
		var file = DartTokenParser.Parse("x.dart", """
			class TokenX {
			  /// md.comp.x.width
			  static const double width = 4 + 2;
			}
			""");

		Assert.IsNull(file.Declarations.Single().Expr);
		Assert.IsNotNull(file.Declarations.Single().Error);
	}

	[TestMethod]
	[DataRow("val A = 2.0.dp * 2")]
	[DataRow("val B = 1e-3")]
	[DataRow("inline val C: androidx.compose.ui.unit.Dp\n        get() = ElevationTokens.Level1 + 1.0.dp")]
	public void When_KotlinValueHasTrailingText_Then_TheDeclarationCarriesAnError(string declaration)
	{
		var file = KotlinTokenParser.Parse("X.kt", $"internal object XTokens {{\n    {declaration}\n    val Next = 1.0.dp // a trailing comment is fine\n}}");

		Assert.IsNotNull(file.Declarations[0].Error, "an unknown trailing form must not be dropped silently");
		Assert.IsNull(file.Declarations.Single(d => d.Member == "Next").Error);
	}

	[TestMethod]
	public void When_DartDocCommentHasMoreLines_Then_TheMdNameIsStillRead()
	{
		var file = DartTokenParser.Parse("x.dart", """
			class TokenX {
			  /// md.comp.x.width
			  /// Deprecated.
			  static const double width = 4.00;
			}
			""");

		Assert.AreEqual("md.comp.x.width", file.Declarations.Single().MdName);
	}

	[TestMethod]
	[DataRow("16.sp", 16.0, "sp")]
	[DataRow("0.8f", 0.8, null)]
	[DataRow("-0.25.sp", -0.25, "sp")]
	[DataRow("0xFF6750A4", 4284960932.0, null)]
	public void When_NumberParsed_Then_ValueAndUnitAreKept(string text, double value, string? unit)
	{
		Assert.AreEqual(new NumberExpr(value, unit), ExprParser.Parse(text));
	}
}

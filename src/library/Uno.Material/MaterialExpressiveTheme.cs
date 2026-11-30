#nullable enable

using System.Linq;
using Uno.Themes;

#if WinUI
using Microsoft.UI.Xaml;
#else
using Windows.UI.Xaml;
#endif

namespace Uno.Material;

/// <summary>
/// Material theme resources using the Material v3 style set, which tracks the latest Material 3
/// design, including its Expressive update. Opt in by merging this theme instead of
/// <see cref="MaterialTheme"/>; style, semantic and lightweight-styling keys are shared with v2.
/// </summary>
/// <remarks>
/// Derives from <see cref="MaterialTheme"/> so code that looks a Material theme up by type keeps
/// working. The v3 styles reuse v2's font family aliases and extend v2's capped radii; override
/// <c>FontFamilyAliasKeys</c> here once the <c>Styles/Controls/v3</c> keys diverge from v2.
/// </remarks>
public class MaterialExpressiveTheme : MaterialTheme
{
	/// <summary>
	/// Initializes a new instance of the <see cref="MaterialExpressiveTheme"/> class.
	/// </summary>
	public MaterialExpressiveTheme()
	{
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="MaterialExpressiveTheme"/> class with optional
	/// color and font overrides.
	/// </summary>
	/// <param name="colorOverride">Color resources that override the default palette.</param>
	/// <param name="fontOverride">Font resources that override the default typography.</param>
	public MaterialExpressiveTheme(ResourceDictionary? colorOverride = null, ResourceDictionary? fontOverride = null)
		: base(colorOverride, fontOverride)
	{
	}

	/// <inheritdoc />
	protected override string DefaultStylesSource => MaterialConstants.ResourcePaths.Version3.MergedPages;

	/// <inheritdoc />
	protected override string SemanticStylesSource => MaterialConstants.ResourcePaths.Version3.SemanticStyles;

	/// <summary>
	/// The v3 palette layers: the roles whose default tone differs from v2 (hand-written), then Material
	/// 3's state-layer and disabled-content opacities (generated from the Material tokens).
	/// </summary>
	internal override string[] PaletteSources { get; } =
	{
		MaterialConstants.ResourcePaths.Version3.ColorPalette,
		MaterialConstants.ResourcePaths.Version3.StateLayers,
	};

	/// <inheritdoc />
	internal override bool UsesMaterial3SurfaceTones => true;

	/// <summary>
	/// v2's capped radii plus the Expressive button sizes: round (half the height) and square
	/// (<c>md.comp.button.*.container.shape.square</c>). Each cap is the M3 value, reached at the
	/// default base of 4, so <c>DefaultCornerRadius="0"</c> still squares every size.
	/// </summary>
	internal override CappedRadius[] CappedRadii => _cappedRadii ??= base.CappedRadii.Concat(ExpressiveRadii).ToArray();

	private CappedRadius[]? _cappedRadii;

	private static readonly CappedRadius[] ExpressiveRadii =
	{
		// Round: 32, 56, 96 and 136px pills (Small is v2's MaterialShapeButton, 40px).
		new("MaterialShapeButtonXSmall", 4, 16),
		new("MaterialShapeButtonMedium", 7, 28),
		new("MaterialShapeButtonLarge", 12, 48),
		new("MaterialShapeButtonXLarge", 17, 68),
		// Square: 12, 12, 16, 28, 28.
		new("MaterialShapeButtonXSmallSquare", 3, 12),
		new("MaterialShapeButtonSmallSquare", 3, 12),
		new("MaterialShapeButtonMediumSquare", 4, 16),
		new("MaterialShapeButtonLargeSquare", 7, 28),
		new("MaterialShapeButtonXLargeSquare", 7, 28),
		// 80px medium FAB (md.comp.fab.medium, 20): 0.3 x the side, like v2's FABs.
		new("MaterialShapeFabMedium", 5, 24),
		// 16px slider tracks (md.comp.slider): half the thickness, so the outer ends stay round.
		new("MaterialShapeSliderTrack", 2, 8),
	};
}

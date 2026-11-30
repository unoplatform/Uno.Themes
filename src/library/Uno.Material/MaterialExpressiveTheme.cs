#nullable enable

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
/// working. The v3 styles currently reuse v2's capped radii and font family aliases; override
/// <c>CappedRadii</c> and <c>FontFamilyAliasKeys</c> here once the <c>Styles/Controls/v3</c> keys
/// diverge from v2.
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
	internal override bool UsesMaterial3BackgroundTones => true;
}

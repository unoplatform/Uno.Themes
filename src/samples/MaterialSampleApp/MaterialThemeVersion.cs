using Uno.Material;

namespace Uno.Themes.Samples;

/// <summary>
/// Selects the Material style set this head runs: v2 (<see cref="MaterialTheme"/>) or v3
/// (<see cref="MaterialExpressiveTheme"/>). The startup value comes from
/// <see cref="EnvironmentVariable"/>, so CI runs the same runtime tests against both, and the shell
/// can switch it at runtime.
/// </summary>
internal static class MaterialThemeVersion
{
	/// <summary>Set to <c>3</c> to start the head on the Material v3 style set.</summary>
	public const string EnvironmentVariable = "UNO_THEMES_MATERIAL_VERSION";

	/// <summary>Gets whether the head runs the Material v3 style set.</summary>
	public static bool IsExpressive { get; private set; } = Environment.GetEnvironmentVariable(EnvironmentVariable) == "3";

	/// <summary>Creates a theme of the selected version, for runtime tests that scope their own theme.</summary>
	public static MaterialTheme Create() => IsExpressive ? new MaterialExpressiveTheme() : new MaterialTheme();

	/// <summary>
	/// Replaces the Material theme merged into <paramref name="application"/>'s resources with one of
	/// the requested version, keeping its colors (override and seeds). Elements realized afterwards
	/// pick it up.
	/// </summary>
	public static void Apply(Application application, bool isExpressive)
	{
		IsExpressive = isExpressive;

		var merged = application.Resources.MergedDictionaries;
		if (merged.OfType<MaterialTheme>().FirstOrDefault() is not { } current
			|| (current is MaterialExpressiveTheme) == isExpressive)
		{
			return;
		}

		var replacement = Create();
		replacement.Colors = current.Colors;

		var index = merged.IndexOf(current);
		merged.RemoveAt(index);
		merged.Insert(index, replacement);
	}
}

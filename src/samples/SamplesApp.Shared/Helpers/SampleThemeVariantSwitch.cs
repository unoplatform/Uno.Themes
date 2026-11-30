namespace Uno.Themes.Samples.Helpers;

/// <summary>
/// A runtime switch between a head's default theme and an alternate variant of it, such as the
/// Material v3 style set over v2. A head registers one through <see cref="SampleThemeHelper.VariantSwitch"/>;
/// the shell shows a labelled toggle for it only when one is registered.
/// </summary>
/// <param name="Label">The name of the alternate variant, shown next to the toggle.</param>
/// <param name="IsOn">Whether the alternate variant is currently active.</param>
/// <param name="Apply">Activates the alternate variant (<c>true</c>) or the default one (<c>false</c>).</param>
internal sealed record SampleThemeVariantSwitch(string Label, Func<bool> IsOn, Action<bool> Apply);

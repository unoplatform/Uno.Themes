namespace Uno.Themes.Samples.RuntimeTests;

/// <summary>
/// What a theme dictionary resolves by itself. <c>ResourceDictionary.TryGetValue</c> resolves the ambient theme
/// branch only, and falls back to the system resources (the ambient XamlControlsResources values) for a key the
/// dictionary does not hold, which defeats a per-branch assertion on a system key such as SystemAccentColor.
/// </summary>
internal static class OwnResources
{
	/// <summary>
	/// The value <paramref name="dictionary"/> resolves for <paramref name="key"/> when the active theme branch is the
	/// first of <paramref name="branchKeys"/> it has, in the framework's lookup order (Uno
	/// <c>ResourceDictionary.TryGetValue</c> and <c>GetActiveThemeDictionary</c>, after MUX): its flat entries, then that
	/// branch, then its merged dictionaries, last first. The theme branches are keyed <c>Light</c> and <c>Default</c>
	/// (dark) in this library; pass the framework's fallback chain for a high-contrast lookup.
	/// </summary>
	public static object? Find(ResourceDictionary dictionary, string key, params string[] branchKeys)
	{
		if (FlatValue(dictionary, key) is { } flat)
		{
			return flat;
		}

		foreach (var branchKey in branchKeys)
		{
			if (dictionary.ThemeDictionaries.TryGetValue(branchKey, out var branchValue) && branchValue is ResourceDictionary branch)
			{
				if (FlatValue(branch, key) is { } value)
				{
					return value;
				}
				break;
			}
		}

		for (var i = dictionary.MergedDictionaries.Count - 1; i >= 0; i--)
		{
			if (Find(dictionary.MergedDictionaries[i], key, branchKeys) is { } merged)
			{
				return merged;
			}
		}

		return null;
	}

	/// <summary>
	/// A dictionary's own entry for <paramref name="key"/>, outside its theme branches and merged dictionaries.
	/// XAML-backed dictionaries cannot be enumerated on Uno; none of them holds a key these tests look up.
	/// </summary>
	public static object? FlatValue(ResourceDictionary dictionary, string key)
	{
		try
		{
			foreach (var pair in dictionary)
			{
				if (Equals(pair.Key, key))
				{
					return pair.Value;
				}
			}
		}
		catch (NotSupportedException)
		{
			// XAML-backed dictionary: not enumerable, and not a holder of the keys looked up here.
		}

		return null;
	}
}

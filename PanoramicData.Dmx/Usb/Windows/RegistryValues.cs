namespace PanoramicData.Dmx.Usb.Windows;

/// <summary>Reads registry and SetupAPI string values, which may be one string or several.</summary>
internal static class RegistryValues
{
	/// <summary>The strings in a REG_SZ (string) or REG_MULTI_SZ (string array) value; none for anything else.</summary>
	public static IReadOnlyList<string> AsStrings(object? value)
	{
		return value switch
		{
			string[] many => [.. many.Where(static s => s.Length > 0)],
			string one when one.Length > 0 => [one],
			_ => [],
		};
	}

	/// <summary>Splits a REG_MULTI_SZ buffer: strings separated by NUL, ending in an empty string.</summary>
	public static IReadOnlyList<string> SplitMultiString(string buffer)
		=> buffer.Split('\0', StringSplitOptions.RemoveEmptyEntries);
}

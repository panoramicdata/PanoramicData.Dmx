namespace PanoramicData.Dmx;

/// <summary>A fixture's channel layout: what each of its consecutive channels controls, first channel first.</summary>
public sealed class DmxFixtureProfile
{
	/// <summary>Creates a profile.</summary>
	/// <exception cref="ArgumentException"><paramref name="name"/> is blank, or there are no channels.</exception>
	/// <exception cref="ArgumentOutOfRangeException">There are more channels than a universe holds.</exception>
	public DmxFixtureProfile(string name, IEnumerable<DmxChannelFunction> channels)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(name);
		ArgumentNullException.ThrowIfNull(channels);
		Name = name;
		Channels = [.. channels];
		if (Channels.Count == 0)
		{
			throw new ArgumentException("A profile needs at least one channel.", nameof(channels));
		}

		if (Channels.Count > DmxUniverse.ChannelCount)
		{
			throw new ArgumentOutOfRangeException(nameof(channels), Channels.Count, $"A profile has at most {DmxUniverse.ChannelCount} channels.");
		}
	}

	/// <summary>One channel: master dimmer.</summary>
	public static DmxFixtureProfile Dimmer { get; } = new("Dimmer", [DmxChannelFunction.Dimmer]);

	/// <summary>Three channels: red, green, blue.</summary>
	public static DmxFixtureProfile Rgb { get; } = new("RGB", [DmxChannelFunction.Red, DmxChannelFunction.Green, DmxChannelFunction.Blue]);

	/// <summary>Four channels: dimmer, red, green, blue.</summary>
	public static DmxFixtureProfile DimmerRgb { get; } = new("Dimmer RGB", [DmxChannelFunction.Dimmer, DmxChannelFunction.Red, DmxChannelFunction.Green, DmxChannelFunction.Blue]);

	/// <summary>Four channels: red, green, blue, white.</summary>
	public static DmxFixtureProfile Rgbw { get; } = new("RGBW", [DmxChannelFunction.Red, DmxChannelFunction.Green, DmxChannelFunction.Blue, DmxChannelFunction.White]);

	/// <summary>Five channels: dimmer, red, green, blue, white.</summary>
	public static DmxFixtureProfile DimmerRgbw { get; } = new("Dimmer RGBW", [DmxChannelFunction.Dimmer, DmxChannelFunction.Red, DmxChannelFunction.Green, DmxChannelFunction.Blue, DmxChannelFunction.White]);

	/// <summary>The profile's name.</summary>
	public string Name { get; }

	/// <summary>What each channel controls, first channel first.</summary>
	public IReadOnlyList<DmxChannelFunction> Channels { get; }

	/// <summary>How many consecutive channels the fixture uses.</summary>
	public int ChannelCount => Channels.Count;

	/// <summary>The zero-based offset of the first channel with <paramref name="function"/>, or -1 if there is none.</summary>
	public int OffsetOf(DmxChannelFunction function)
	{
		for (var i = 0; i < Channels.Count; i++)
		{
			if (Channels[i] == function)
			{
				return i;
			}
		}

		return -1;
	}

	/// <inheritdoc />
	public override string ToString() => Name;
}

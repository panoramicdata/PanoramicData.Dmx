namespace PanoramicData.Dmx;

/// <summary>A lighting fixture patched into a universe at a start address, set through its profile's channel map.</summary>
public sealed class DmxFixture
{
	/// <summary>Patches a fixture at <paramref name="address"/> (its first channel, 1 to 512).</summary>
	/// <exception cref="ArgumentOutOfRangeException">The fixture's channels would run outside 1 to 512.</exception>
	public DmxFixture(DmxUniverse universe, int address, DmxFixtureProfile profile)
	{
		ArgumentNullException.ThrowIfNull(universe);
		ArgumentNullException.ThrowIfNull(profile);
		ArgumentOutOfRangeException.ThrowIfLessThan(address, 1);
		if (address - 1 + profile.ChannelCount > DmxUniverse.ChannelCount)
		{
			throw new ArgumentOutOfRangeException(nameof(address), address, $"A {profile.ChannelCount}-channel fixture must start at channel {DmxUniverse.ChannelCount - profile.ChannelCount + 1} or lower.");
		}
		Universe = universe;
		Address = address;
		Profile = profile;
	}

	/// <summary>The universe the fixture is patched into.</summary>
	public DmxUniverse Universe { get; }

	/// <summary>The fixture's first channel.</summary>
	public int Address { get; }

	/// <summary>The fixture's channel layout.</summary>
	public DmxFixtureProfile Profile { get; }

	/// <summary>Whether the profile has a channel with <paramref name="function"/>.</summary>
	public bool Has(DmxChannelFunction function) => Profile.OffsetOf(function) >= 0;

	/// <summary>The universe channel of the fixture's first channel with <paramref name="function"/>.</summary>
	/// <exception cref="NotSupportedException">The profile has no such channel.</exception>
	public int ChannelOf(DmxChannelFunction function)
	{
		var offset = Profile.OffsetOf(function);
		return offset >= 0
			? Address + offset
			: throw new NotSupportedException($"The '{Profile.Name}' profile has no {function} channel.");
	}

	/// <summary>Sets the fixture's first channel with <paramref name="function"/>.</summary>
	/// <exception cref="NotSupportedException">The profile has no such channel.</exception>
	public void Set(DmxChannelFunction function, byte value) => Universe[ChannelOf(function)] = value;

	/// <summary>The value of the fixture's first channel with <paramref name="function"/>.</summary>
	/// <exception cref="NotSupportedException">The profile has no such channel.</exception>
	public byte Get(DmxChannelFunction function) => Universe[ChannelOf(function)];

	/// <summary>Sets one of the fixture's channels by its position in the profile, 1 being the fixture's first channel.</summary>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="fixtureChannel"/> is outside the profile.</exception>
	public void SetChannel(int fixtureChannel, byte value)
	{
		ArgumentOutOfRangeException.ThrowIfLessThan(fixtureChannel, 1);
		ArgumentOutOfRangeException.ThrowIfGreaterThan(fixtureChannel, Profile.ChannelCount);
		Universe[Address + fixtureChannel - 1] = value;
	}

	/// <summary>Sets the master dimmer.</summary>
	/// <exception cref="NotSupportedException">The profile has no dimmer channel.</exception>
	public void SetDimmer(byte level) => Set(DmxChannelFunction.Dimmer, level);

	/// <summary>Sets red, green and blue together, so no frame carries half the change.</summary>
	/// <exception cref="NotSupportedException">The profile lacks one of the three channels.</exception>
	public void SetColour(byte red, byte green, byte blue)
	{
		ReadOnlySpan<int> channels = [ChannelOf(DmxChannelFunction.Red), ChannelOf(DmxChannelFunction.Green), ChannelOf(DmxChannelFunction.Blue)];
		Universe.Set(channels, [red, green, blue]);
	}

	/// <summary>Sets red, green, blue and white together, so no frame carries half the change.</summary>
	/// <exception cref="NotSupportedException">The profile lacks one of the four channels.</exception>
	public void SetColour(byte red, byte green, byte blue, byte white)
	{
		ReadOnlySpan<int> channels = [ChannelOf(DmxChannelFunction.Red), ChannelOf(DmxChannelFunction.Green), ChannelOf(DmxChannelFunction.Blue), ChannelOf(DmxChannelFunction.White)];
		Universe.Set(channels, [red, green, blue, white]);
	}

	/// <summary>Sets every channel of the fixture to zero.</summary>
	public void Blackout() => Universe.SetChannels(Address, new byte[Profile.ChannelCount]);
}

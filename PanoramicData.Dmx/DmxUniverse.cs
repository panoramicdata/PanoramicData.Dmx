namespace PanoramicData.Dmx;

/// <summary>One DMX512 universe: 512 channel values, numbered 1 to 512. Safe to share between threads.</summary>
public sealed class DmxUniverse
{
	private readonly byte[] _slots = new byte[ChannelCount];
	private readonly Lock _lock = new();

	/// <summary>The number of channels in a universe.</summary>
	public static int ChannelCount => 512;

	/// <summary>Gets or sets the value of one channel, numbered 1 to 512.</summary>
	/// <exception cref="ArgumentOutOfRangeException"><paramref name="channel"/> is outside 1 to 512.</exception>
	public byte this[int channel]
	{
		get
		{
			EnsureChannel(channel, nameof(channel));
			lock (_lock)
			{
				return _slots[channel - 1];
			}
		}

		set
		{
			EnsureChannel(channel, nameof(channel));
			lock (_lock)
			{
				_slots[channel - 1] = value;
			}
		}
	}

	/// <summary>Sets consecutive channels starting at <paramref name="firstChannel"/>, all in the same frame.</summary>
	/// <exception cref="ArgumentOutOfRangeException">The channels would run outside 1 to 512.</exception>
	public void SetChannels(int firstChannel, ReadOnlySpan<byte> values)
	{
		EnsureChannel(firstChannel, nameof(firstChannel));
		if (firstChannel - 1 + values.Length > ChannelCount)
		{
			throw new ArgumentOutOfRangeException(nameof(values), values.Length, $"{values.Length} values from channel {firstChannel} would run past channel {ChannelCount}.");
		}
		lock (_lock)
		{
			values.CopyTo(_slots.AsSpan(firstChannel - 1));
		}
	}

	/// <summary>Sets every channel to zero.</summary>
	public void Clear()
	{
		lock (_lock)
		{
			Array.Clear(_slots);
		}
	}

	/// <summary>A copy of all 512 channel values; element 0 is channel 1.</summary>
	public byte[] ToArray()
	{
		lock (_lock)
		{
			return (byte[])_slots.Clone();
		}
	}

	internal void CopyTo(Span<byte> destination)
	{
		lock (_lock)
		{
			_slots.CopyTo(destination);
		}
	}

	internal void Set(ReadOnlySpan<int> channels, ReadOnlySpan<byte> values)
	{
		foreach (var channel in channels)
		{
			EnsureChannel(channel, nameof(channels));
		}

		lock (_lock)
		{
			for (var i = 0; i < channels.Length; i++)
			{
				_slots[channels[i] - 1] = values[i];
			}
		}
	}

	private static void EnsureChannel(int channel, string parameterName)
	{
		if (channel < 1 || channel > ChannelCount)
		{
			throw new ArgumentOutOfRangeException(parameterName, channel, $"Channels are numbered 1 to {ChannelCount}.");
		}
	}
}

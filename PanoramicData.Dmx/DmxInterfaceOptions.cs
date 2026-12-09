namespace PanoramicData.Dmx;

/// <summary>How a <see cref="DmxInterface"/> refreshes its device and recovers from failures.</summary>
public class DmxInterfaceOptions
{
	/// <summary>The lowest <see cref="RefreshRate"/> allowed, in frames per second.</summary>
	public static double MinRefreshRate => 1;

	/// <summary>The highest <see cref="RefreshRate"/> allowed: a full 512-channel DMX512 frame takes about 23 ms on the wire.</summary>
	public static double MaxRefreshRate => 44;

	/// <summary>Frames sent per second to each universe (default 40).</summary>
	public double RefreshRate { get; set; } = 40;

	/// <summary>The wait before the first attempt to reopen a device after a failed write (default 1 second); it doubles on each failed attempt.</summary>
	public TimeSpan ReconnectDelay { get; set; } = TimeSpan.FromSeconds(1);

	/// <summary>The longest wait between attempts to reopen a device (default 10 seconds).</summary>
	public TimeSpan MaxReconnectDelay { get; set; } = TimeSpan.FromSeconds(10);

	/// <summary>When true (the default), closing the interface sends all-zero frames first, so the lights go dark.</summary>
	public bool BlackoutOnClose { get; set; } = true;

	internal virtual void Validate()
	{
		if (!(RefreshRate >= MinRefreshRate && RefreshRate <= MaxRefreshRate))
		{
			throw new ArgumentOutOfRangeException(nameof(RefreshRate), RefreshRate, $"RefreshRate must be from {MinRefreshRate} to {MaxRefreshRate} frames per second.");
		}

		ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(ReconnectDelay, TimeSpan.Zero);
		ArgumentOutOfRangeException.ThrowIfLessThan(MaxReconnectDelay, ReconnectDelay);
	}
}

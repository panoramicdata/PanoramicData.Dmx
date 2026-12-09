namespace PanoramicData.Dmx.Drivers;

/// <summary>
/// One kind of DMX output hardware. Every call after construction comes from the refresher thread, except the first
/// <see cref="Connect"/>, which completes before that thread starts.
/// </summary>
internal interface IDmxDriver : IDisposable
{
	/// <summary>The device last connected.</summary>
	DmxDeviceInfo Device { get; }

	/// <summary>All-zero frames to send after each connect before the universes' values.</summary>
	int WarmUpFrames { get; }

	/// <summary>Finds, opens and initialises the device. Throws <see cref="DmxException"/> or <see cref="IOException"/>.</summary>
	void Connect();

	/// <summary>Sends one frame of 512 slot values to a universe. Throws <see cref="DmxException"/> or <see cref="IOException"/>.</summary>
	void Send(int universe, ReadOnlySpan<byte> slots);

	/// <summary>Closes the device, if open.</summary>
	void Disconnect();
}

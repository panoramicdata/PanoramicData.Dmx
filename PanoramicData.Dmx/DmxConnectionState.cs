namespace PanoramicData.Dmx;

/// <summary>Whether a <see cref="DmxInterface"/> is sending frames to its device.</summary>
public enum DmxConnectionState
{
	/// <summary>Frames are being sent.</summary>
	Connected = 0,

	/// <summary>A write failed; the device is being found and opened again.</summary>
	Reconnecting = 1,

	/// <summary>The interface has been closed.</summary>
	Disconnected = 2,
}

namespace PanoramicData.Dmx.SoundSwitch;

/// <summary>Which SoundSwitch interface to open, and how to refresh it.</summary>
public sealed class SoundSwitchOptions : DmxInterfaceOptions
{
	/// <summary>The serial number of the interface to open (case-insensitive), as <see cref="DmxDeviceInfo.SerialNumber"/> reports it.</summary>
	public string? SerialNumber { get; set; }

	/// <summary>The device path of the interface to open, as <see cref="DmxDeviceInfo.DevicePath"/> reports it.</summary>
	public string? DevicePath { get; set; }

	internal override void Validate()
	{
		base.Validate();
		if (SerialNumber is not null && DevicePath is not null)
		{
			throw new ArgumentException("Set SerialNumber or DevicePath, not both.");
		}
	}
}

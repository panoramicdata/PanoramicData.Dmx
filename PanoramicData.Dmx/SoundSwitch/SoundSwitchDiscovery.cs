using PanoramicData.Dmx.Usb;

namespace PanoramicData.Dmx.SoundSwitch;

/// <summary>Finds SoundSwitch interfaces among the attached USB devices and picks the one to open.</summary>
internal static class SoundSwitchDiscovery
{
	internal static UsbDeviceQuery Query { get; } = new(
		SoundSwitchProtocol.VendorId,
		[SoundSwitchProtocol.MicroProductId53, SoundSwitchProtocol.MicroProductId5A, SoundSwitchProtocol.ControlOneProductId],
		new Dictionary<ushort, Guid>
		{
			[SoundSwitchProtocol.MicroProductId53] = SoundSwitchProtocol.MicroDriverInterfaceGuid,
			[SoundSwitchProtocol.MicroProductId5A] = SoundSwitchProtocol.MicroDriverInterfaceGuid,
		});

	/// <summary>Every attached SoundSwitch interface, Micros first, then by serial number and path.</summary>
	public static IReadOnlyList<(DmxDeviceInfo Info, UsbDeviceIdentity Usb)> Find(IUsbBackend backend)
		=> [.. backend.Enumerate(Query)
			.Select(static usb => (Info: Describe(usb), Usb: usb))
			.OrderBy(static d => d.Info.Kind)
			.ThenBy(static d => d.Info.SerialNumber, StringComparer.Ordinal)
			.ThenBy(static d => d.Info.DevicePath, StringComparer.Ordinal)];

	/// <summary>The device with the serial number or path given, or the first one when neither is.</summary>
	/// <exception cref="DmxException">No attached device matches.</exception>
	public static (DmxDeviceInfo Info, UsbDeviceIdentity Usb) Select(IReadOnlyList<(DmxDeviceInfo Info, UsbDeviceIdentity Usb)> devices, string? serialNumber, string? devicePath)
	{
		if (serialNumber is not null)
		{
			return devices.FirstOrDefault(d => string.Equals(d.Info.SerialNumber, serialNumber, StringComparison.OrdinalIgnoreCase)) is { Info: not null } bySerial
				? bySerial
				: throw new DmxException($"No SoundSwitch interface with serial number '{serialNumber}' is attached.");
		}

		if (devicePath is not null)
		{
			return devices.FirstOrDefault(d => string.Equals(d.Info.DevicePath, devicePath, StringComparison.OrdinalIgnoreCase)) is { Info: not null } byPath
				? byPath
				: throw new DmxException($"No SoundSwitch interface is attached at '{devicePath}'.");
		}

		return devices.Count > 0
			? devices[0]
			: throw new DmxException("No SoundSwitch interface is attached. On Windows, check it has the SoundSwitch driver or a WinUSB driver bound (Zadig); on Linux, check the udev rule.");
	}

	private static DmxDeviceInfo Describe(UsbDeviceIdentity usb)
	{
		var isControlOne = usb.ProductId == SoundSwitchProtocol.ControlOneProductId;
		return new DmxDeviceInfo(
			isControlOne ? DmxInterfaceKind.SoundSwitchControlOne : DmxInterfaceKind.SoundSwitchMicro,
			isControlOne ? "SoundSwitch Control One" : "SoundSwitch DMX Micro Interface",
			usb.VendorId,
			usb.ProductId,
			usb.SerialNumber,
			usb.Path,
			isControlOne ? 2 : 1);
	}
}

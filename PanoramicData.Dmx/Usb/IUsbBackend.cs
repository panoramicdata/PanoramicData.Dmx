namespace PanoramicData.Dmx.Usb;

/// <summary>Finds and opens USB devices on one platform.</summary>
internal interface IUsbBackend
{
	/// <summary>Every attached device the query matches.</summary>
	IReadOnlyList<UsbDeviceIdentity> Enumerate(UsbDeviceQuery query);

	/// <summary>Opens <paramref name="device"/> for bulk writes on interface 0.</summary>
	/// <exception cref="IOException">The device could not be opened.</exception>
	IUsbTransport Open(UsbDeviceIdentity device);
}

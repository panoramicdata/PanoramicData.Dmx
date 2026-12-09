namespace PanoramicData.Dmx;

/// <summary>One DMX output device attached to this computer.</summary>
/// <param name="Kind">The kind of hardware.</param>
/// <param name="ProductName">The product name.</param>
/// <param name="VendorId">The USB vendor ID.</param>
/// <param name="ProductId">The USB product ID.</param>
/// <param name="SerialNumber">The serial number as the operating system reports it, if any.</param>
/// <param name="DevicePath">The platform path used to open the device.</param>
/// <param name="UniverseCount">How many universes the device outputs.</param>
public sealed record DmxDeviceInfo(
	DmxInterfaceKind Kind,
	string ProductName,
	ushort VendorId,
	ushort ProductId,
	string? SerialNumber,
	string DevicePath,
	int UniverseCount);

namespace PanoramicData.Dmx.Usb;

/// <summary>What the platform reports about one attached USB device.</summary>
internal sealed record UsbDeviceIdentity(ushort VendorId, ushort ProductId, string? SerialNumber, string Path, string? Description);

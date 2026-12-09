namespace PanoramicData.Dmx.Usb;

/// <summary>Which USB devices to find, and the Windows interface GUID to try for a product whose driver registers none.</summary>
internal sealed record UsbDeviceQuery(ushort VendorId, IReadOnlyCollection<ushort> ProductIds, IReadOnlyDictionary<ushort, Guid> FallbackInterfaceGuids);

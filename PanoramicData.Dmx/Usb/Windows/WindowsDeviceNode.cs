namespace PanoramicData.Dmx.Usb.Windows;

/// <summary>
/// What SetupAPI reports about one present USB device node: its hardware IDs, instance ID, names, and the raw
/// <c>DeviceInterfaceGUIDs</c> registry values from its device key and that key's <c>Device Parameters</c> subkey.
/// </summary>
internal sealed record WindowsDeviceNode(
	IReadOnlyList<string> HardwareIds,
	string InstanceId,
	string? FriendlyName,
	string? DeviceDescription,
	object? DeviceKeyInterfaceGuids,
	object? DeviceParametersInterfaceGuids);

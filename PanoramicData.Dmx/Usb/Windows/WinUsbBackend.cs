using System.Globalization;
using System.Text.RegularExpressions;

namespace PanoramicData.Dmx.Usb.Windows;

/// <summary>
/// Finds devices by VID and PID through SetupAPI, whichever driver is bound: the interface GUIDs come from the device's
/// registry key (a vendor driver and Zadig register different ones), with a per-product fallback when none is registered.
/// </summary>
internal sealed partial class WinUsbBackend(IWindowsDeviceApi api) : IUsbBackend
{
	public IReadOnlyList<UsbDeviceIdentity> Enumerate(UsbDeviceQuery query)
	{
		ArgumentNullException.ThrowIfNull(query);
		var nodes = api.FindUsbDevices(ids => ids.Any(id => Matches(ParseIds(id), query)));
		var found = new List<UsbDeviceIdentity>();
		foreach (var node in nodes)
		{
			if (ToIdentity(node, query) is { } identity && !found.Exists(f => string.Equals(f.Path, identity.Path, StringComparison.OrdinalIgnoreCase)))
			{
				found.Add(identity);
			}
		}

		return found;
	}

	public IUsbTransport Open(UsbDeviceIdentity device)
	{
		ArgumentNullException.ThrowIfNull(device);
		return api.Open(device.Path);
	}

	internal static (ushort VendorId, ushort ProductId)? ParseIds(string hardwareId)
	{
		var match = HardwareIdRegex().Match(hardwareId);
		return match.Success
			? (ushort.Parse(match.Groups[1].ValueSpan, NumberStyles.HexNumber, CultureInfo.InvariantCulture), ushort.Parse(match.Groups[2].ValueSpan, NumberStyles.HexNumber, CultureInfo.InvariantCulture))
			: null;
	}

	internal static IReadOnlyList<Guid> InterfaceGuids(WindowsDeviceNode node, Guid? fallback)
	{
		var guids = ParseGuids(node.DeviceKeyInterfaceGuids);
		if (guids.Count == 0)
		{
			guids = ParseGuids(node.DeviceParametersInterfaceGuids);
		}

		return guids.Count == 0 && fallback is { } guid ? [guid] : guids;
	}

	private UsbDeviceIdentity? ToIdentity(WindowsDeviceNode node, UsbDeviceQuery query)
	{
		var ids = node.HardwareIds.Select(ParseIds).FirstOrDefault(i => Matches(i, query));
		if (ids is not { } found)
		{
			return null;
		}

		var (vendorId, productId) = found;

		var serial = node.InstanceId[(node.InstanceId.LastIndexOf('\\') + 1)..];
		var token = string.Create(CultureInfo.InvariantCulture, $"vid_{vendorId:x4}&pid_{productId:x4}");
		var fallback = query.FallbackInterfaceGuids.TryGetValue(productId, out var guid) ? guid : (Guid?)null;
		var path = InterfaceGuids(node, fallback)
			.SelectMany(api.GetInterfacePaths)
			.FirstOrDefault(p => p.Contains(token, StringComparison.OrdinalIgnoreCase) && p.Contains(serial, StringComparison.OrdinalIgnoreCase));

		return path is null
			? null
			: new UsbDeviceIdentity(vendorId, productId, serial.Length == 0 ? null : serial, path, node.FriendlyName ?? node.DeviceDescription);
	}

	private static bool Matches((ushort VendorId, ushort ProductId)? ids, UsbDeviceQuery query)
		=> ids is { } found && found.VendorId == query.VendorId && query.ProductIds.Contains(found.ProductId);

	private static List<Guid> ParseGuids(object? registryValue)
		=> [.. RegistryValues.AsStrings(registryValue)
			.Select(static text => Guid.TryParse(text, out var guid) ? guid : Guid.Empty)
			.Where(static guid => guid != Guid.Empty)];

	[GeneratedRegex(@"VID_([0-9A-F]{4})&PID_([0-9A-F]{4})", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
	private static partial Regex HardwareIdRegex();
}

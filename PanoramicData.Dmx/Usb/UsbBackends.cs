using PanoramicData.Dmx.Usb.LibUsb;
using PanoramicData.Dmx.Usb.Windows;
using System.Diagnostics.CodeAnalysis;

namespace PanoramicData.Dmx.Usb;

/// <summary>The USB backend for the current platform: WinUSB on Windows, libusb-1.0 on Linux and macOS.</summary>
[ExcludeFromCodeCoverage(Justification = "Platform switch with no logic of its own; the live tests exercise it.")]
internal static class UsbBackends
{
	private static readonly Lazy<IUsbBackend> Backend = new(Create);

	public static IUsbBackend Current => Backend.Value;

	private static IUsbBackend Create()
	{
		if (OperatingSystem.IsWindows())
		{
			return new WinUsbBackend(new WindowsDeviceApi());
		}

		return OperatingSystem.IsLinux() || OperatingSystem.IsMacOS()
			? new LibUsbBackend()
			: throw new PlatformNotSupportedException("PanoramicData.Dmx supports Windows, Linux and macOS.");
	}
}

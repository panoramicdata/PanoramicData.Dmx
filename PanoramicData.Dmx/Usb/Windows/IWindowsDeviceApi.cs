namespace PanoramicData.Dmx.Usb.Windows;

/// <summary>The SetupAPI and WinUSB calls the Windows backend needs.</summary>
internal interface IWindowsDeviceApi
{
	/// <summary>Present USB device nodes whose hardware IDs <paramref name="isWanted"/> accepts.</summary>
	IReadOnlyList<WindowsDeviceNode> FindUsbDevices(Func<IReadOnlyList<string>, bool> isWanted);

	/// <summary>The paths of present device interfaces of class <paramref name="interfaceGuid"/>.</summary>
	IReadOnlyList<string> GetInterfacePaths(Guid interfaceGuid);

	/// <summary>Opens a device interface path with WinUSB.</summary>
	IUsbTransport Open(string path);
}

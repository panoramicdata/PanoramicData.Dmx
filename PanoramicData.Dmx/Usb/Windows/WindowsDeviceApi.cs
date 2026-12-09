using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using static PanoramicData.Dmx.Usb.Windows.WinUsbNative;

namespace PanoramicData.Dmx.Usb.Windows;

/// <summary>The SetupAPI and WinUSB calls, with no decisions of their own.</summary>
[SupportedOSPlatform("windows")]
[ExcludeFromCodeCoverage(Justification = "Hardware boundary with no logic of its own; the live tests exercise it against a real device.")]
internal sealed unsafe class WindowsDeviceApi : IWindowsDeviceApi
{
	private const string InterfaceGuidsValue = "DeviceInterfaceGUIDs";
	private static readonly IntPtr InvalidHandle = new(-1);

	public IReadOnlyList<WindowsDeviceNode> FindUsbDevices(Func<IReadOnlyList<string>, bool> isWanted)
	{
		var set = SetupDiGetClassDevsForEnumerator(IntPtr.Zero, "USB", IntPtr.Zero, DigcfPresent | DigcfAllClasses);
		if (set == InvalidHandle)
		{
			throw LastError("SetupDiGetClassDevs");
		}

		try
		{
			var nodes = new List<WindowsDeviceNode>();
			var data = new SpDevInfoData { CbSize = (uint)sizeof(SpDevInfoData) };
			for (uint index = 0; SetupDiEnumDeviceInfo(set, index, ref data); index++)
			{
				var hardwareIds = RegistryValues.SplitMultiString(ReadProperty(set, ref data, SpdrpHardwareId) ?? string.Empty);
				if (isWanted(hardwareIds))
				{
					var (deviceKey, parameters) = ReadInterfaceGuids(set, ref data);
					nodes.Add(new WindowsDeviceNode(hardwareIds, ReadInstanceId(set, ref data), Trim(ReadProperty(set, ref data, SpdrpFriendlyName)), Trim(ReadProperty(set, ref data, SpdrpDeviceDesc)), deviceKey, parameters));
				}
			}

			return nodes;
		}
		finally
		{
			SetupDiDestroyDeviceInfoList(set);
		}
	}

	public IReadOnlyList<string> GetInterfacePaths(Guid interfaceGuid)
	{
		var set = SetupDiGetClassDevsForInterface(in interfaceGuid, IntPtr.Zero, IntPtr.Zero, DigcfPresent | DigcfDeviceInterface);
		if (set == InvalidHandle)
		{
			return [];
		}

		try
		{
			var paths = new List<string>();
			var data = new SpDeviceInterfaceData { CbSize = (uint)sizeof(SpDeviceInterfaceData) };
			for (uint index = 0; SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, in interfaceGuid, index, ref data); index++)
			{
				if (ReadInterfacePath(set, ref data) is { } path)
				{
					paths.Add(path);
				}
			}

			return paths;
		}
		finally
		{
			SetupDiDestroyDeviceInfoList(set);
		}
	}

	public IUsbTransport Open(string path)
	{
		var file = CreateFile(path, GenericReadWrite, FileShareReadWrite, IntPtr.Zero, OpenExisting, FileAttributeNormalOverlapped, IntPtr.Zero);
		if (file.IsInvalid)
		{
			var error = LastError($"Opening '{path}'");
			file.Dispose();
			throw error;
		}

		if (!WinUsbInitialize(file, out var usb))
		{
			var error = LastError("WinUsb_Initialize");
			file.Dispose();
			throw error;
		}

		return new WinUsbTransport(file, usb);
	}

	private static string? Trim(string? value) => value?.TrimEnd('\0') is { Length: > 0 } text ? text : null;

	private static string? ReadProperty(IntPtr set, ref SpDevInfoData data, uint property)
	{
		SetupDiGetDeviceRegistryProperty(set, ref data, property, out _, null, 0, out var required);
		if (required == 0)
		{
			return null;
		}

		var buffer = new byte[required + 4];
		fixed (byte* pointer = buffer)
		{
			return SetupDiGetDeviceRegistryProperty(set, ref data, property, out _, pointer, (uint)buffer.Length, out _)
				? new string((char*)pointer, 0, (int)(required / 2))
				: null;
		}
	}

	private static string ReadInstanceId(IntPtr set, ref SpDevInfoData data)
	{
		SetupDiGetDeviceInstanceId(set, ref data, null, 0, out var required);
		var buffer = new char[required + 1];
		fixed (char* pointer = buffer)
		{
			return SetupDiGetDeviceInstanceId(set, ref data, pointer, (uint)buffer.Length, out _)
				? new string(pointer)
				: string.Empty;
		}
	}

	private static (object? DeviceKey, object? Parameters) ReadInterfaceGuids(IntPtr set, ref SpDevInfoData data)
	{
		var handle = SetupDiOpenDevRegKey(set, ref data, DicsFlagGlobal, 0, DiregDev, KeyRead);
		if (handle == InvalidHandle || handle == IntPtr.Zero)
		{
			return (null, null);
		}

		using var key = RegistryKey.FromHandle(new SafeRegistryHandle(handle, true));
		using var parameters = key.OpenSubKey("Device Parameters");
		return (key.GetValue(InterfaceGuidsValue), parameters?.GetValue(InterfaceGuidsValue));
	}

	private static string? ReadInterfacePath(IntPtr set, ref SpDeviceInterfaceData data)
	{
		SetupDiGetDeviceInterfaceDetail(set, ref data, IntPtr.Zero, 0, out var required, IntPtr.Zero);
		if (required == 0)
		{
			return null;
		}

		var detail = Marshal.AllocHGlobal((int)required);
		try
		{
			// cbSize is the fixed part of SP_DEVICE_INTERFACE_DETAIL_DATA_W: 8 on 64-bit, 6 on 32-bit.
			Marshal.WriteInt32(detail, IntPtr.Size == 8 ? 8 : 6);
			return SetupDiGetDeviceInterfaceDetail(set, ref data, detail, required, out _, IntPtr.Zero)
				? Marshal.PtrToStringUni(detail + 4)
				: null;
		}
		finally
		{
			Marshal.FreeHGlobal(detail);
		}
	}
}

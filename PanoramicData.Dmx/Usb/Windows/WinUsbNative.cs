using Microsoft.Win32.SafeHandles;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace PanoramicData.Dmx.Usb.Windows;

/// <summary>SetupAPI, kernel32 and WinUSB declarations.</summary>
[SupportedOSPlatform("windows")]
[ExcludeFromCodeCoverage(Justification = "Native declarations only; the live tests exercise them.")]
internal static unsafe partial class WinUsbNative
{
	internal const uint DigcfPresent = 0x02;
	internal const uint DigcfAllClasses = 0x04;
	internal const uint DigcfDeviceInterface = 0x10;
	internal const uint SpdrpDeviceDesc = 0x00;
	internal const uint SpdrpHardwareId = 0x01;
	internal const uint SpdrpFriendlyName = 0x0C;
	internal const uint DicsFlagGlobal = 0x01;
	internal const uint DiregDev = 0x01;
	internal const uint KeyRead = 0x20019;
	internal const uint GenericReadWrite = 0xC0000000;
	internal const uint FileShareReadWrite = 0x03;
	internal const uint OpenExisting = 3;
	internal const uint FileAttributeNormalOverlapped = 0x40000080;
	internal const uint ShortPacketTerminate = 0x01;
	internal const uint PipeTransferTimeout = 0x03;
	internal const uint RawIo = 0x07;
	internal const byte ConfigurationDescriptorType = 0x02;

	[StructLayout(LayoutKind.Sequential)]
	internal record struct SpDevInfoData
	{
		internal uint CbSize;
		internal Guid ClassGuid;
		internal uint DevInst;
		internal IntPtr Reserved;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal record struct SpDeviceInterfaceData
	{
		internal uint CbSize;
		internal Guid InterfaceClassGuid;
		internal uint Flags;
		internal IntPtr Reserved;
	}

	[LibraryImport("setupapi.dll", EntryPoint = "SetupDiGetClassDevsW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
	public static partial IntPtr SetupDiGetClassDevsForEnumerator(IntPtr classGuid, string enumerator, IntPtr parent, uint flags);

	[LibraryImport("setupapi.dll", EntryPoint = "SetupDiGetClassDevsW", SetLastError = true)]
	public static partial IntPtr SetupDiGetClassDevsForInterface(in Guid interfaceGuid, IntPtr enumerator, IntPtr parent, uint flags);

	[LibraryImport("setupapi.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static partial bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);

	[LibraryImport("setupapi.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static partial bool SetupDiEnumDeviceInfo(IntPtr deviceInfoSet, uint index, ref SpDevInfoData deviceInfoData);

	[LibraryImport("setupapi.dll", EntryPoint = "SetupDiGetDeviceRegistryPropertyW", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static partial bool SetupDiGetDeviceRegistryProperty(IntPtr deviceInfoSet, ref SpDevInfoData deviceInfoData, uint property, out uint propertyRegDataType, byte* propertyBuffer, uint propertyBufferSize, out uint requiredSize);

	[LibraryImport("setupapi.dll", EntryPoint = "SetupDiGetDeviceInstanceIdW", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static partial bool SetupDiGetDeviceInstanceId(IntPtr deviceInfoSet, ref SpDevInfoData deviceInfoData, char* deviceInstanceId, uint deviceInstanceIdSize, out uint requiredSize);

	[LibraryImport("setupapi.dll", SetLastError = true)]
	public static partial IntPtr SetupDiOpenDevRegKey(IntPtr deviceInfoSet, ref SpDevInfoData deviceInfoData, uint scope, uint hwProfile, uint keyType, uint samDesired);

	[LibraryImport("setupapi.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static partial bool SetupDiEnumDeviceInterfaces(IntPtr deviceInfoSet, IntPtr deviceInfoData, in Guid interfaceClassGuid, uint memberIndex, ref SpDeviceInterfaceData deviceInterfaceData);

	[LibraryImport("setupapi.dll", EntryPoint = "SetupDiGetDeviceInterfaceDetailW", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static partial bool SetupDiGetDeviceInterfaceDetail(IntPtr deviceInfoSet, ref SpDeviceInterfaceData deviceInterfaceData, IntPtr deviceInterfaceDetailData, uint deviceInterfaceDetailDataSize, out uint requiredSize, IntPtr deviceInfoData);

	[LibraryImport("kernel32.dll", EntryPoint = "CreateFileW", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
	public static partial SafeFileHandle CreateFile(string fileName, uint desiredAccess, uint shareMode, IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);

	[LibraryImport("winusb.dll", EntryPoint = "WinUsb_Initialize", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static partial bool WinUsbInitialize(SafeFileHandle deviceHandle, out IntPtr interfaceHandle);

	[LibraryImport("winusb.dll", EntryPoint = "WinUsb_Free", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static partial bool WinUsbFree(IntPtr interfaceHandle);

	[LibraryImport("winusb.dll", EntryPoint = "WinUsb_GetDescriptor", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static partial bool WinUsbGetDescriptor(IntPtr interfaceHandle, byte descriptorType, byte index, ushort languageId, byte* buffer, uint bufferLength, out uint lengthTransferred);

	[LibraryImport("winusb.dll", EntryPoint = "WinUsb_ResetPipe", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static partial bool WinUsbResetPipe(IntPtr interfaceHandle, byte pipeId);

	[LibraryImport("winusb.dll", EntryPoint = "WinUsb_SetPipePolicy", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static partial bool WinUsbSetPipePolicy(IntPtr interfaceHandle, byte pipeId, uint policyType, uint valueLength, void* value);

	[LibraryImport("winusb.dll", EntryPoint = "WinUsb_WritePipe", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static partial bool WinUsbWritePipe(IntPtr interfaceHandle, byte pipeId, byte* buffer, uint bufferLength, out uint lengthTransferred, IntPtr overlapped);

	public static IOException LastError(string action)
		=> new($"{action} failed: {Marshal.GetLastPInvokeErrorMessage()} (Win32 error {Marshal.GetLastPInvokeError()}).");
}

using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.InteropServices;

namespace PanoramicData.Dmx.Usb.LibUsb;

/// <summary>libusb-1.0 declarations, resolved to the platform's library name.</summary>
[ExcludeFromCodeCoverage(Justification = "Native declarations only; a Linux container run loads them.")]
internal static unsafe partial class LibUsbNative
{
	private const string Library = "libusb-1.0";
	private static readonly Lock ResolverLock = new();
	private static bool _resolverSet;

	/// <summary>Maps the library name to libusb-1.0.so.0 on Linux and the Homebrew or MacPorts dylib on macOS.</summary>
	public static void EnsureResolver()
	{
		lock (ResolverLock)
		{
			if (!_resolverSet)
			{
				NativeLibrary.SetDllImportResolver(typeof(LibUsbNative).Assembly, Resolve);
				_resolverSet = true;
			}
		}
	}

	[LibraryImport(Library, EntryPoint = "libusb_init")]
	public static partial int Init(out IntPtr context);

	[LibraryImport(Library, EntryPoint = "libusb_get_device_list")]
	public static partial nint GetDeviceList(IntPtr context, out IntPtr list);

	[LibraryImport(Library, EntryPoint = "libusb_free_device_list")]
	public static partial void FreeDeviceList(IntPtr list, int unreferenceDevices);

	[LibraryImport(Library, EntryPoint = "libusb_get_device_descriptor")]
	public static partial int GetDeviceDescriptor(IntPtr device, byte* descriptor);

	[LibraryImport(Library, EntryPoint = "libusb_get_bus_number")]
	public static partial byte GetBusNumber(IntPtr device);

	[LibraryImport(Library, EntryPoint = "libusb_get_port_numbers")]
	public static partial int GetPortNumbers(IntPtr device, byte* portNumbers, int length);

	[LibraryImport(Library, EntryPoint = "libusb_open")]
	public static partial int Open(IntPtr device, out IntPtr handle);

	[LibraryImport(Library, EntryPoint = "libusb_close")]
	public static partial void Close(IntPtr handle);

	[LibraryImport(Library, EntryPoint = "libusb_get_string_descriptor_ascii")]
	public static partial int GetStringDescriptorAscii(IntPtr handle, byte index, byte* data, int length);

	[LibraryImport(Library, EntryPoint = "libusb_set_auto_detach_kernel_driver")]
	public static partial int SetAutoDetachKernelDriver(IntPtr handle, int enable);

	[LibraryImport(Library, EntryPoint = "libusb_claim_interface")]
	public static partial int ClaimInterface(IntPtr handle, int interfaceNumber);

	[LibraryImport(Library, EntryPoint = "libusb_release_interface")]
	public static partial int ReleaseInterface(IntPtr handle, int interfaceNumber);

	[LibraryImport(Library, EntryPoint = "libusb_control_transfer")]
	public static partial int ControlTransfer(IntPtr handle, byte requestType, byte request, ushort value, ushort index, byte* data, ushort length, uint timeout);

	[LibraryImport(Library, EntryPoint = "libusb_clear_halt")]
	public static partial int ClearHalt(IntPtr handle, byte endpoint);

	[LibraryImport(Library, EntryPoint = "libusb_bulk_transfer")]
	public static partial int BulkTransfer(IntPtr handle, byte endpoint, byte* data, int length, out int transferred, uint timeout);

	[LibraryImport(Library, EntryPoint = "libusb_error_name")]
	public static partial IntPtr ErrorName(int errorCode);

	public static IOException Error(string action, int code)
		=> new($"{action} failed: {Marshal.PtrToStringUTF8(ErrorName(code))} (libusb error {code}).");

	private static IntPtr Resolve(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
	{
		if (libraryName != Library)
		{
			return IntPtr.Zero;
		}

		string[] candidates = OperatingSystem.IsMacOS()
			? ["libusb-1.0.0.dylib", "libusb-1.0.dylib", "/opt/homebrew/lib/libusb-1.0.0.dylib", "/usr/local/lib/libusb-1.0.0.dylib", "/opt/local/lib/libusb-1.0.0.dylib"]
			: ["libusb-1.0.so.0", "libusb-1.0.so"];
		foreach (var candidate in candidates)
		{
			if (NativeLibrary.TryLoad(candidate, assembly, searchPath, out var handle))
			{
				return handle;
			}
		}

		return IntPtr.Zero;
	}
}

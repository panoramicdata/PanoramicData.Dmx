using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using static PanoramicData.Dmx.Usb.LibUsb.LibUsbNative;

namespace PanoramicData.Dmx.Usb.LibUsb;

/// <summary>Finds and opens devices through libusb-1.0 on Linux and macOS. A device's path is its bus and port chain, as in sysfs.</summary>
[ExcludeFromCodeCoverage(Justification = "Hardware boundary with no logic of its own; live verification on Linux and macOS is pending.")]
internal sealed unsafe class LibUsbBackend : IUsbBackend
{
	private readonly Lazy<IntPtr> _context = new(CreateContext);

	public IReadOnlyList<UsbDeviceIdentity> Enumerate(UsbDeviceQuery query)
	{
		ArgumentNullException.ThrowIfNull(query);
		return WithDevices(devices => devices
			.Select(device => Describe(device, query))
			.OfType<UsbDeviceIdentity>()
			.ToList());
	}

	public IUsbTransport Open(UsbDeviceIdentity device)
	{
		ArgumentNullException.ThrowIfNull(device);
		var handle = WithDevices(devices =>
		{
			var match = devices.FirstOrDefault(d => PathOf(d) == device.Path);
			if (match == IntPtr.Zero)
			{
				throw new IOException($"No USB device is attached at '{device.Path}'.");
			}

			var result = LibUsbNative.Open(match, out var opened);
			return result == 0 ? opened : throw Error($"Opening '{device.Path}'", result);
		});

		// Not supported on macOS, where no kernel driver claims the interface anyway.
		_ = SetAutoDetachKernelDriver(handle, 1);
		var claimed = ClaimInterface(handle, 0);
		if (claimed != 0)
		{
			Close(handle);
			throw Error("Claiming interface 0", claimed);
		}

		return new LibUsbTransport(handle);
	}

	private static IntPtr CreateContext()
	{
		EnsureResolver();
		var result = Init(out var context);
		return result == 0 ? context : throw Error("libusb_init", result);
	}

	private T WithDevices<T>(Func<IReadOnlyList<IntPtr>, T> action)
	{
		var count = GetDeviceList(_context.Value, out var list);
		if (count < 0)
		{
			throw Error("libusb_get_device_list", (int)count);
		}

		try
		{
			var devices = new IntPtr[count];
			Marshal.Copy(list, devices, 0, (int)count);
			return action(devices);
		}
		finally
		{
			FreeDeviceList(list, 1);
		}
	}

	private static UsbDeviceIdentity? Describe(IntPtr device, UsbDeviceQuery query)
	{
		var descriptor = stackalloc byte[18];
		if (GetDeviceDescriptor(device, descriptor) != 0)
		{
			return null;
		}

		var vendorId = (ushort)(descriptor[8] | (descriptor[9] << 8));
		var productId = (ushort)(descriptor[10] | (descriptor[11] << 8));
		if (vendorId != query.VendorId || !query.ProductIds.Contains(productId))
		{
			return null;
		}

		var (serial, product) = ReadStrings(device, descriptor[16], descriptor[15]);
		return new UsbDeviceIdentity(vendorId, productId, serial, PathOf(device), product);
	}

	private static (string? Serial, string? Product) ReadStrings(IntPtr device, byte serialIndex, byte productIndex)
	{
		if (LibUsbNative.Open(device, out var handle) != 0)
		{
			return (null, null);
		}

		try
		{
			return (ReadString(handle, serialIndex), ReadString(handle, productIndex));
		}
		finally
		{
			Close(handle);
		}
	}

	private static string? ReadString(IntPtr handle, byte index)
	{
		if (index == 0)
		{
			return null;
		}

		var buffer = stackalloc byte[256];
		var length = GetStringDescriptorAscii(handle, index, buffer, 256);
		return length > 0 ? Encoding.ASCII.GetString(buffer, length) : null;
	}

	private static string PathOf(IntPtr device)
	{
		var ports = stackalloc byte[8];
		var depth = GetPortNumbers(device, ports, 8);
		var chain = new StringBuilder();
		for (var i = 0; i < depth; i++)
		{
			chain.Append(i == 0 ? '-' : '.').Append(ports[i].ToString(CultureInfo.InvariantCulture));
		}

		return GetBusNumber(device).ToString(CultureInfo.InvariantCulture) + chain;
	}
}

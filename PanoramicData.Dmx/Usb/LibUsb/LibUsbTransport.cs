using System.Diagnostics.CodeAnalysis;
using static PanoramicData.Dmx.Usb.LibUsb.LibUsbNative;

namespace PanoramicData.Dmx.Usb.LibUsb;

/// <summary>One device opened with libusb, interface 0 claimed.</summary>
[ExcludeFromCodeCoverage(Justification = "Hardware boundary with no logic of its own; live verification on Linux and macOS is pending.")]
internal sealed unsafe class LibUsbTransport(IntPtr handle) : IUsbTransport
{
	private const byte DeviceToHostStandard = 0x80;
	private const byte GetDescriptorRequest = 0x06;
	private const ushort ConfigurationDescriptor = 0x0200;
	private const uint ControlTimeoutMilliseconds = 1000;

	private uint _timeoutMilliseconds = 500;

	public byte[] ReadConfigurationDescriptor()
	{
		var buffer = new byte[256];
		fixed (byte* pointer = buffer)
		{
			var length = ControlTransfer(handle, DeviceToHostStandard, GetDescriptorRequest, ConfigurationDescriptor, 0, pointer, (ushort)buffer.Length, ControlTimeoutMilliseconds);
			return length >= 0 ? buffer[..length] : throw Error("Reading the configuration descriptor", length);
		}
	}

	public void PrepareBulkOut(byte endpoint, TimeSpan timeout)
	{
		var result = ClearHalt(handle, endpoint);
		if (result != 0)
		{
			throw Error("libusb_clear_halt", result);
		}

		_timeoutMilliseconds = (uint)timeout.TotalMilliseconds;
	}

	public int Write(byte endpoint, ReadOnlySpan<byte> data)
	{
		fixed (byte* pointer = data)
		{
			var result = BulkTransfer(handle, endpoint, pointer, data.Length, out var transferred, _timeoutMilliseconds);
			return result == 0 ? transferred : throw Error("libusb_bulk_transfer", result);
		}
	}

	public void Dispose()
	{
		_ = ReleaseInterface(handle, 0);
		Close(handle);
	}
}

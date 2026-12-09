using Microsoft.Win32.SafeHandles;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.Versioning;
using static PanoramicData.Dmx.Usb.Windows.WinUsbNative;

namespace PanoramicData.Dmx.Usb.Windows;

/// <summary>One device opened with WinUSB.</summary>
[SupportedOSPlatform("windows")]
[ExcludeFromCodeCoverage(Justification = "Hardware boundary with no logic of its own; the live tests exercise it against a real device.")]
internal sealed unsafe class WinUsbTransport(SafeFileHandle file, IntPtr usb) : IUsbTransport
{
	public byte[] ReadConfigurationDescriptor()
	{
		var buffer = new byte[256];
		fixed (byte* pointer = buffer)
		{
			if (!WinUsbGetDescriptor(usb, ConfigurationDescriptorType, 0, 0, pointer, (uint)buffer.Length, out var length))
			{
				throw LastError("WinUsb_GetDescriptor");
			}

			return buffer[..(int)length];
		}
	}

	public void PrepareBulkOut(byte endpoint, TimeSpan timeout)
	{
		if (!WinUsbResetPipe(usb, endpoint))
		{
			throw LastError("WinUsb_ResetPipe");
		}

		var milliseconds = (uint)timeout.TotalMilliseconds;
		byte off = 0;
		if (!WinUsbSetPipePolicy(usb, endpoint, PipeTransferTimeout, sizeof(uint), &milliseconds)
			|| !WinUsbSetPipePolicy(usb, endpoint, ShortPacketTerminate, sizeof(byte), &off)
			|| !WinUsbSetPipePolicy(usb, endpoint, RawIo, sizeof(byte), &off))
		{
			throw LastError("WinUsb_SetPipePolicy");
		}
	}

	public int Write(byte endpoint, ReadOnlySpan<byte> data)
	{
		fixed (byte* pointer = data)
		{
			return WinUsbWritePipe(usb, endpoint, pointer, (uint)data.Length, out var written, IntPtr.Zero)
				? (int)written
				: throw LastError("WinUsb_WritePipe");
		}
	}

	public void Dispose()
	{
		WinUsbFree(usb);
		file.Dispose();
	}
}

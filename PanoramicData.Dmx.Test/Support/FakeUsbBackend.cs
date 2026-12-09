using PanoramicData.Dmx.Usb;

namespace PanoramicData.Dmx.Test.Support;

/// <summary>A USB backend with a fixed list of devices; each open hands out the next scripted transport.</summary>
internal sealed class FakeUsbBackend : IUsbBackend
{
	public static UsbDeviceIdentity Micro { get; } = new(0x15E4, 0x005A, "MICRO-B", @"\\?\usb#vid_15e4&pid_005a#micro-b#{guid}", "SoundSwitch DMX Micro Interface");

	public static UsbDeviceIdentity ControlOne { get; } = new(0x15E4, 0x0054, "C1", @"\\?\usb#vid_15e4&pid_0054&mi_00#c1#{guid}", null);

	public List<UsbDeviceIdentity> Devices { get; } = [];

	public List<UsbDeviceQuery> Queries { get; } = [];

	public List<UsbDeviceIdentity> Opened { get; } = [];

	/// <summary>Transports for the next opens, in order; once empty, each open gets a new one.</summary>
	public Queue<FakeTransport> Transports { get; } = new();

	/// <summary>Exceptions the next opens throw, in order.</summary>
	public Queue<Exception> OpenFailures { get; } = new();

	public List<FakeTransport> Handed { get; } = [];

	public IReadOnlyList<UsbDeviceIdentity> Enumerate(UsbDeviceQuery query)
	{
		Queries.Add(query);
		return Devices;
	}

	public IUsbTransport Open(UsbDeviceIdentity device)
	{
		Opened.Add(device);
		if (OpenFailures.TryDequeue(out var failure))
		{
			throw failure;
		}

		var transport = Transports.TryDequeue(out var next) ? next : new FakeTransport();
		Handed.Add(transport);
		return transport;
	}
}

using PanoramicData.Dmx.Drivers;
using PanoramicData.Dmx.Usb;

namespace PanoramicData.Dmx.SoundSwitch;

/// <summary>Opens a SoundSwitch interface, initialises it and sends it frames.</summary>
internal sealed class SoundSwitchDriver(IUsbBackend backend, SoundSwitchOptions options, Action<TimeSpan> pause) : IDmxDriver
{
	private static readonly TimeSpan TransferTimeout = TimeSpan.FromMilliseconds(500);
	private static readonly TimeSpan MicroSettleTime = TimeSpan.FromMilliseconds(200);

	private readonly byte[] _frame = new byte[SoundSwitchProtocol.FrameLength];
	private IUsbTransport? _transport;
	private DmxDeviceInfo? _device;

	public DmxDeviceInfo Device => _device ?? throw new InvalidOperationException("The SoundSwitch interface has not been connected.");

	public int WarmUpFrames => Device.Kind == DmxInterfaceKind.SoundSwitchControlOne ? 2 : 50;

	// Once a device with a serial number has been opened, reconnects go back to that device only.
	public void Connect()
	{
		Disconnect();
		var pinnedSerial = _device?.SerialNumber;
		var (info, usb) = SoundSwitchDiscovery.Select(
			SoundSwitchDiscovery.Find(backend),
			pinnedSerial ?? options.SerialNumber,
			pinnedSerial is null ? options.DevicePath : null);
		var transport = backend.Open(usb);
		try
		{
			Initialise(transport, info.Kind);
		}
		catch
		{
			transport.Dispose();
			throw;
		}

		_transport = transport;
		_device = info;
	}

	public void Send(int universe, ReadOnlySpan<byte> slots)
	{
		var transport = _transport ?? throw new InvalidOperationException("The SoundSwitch interface is not connected.");
		ArgumentOutOfRangeException.ThrowIfNegative(universe);
		ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(universe, Device.UniverseCount);
		SoundSwitchProtocol.WriteFrame(_frame, (byte)universe, slots);
		WriteExact(transport, _frame);
	}

	public void Disconnect()
	{
		_transport?.Dispose();
		_transport = null;
	}

	public void Dispose() => Disconnect();

	private void Initialise(IUsbTransport transport, DmxInterfaceKind kind)
	{
		var configuration = UsbConfiguration.Parse(transport.ReadConfigurationDescriptor());
		var hasBulkOut = configuration.Endpoints.Any(static e => e is { InterfaceNumber: 0, AlternateSetting: 0, Address: SoundSwitchProtocol.BulkOutEndpoint, IsBulk: true, MaxPacketSize: SoundSwitchProtocol.BulkPacketSize });
		if (configuration.ConfigurationValue != SoundSwitchProtocol.ConfigurationValue || !hasBulkOut)
		{
			throw new DmxException("The device does not have the SoundSwitch layout (configuration 1, interface 0, bulk OUT endpoint 0x01 of 64 bytes).");
		}

		transport.PrepareBulkOut(SoundSwitchProtocol.BulkOutEndpoint, TransferTimeout);
		foreach (var packet in SoundSwitchProtocol.InitializationPackets(kind))
		{
			WriteExact(transport, packet);
		}

		if (kind == DmxInterfaceKind.SoundSwitchMicro)
		{
			pause(MicroSettleTime);
		}
	}

	private static void WriteExact(IUsbTransport transport, ReadOnlySpan<byte> data)
	{
		var written = transport.Write(SoundSwitchProtocol.BulkOutEndpoint, data);
		if (written != data.Length)
		{
			throw new IOException($"The SoundSwitch interface accepted {written} of {data.Length} bytes.");
		}
	}
}

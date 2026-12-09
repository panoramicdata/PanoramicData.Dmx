namespace PanoramicData.Dmx.SoundSwitch;

/// <summary>
/// The SoundSwitch USB protocol: 12-byte initialisation packets and 522-byte DMX frames, written to bulk OUT endpoint 1.
/// The device has no IN endpoint, so it never confirms anything.
/// </summary>
internal static class SoundSwitchProtocol
{
	internal const ushort VendorId = 0x15E4;
	internal const ushort MicroProductId53 = 0x0053;
	internal const ushort MicroProductId5A = 0x005A;
	internal const ushort ControlOneProductId = 0x0054;
	internal const byte ConfigurationValue = 1;
	internal const byte BulkOutEndpoint = 0x01;
	internal const ushort BulkPacketSize = 64;
	internal const int HeaderLength = 10;
	internal const int FrameLength = 522;

	/// <summary>The interface GUID of SoundSwitch's own Micro driver, used when the registry names none.</summary>
	internal static Guid MicroDriverInterfaceGuid { get; } = new("D1AC763B-3888-46C8-AB2F-99C060EE0599");

	/// <summary>Initialisation packet A: <c>sTRt 02 00 04 00 00 00 01 00</c>.</summary>
	internal static byte[] InitPacketA => ControlPacket(0x00, 0x00, 0x01, 0x00);

	/// <summary>Initialisation packet B: <c>sTRt 02 00 04 00 01 00 FF FF</c>.</summary>
	internal static byte[] InitPacketB => ControlPacket(0x01, 0x00, 0xFF, 0xFF);

	/// <summary>Initialisation packet C, Control One only: <c>sTRt 02 00 04 00 01 00 01 00</c>.</summary>
	internal static byte[] InitPacketC => ControlPacket(0x01, 0x00, 0x01, 0x00);

	/// <summary>The packets that initialise a device, in order.</summary>
	internal static IReadOnlyList<byte[]> InitializationPackets(DmxInterfaceKind kind)
	{
		return kind == DmxInterfaceKind.SoundSwitchControlOne
			? [InitPacketA, InitPacketB, InitPacketA, InitPacketC]
			: [InitPacketA, InitPacketB];
	}

	/// <summary>Writes a DMX frame, <c>sTRt 01 00 02 02 &lt;port&gt; 00</c> then 512 slot values, into <paramref name="frame"/>.</summary>
	internal static void WriteFrame(Span<byte> frame, byte port, ReadOnlySpan<byte> slots)
	{
		ArgumentOutOfRangeException.ThrowIfNotEqual(frame.Length, FrameLength);
		ArgumentOutOfRangeException.ThrowIfNotEqual(slots.Length, DmxUniverse.ChannelCount);
		"sTRt"u8.CopyTo(frame);
		frame[4] = 0x01;
		frame[5] = 0x00;
		frame[6] = 0x02;
		frame[7] = 0x02;
		frame[8] = port;
		frame[9] = 0x00;
		slots.CopyTo(frame[HeaderLength..]);
	}

	private static byte[] ControlPacket(byte b8, byte b9, byte b10, byte b11)
	{
		return [(byte)'s', (byte)'T', (byte)'R', (byte)'t', 0x02, 0x00, 0x04, 0x00, b8, b9, b10, b11];
	}
}

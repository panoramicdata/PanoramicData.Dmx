using PanoramicData.Dmx.Usb;

namespace PanoramicData.Dmx.Test.Support;

/// <summary>A USB transport that records every write and answers with a scripted descriptor.</summary>
internal sealed class FakeTransport : IUsbTransport
{
	/// <summary>The SoundSwitch configuration descriptor, as read from a real Micro.</summary>
	public static byte[] SoundSwitchDescriptor => Convert.FromHexString("09021900010100803209040000010000000007050102400000");

	public byte[] Descriptor { get; set; } = SoundSwitchDescriptor;

	public List<(byte Endpoint, byte[] Data)> Writes { get; } = [];

	public List<(byte Endpoint, TimeSpan Timeout)> Prepared { get; } = [];

	/// <summary>Zero-based indexes of the writes that throw <see cref="IOException"/>.</summary>
	public HashSet<int> FailingWrites { get; } = [];

	/// <summary>When set, every write reports this many bytes accepted.</summary>
	public int? ShortWriteLength { get; set; }

	public int WriteAttempts { get; private set; }

	public bool IsDisposed { get; private set; }

	public byte[] ReadConfigurationDescriptor() => Descriptor;

	public void PrepareBulkOut(byte endpoint, TimeSpan timeout) => Prepared.Add((endpoint, timeout));

	public int Write(byte endpoint, ReadOnlySpan<byte> data)
	{
		if (FailingWrites.Contains(WriteAttempts++))
		{
			throw new IOException("Write failed.");
		}

		Writes.Add((endpoint, data.ToArray()));
		return ShortWriteLength ?? data.Length;
	}

	public void Dispose() => IsDisposed = true;
}

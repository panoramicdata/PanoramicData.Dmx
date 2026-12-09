using PanoramicData.Dmx.Drivers;

namespace PanoramicData.Dmx.Test.Support;

/// <summary>A driver that records frames, and fails sends or connects when scripted to.</summary>
internal sealed class FakeDriver(int universeCount) : IDmxDriver
{
	public DmxDeviceInfo Device { get; } = new(
		universeCount == 2 ? DmxInterfaceKind.SoundSwitchControlOne : DmxInterfaceKind.SoundSwitchMicro,
		"Fake",
		0x15E4,
		0x005A,
		"SERIAL",
		"fake-path",
		universeCount);

	public int WarmUpFrames { get; set; }

	public List<(int Universe, byte[] Slots)> Sent { get; } = [];

	/// <summary>Zero-based indexes of the sends that throw <see cref="IOException"/>.</summary>
	public HashSet<int> FailingSends { get; } = [];

	/// <summary>Zero-based indexes of the sends that throw something other than a device failure.</summary>
	public HashSet<int> BuggySends { get; } = [];

	/// <summary>Exceptions the next connects throw, in order; once empty, connects succeed.</summary>
	public Queue<Exception> ConnectFailures { get; } = new();

	public int SendAttempts { get; private set; }

	public int Connects { get; private set; }

	public int Disconnects { get; private set; }

	public bool IsDisposed { get; private set; }

	/// <summary>Runs after each successful send, on the sending thread.</summary>
	public Action? AfterSend { get; set; }

	public void Connect()
	{
		if (ConnectFailures.TryDequeue(out var failure))
		{
			throw failure;
		}

		Connects++;
	}

	/// <summary>When set, sends wait for it, so a test can subscribe to events before the first send.</summary>
	public ManualResetEventSlim? SendGate { get; set; }

	public void Send(int universe, ReadOnlySpan<byte> slots)
	{
		SendGate?.Wait();
		var attempt = SendAttempts++;
		if (FailingSends.Contains(attempt))
		{
			throw new IOException($"Send {attempt} failed.");
		}

		if (BuggySends.Contains(attempt))
		{
			throw new InvalidOperationException($"Send {attempt} hit a bug.");
		}

		lock (Sent)
		{
			Sent.Add((universe, slots.ToArray()));
		}

		AfterSend?.Invoke();
	}

	public void Disconnect() => Disconnects++;

	public void Dispose() => IsDisposed = true;
}

using PanoramicData.Dmx.Timing;

namespace PanoramicData.Dmx.Test.Support;

/// <summary>Records each wait and advances the fake clock by it; reports a stop after a set number of waits.</summary>
internal sealed class FakeWaiter(FakeTime time, int waitsBeforeStop) : IFrameWaiter
{
	public List<TimeSpan> Waits { get; } = [];

	public bool IsStopped { get; private set; }

	public bool IsDisposed { get; private set; }

	/// <summary>Extra time each wait takes beyond what was asked, to simulate a slow wake-up.</summary>
	public TimeSpan Oversleep { get; set; }

	public bool Wait(TimeSpan delay)
	{
		Waits.Add(delay);
		time.Advance(delay + Oversleep);
		if (Waits.Count > waitsBeforeStop)
		{
			IsStopped = true;
		}

		return !IsStopped;
	}

	public void Stop() => IsStopped = true;

	public void Dispose() => IsDisposed = true;
}

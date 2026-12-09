namespace PanoramicData.Dmx.Timing;

/// <summary>Waits on an event; about a millisecond of precision on Linux and macOS, the 15.6 ms timer tick on Windows.</summary>
internal sealed class StopSignalWaiter : IFrameWaiter
{
	private readonly ManualResetEventSlim _stop = new(false);

	public bool Wait(TimeSpan delay) => !_stop.Wait(delay);

	public void Stop() => _stop.Set();

	public void Dispose() => _stop.Dispose();
}

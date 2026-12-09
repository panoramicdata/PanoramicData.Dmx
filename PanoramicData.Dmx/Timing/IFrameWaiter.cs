namespace PanoramicData.Dmx.Timing;

/// <summary>Waits between frames, and ends the wait early once stopped.</summary>
internal interface IFrameWaiter : IDisposable
{
	/// <summary>Waits for <paramref name="delay"/>; false once <see cref="Stop"/> has been called.</summary>
	bool Wait(TimeSpan delay);

	/// <summary>Ends the current wait and every later one.</summary>
	void Stop();
}

namespace PanoramicData.Dmx.Timing;

/// <summary>
/// Frame deadlines at a fixed rate, kept on absolute times so a late wake-up shortens the next wait instead of slowing the
/// rate; after a stall of more than one period it skips ahead rather than sending a burst.
/// </summary>
internal sealed class FrameScheduler
{
	private readonly TimeProvider _time;
	private readonly long _period;
	private long _deadline;

	public FrameScheduler(TimeProvider time, double framesPerSecond)
	{
		_time = time;
		_period = (long)Math.Round(time.TimestampFrequency / framesPerSecond);
		Reset();
	}

	/// <summary>Starts counting periods from now.</summary>
	public void Reset() => _deadline = _time.GetTimestamp();

	/// <summary>How long to wait before the next frame.</summary>
	public TimeSpan NextDelay()
	{
		_deadline += _period;
		var now = _time.GetTimestamp();
		if (now < _deadline)
		{
			return _time.GetElapsedTime(now, _deadline);
		}

		if (now - _deadline > _period)
		{
			_deadline = now;
		}

		return TimeSpan.Zero;
	}
}

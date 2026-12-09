using PanoramicData.Dmx.Drivers;
using PanoramicData.Dmx.Timing;

namespace PanoramicData.Dmx;

/// <summary>
/// The refresher thread's body. It alone touches the driver after the first connect: it sends frames on schedule,
/// reconnects with backoff after a failed write, and on stop sends the blackout and closes the device.
/// </summary>
internal sealed class DmxRefresher(
	IDmxDriver driver,
	IReadOnlyList<DmxUniverse> universes,
	DmxInterfaceOptions options,
	TimeProvider time,
	IFrameWaiter waiter,
	Action<TimeSpan> pause,
	Action<DmxConnectionState, Exception?> stateChanged)
{
	private const int BlackoutRepeats = 3;
	private static readonly TimeSpan BlackoutSpacing = TimeSpan.FromMilliseconds(25);

	private readonly byte[] _slots = new byte[DmxUniverse.ChannelCount];
	private readonly byte[] _zero = new byte[DmxUniverse.ChannelCount];
	private long _framesSent;
	private int _reconnects;
	private int _warmUpFrames = driver.WarmUpFrames;
	private volatile Exception? _lastError;
	private volatile int _state = (int)DmxConnectionState.Connected;

	public DmxConnectionState State => (DmxConnectionState)_state;

	public long FramesSent => Interlocked.Read(ref _framesSent);

	public int Reconnects => Volatile.Read(ref _reconnects);

	public Exception? LastError => _lastError;

	public void Run()
	{
		try
		{
			var scheduler = new FrameScheduler(time, options.RefreshRate);
			var running = true;
			while (running)
			{
				running = State == DmxConnectionState.Connected ? SendThenWait(scheduler) : Reconnect(scheduler);
			}

			Shutdown();
		}
		finally
		{
			driver.Dispose();
			waiter.Dispose();
		}
	}

	private bool SendThenWait(FrameScheduler scheduler)
		=> !TrySendFrame() || waiter.Wait(scheduler.NextDelay());

	private bool TrySendFrame()
	{
		try
		{
			for (var universe = 0; universe < universes.Count; universe++)
			{
				universes[universe].CopyTo(_slots);
				driver.Send(universe, _warmUpFrames > 0 ? _zero : _slots);
			}
		}
		catch (Exception ex) when (ex is IOException or DmxException)
		{
			driver.Disconnect();
			SetState(DmxConnectionState.Reconnecting, ex);
			return false;
		}

		_warmUpFrames = Math.Max(0, _warmUpFrames - 1);
		Interlocked.Increment(ref _framesSent);
		return true;
	}

	private bool Reconnect(FrameScheduler scheduler)
	{
		var delay = options.ReconnectDelay;
		while (waiter.Wait(delay))
		{
			try
			{
				driver.Connect();
			}
			catch (Exception ex) when (ex is IOException or DmxException)
			{
				_lastError = ex;
				delay = TimeSpan.FromTicks(Math.Min(delay.Ticks * 2, options.MaxReconnectDelay.Ticks));
				continue;
			}

			Interlocked.Increment(ref _reconnects);
			_warmUpFrames = driver.WarmUpFrames;
			scheduler.Reset();
			SetState(DmxConnectionState.Connected, null);
			return true;
		}

		return false;
	}

	private void Shutdown()
	{
		if (State == DmxConnectionState.Connected && options.BlackoutOnClose)
		{
			SendBlackout();
		}

		driver.Disconnect();
		SetState(DmxConnectionState.Disconnected, null);
	}

	// Repeated because the device never confirms a frame; a failure here only means the lights may stay on.
	private void SendBlackout()
	{
		try
		{
			for (var repeat = 0; repeat < BlackoutRepeats; repeat++)
			{
				if (repeat > 0)
				{
					pause(BlackoutSpacing);
				}

				for (var universe = 0; universe < universes.Count; universe++)
				{
					driver.Send(universe, _zero);
				}
			}
		}
		catch (Exception ex) when (ex is IOException or DmxException)
		{
			_lastError = ex;
		}
	}

	private void SetState(DmxConnectionState state, Exception? error)
	{
		if (error is not null)
		{
			_lastError = error;
		}

		_state = (int)state;
		stateChanged(state, error);
	}
}

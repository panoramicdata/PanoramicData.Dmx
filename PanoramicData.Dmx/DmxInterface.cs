using PanoramicData.Dmx.Drivers;
using PanoramicData.Dmx.Timing;
using System.Diagnostics;

namespace PanoramicData.Dmx;

/// <summary>
/// An open DMX output device. A background thread sends every universe to the device at
/// <see cref="DmxInterfaceOptions.RefreshRate"/>; set channel values on <see cref="Universes"/> from any thread. After a
/// failed write the thread reopens the device by itself. Dispose to stop: the lights are blacked out first by default.
/// </summary>
public sealed class DmxInterface : IDisposable
{
	private readonly DmxRefresher _refresher;
	private readonly IFrameWaiter _waiter;
	private readonly Thread _thread;
	private int _disposed;

	internal DmxInterface(IDmxDriver driver, DmxInterfaceOptions options, TimeProvider time, IFrameWaiter waiter, Action<TimeSpan> pause)
	{
		Device = driver.Device;
		Universes = [.. Enumerable.Range(0, Device.UniverseCount).Select(static _ => new DmxUniverse())];
		_waiter = waiter;
		_refresher = new DmxRefresher(driver, Universes, options, time, waiter, pause, RaiseStateChanged);
		_thread = new Thread(_refresher.Run) { IsBackground = true, Name = "PanoramicData.Dmx refresher" };
		_thread.Start();
	}

	/// <summary>Raised on the refresher thread when <see cref="State"/> changes. Handlers must return quickly; an exception they throw is ignored.</summary>
	public event EventHandler<DmxStateChangedEventArgs>? StateChanged;

	/// <summary>The device this interface sends to.</summary>
	public DmxDeviceInfo Device { get; }

	/// <summary>The device's universes, one per output port.</summary>
	public IReadOnlyList<DmxUniverse> Universes { get; }

	/// <summary>The first universe.</summary>
	public DmxUniverse Universe => Universes[0];

	/// <summary>Whether frames are being sent, the device is being reopened, or the interface is closed.</summary>
	public DmxConnectionState State => _refresher.State;

	/// <summary>Refresh cycles completed: each sends one frame to every universe.</summary>
	public long FramesSent => _refresher.FramesSent;

	/// <summary>How many times the device has been reopened after a failure.</summary>
	public int ReconnectCount => _refresher.Reconnects;

	/// <summary>The most recent failure, or null if there has been none.</summary>
	public Exception? LastError => _refresher.LastError;

	/// <summary>Sets every channel of every universe to zero.</summary>
	public void Blackout()
	{
		foreach (var universe in Universes)
		{
			universe.Clear();
		}
	}

	/// <summary>Stops the refresher, sends the blackout unless disabled, and closes the device.</summary>
	public void Dispose()
	{
		if (Interlocked.Exchange(ref _disposed, 1) != 0)
		{
			return;
		}

		_waiter.Stop();
		if (Thread.CurrentThread != _thread)
		{
			_thread.Join();
		}
	}

	private void RaiseStateChanged(DmxConnectionState state, Exception? error)
	{
		var handler = StateChanged;
		if (handler is null)
		{
			return;
		}

		try
		{
			handler(this, new DmxStateChangedEventArgs(state, error));
		}
		catch (Exception ex) when (ex is not OutOfMemoryException)
		{
			// A handler's failure must not stop the refresher, which would leave the lights frozen.
			Trace.TraceWarning("A DmxInterface.StateChanged handler threw {0}: {1}", ex.GetType().Name, ex.Message);
		}
	}
}

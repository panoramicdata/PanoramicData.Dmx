using Microsoft.Win32.SafeHandles;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace PanoramicData.Dmx.Timing;

/// <summary>Waits on a Windows high-resolution waitable timer, so 25 ms waits take 25 ms rather than a multiple of the 15.6 ms tick.</summary>
[SupportedOSPlatform("windows")]
[ExcludeFromCodeCoverage(Justification = "Windows timer boundary with no logic of its own; the live refresh-rate test exercises it.")]
internal sealed partial class HighResolutionWaiter : IFrameWaiter
{
	private const uint HighResolution = 0x2;
	private const uint TimerAllAccess = 0x1F0003;

	private readonly ManualResetEventSlim _stop = new(false);
	private readonly TimerHandle _timer;
	private readonly WaitHandle[] _handles;

	private HighResolutionWaiter(SafeWaitHandle timer)
	{
		_timer = new TimerHandle(timer);
		_handles = [_stop.WaitHandle, _timer];
	}

	/// <summary>A waiter, or null where Windows has no high-resolution timers (before Windows 10 1803).</summary>
	public static HighResolutionWaiter? TryCreate()
	{
		var handle = CreateWaitableTimerExW(IntPtr.Zero, IntPtr.Zero, HighResolution, TimerAllAccess);
		if (handle.IsInvalid)
		{
			handle.Dispose();
			return null;
		}

		return new HighResolutionWaiter(handle);
	}

	public bool Wait(TimeSpan delay)
	{
		if (delay <= TimeSpan.Zero)
		{
			return !_stop.IsSet;
		}

		var due = -delay.Ticks;
		if (!SetWaitableTimer(_timer.SafeWaitHandle, ref due, 0, IntPtr.Zero, IntPtr.Zero, false))
		{
			return !_stop.Wait(delay);
		}

		return WaitHandle.WaitAny(_handles) != 0;
	}

	public void Stop() => _stop.Set();

	public void Dispose()
	{
		_timer.Dispose();
		_stop.Dispose();
	}

	[LibraryImport("kernel32.dll", SetLastError = true)]
	private static partial SafeWaitHandle CreateWaitableTimerExW(IntPtr attributes, IntPtr name, uint flags, uint desiredAccess);

	[LibraryImport("kernel32.dll", SetLastError = true)]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static partial bool SetWaitableTimer(SafeWaitHandle timer, ref long dueTime, int period, IntPtr completionRoutine, IntPtr argument, [MarshalAs(UnmanagedType.Bool)] bool resume);

	private sealed class TimerHandle : WaitHandle
	{
		public TimerHandle(SafeWaitHandle handle) => SafeWaitHandle = handle;
	}
}

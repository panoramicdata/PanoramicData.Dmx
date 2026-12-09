using PanoramicData.Dmx.Timing;
using PanoramicData.Dmx.Usb;
using System.Diagnostics.CodeAnalysis;

namespace PanoramicData.Dmx.SoundSwitch;

/// <summary>Finds and opens SoundSwitch DMX Micro Interface and SoundSwitch Control One USB interfaces.</summary>
public static class SoundSwitchInterface
{
	/// <summary>Every SoundSwitch interface attached to this computer, Micros first, then by serial number.</summary>
	[ExcludeFromCodeCoverage(Justification = "Hardware entry point; the live tests exercise it.")]
	public static IReadOnlyList<DmxDeviceInfo> GetDevices() => GetDevices(UsbBackends.Current);

	/// <summary>Opens the first SoundSwitch interface attached, with default options.</summary>
	/// <exception cref="DmxException">No SoundSwitch interface is attached, or it could not be opened.</exception>
	[ExcludeFromCodeCoverage(Justification = "Hardware entry point; the live tests exercise it.")]
	public static DmxInterface Open() => Open(new SoundSwitchOptions());

	/// <summary>Opens the SoundSwitch interface that <paramref name="options"/> selects and starts refreshing it.</summary>
	/// <exception cref="DmxException">No matching interface is attached, or it could not be opened.</exception>
	[ExcludeFromCodeCoverage(Justification = "Hardware entry point; the live tests exercise it.")]
	public static DmxInterface Open(SoundSwitchOptions options) => Open(options, UsbBackends.Current, FrameWaiters.Create(), TimeProvider.System, Thread.Sleep);

	internal static IReadOnlyList<DmxDeviceInfo> GetDevices(IUsbBackend backend) => [.. SoundSwitchDiscovery.Find(backend).Select(static d => d.Info)];

	internal static DmxInterface Open(SoundSwitchOptions options, IUsbBackend backend, IFrameWaiter waiter, TimeProvider time, Action<TimeSpan> pause)
	{
		ArgumentNullException.ThrowIfNull(options);
		options.Validate();
		var driver = new SoundSwitchDriver(backend, options, pause);
		try
		{
			driver.Connect();
		}
		catch (IOException ex)
		{
			driver.Dispose();
			waiter.Dispose();
			throw new DmxException($"The SoundSwitch interface could not be opened: {ex.Message}", ex);
		}
		catch (DmxException)
		{
			driver.Dispose();
			waiter.Dispose();
			throw;
		}

		return new DmxInterface(driver, options, time, waiter, pause);
	}
}

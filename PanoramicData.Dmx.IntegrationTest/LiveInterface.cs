using Microsoft.Extensions.Configuration;
using PanoramicData.Dmx.SoundSwitch;

namespace PanoramicData.Dmx.IntegrationTest;

/// <summary>
/// Opens the SoundSwitch interface attached by USB: the first one found, or the one named by <c>Dmx:SerialNumber</c>
/// (user secrets or the <c>Dmx__SerialNumber</c> environment variable). With none attached, tests fail saying so.
/// </summary>
internal static class LiveInterface
{
	private static readonly IConfiguration Configuration = new ConfigurationBuilder()
		.AddUserSecrets(typeof(LiveInterface).Assembly)
		.AddEnvironmentVariables()
		.Build();

	public static string? SerialNumber => Configuration["Dmx:SerialNumber"];

	public static DmxInterface Open(Action<SoundSwitchOptions> configure)
	{
		var options = new SoundSwitchOptions { SerialNumber = SerialNumber };
		configure(options);
		try
		{
			return SoundSwitchInterface.Open(options);
		}
		catch (DmxException ex)
		{
			throw new InvalidOperationException(
				"Integration tests need a SoundSwitch DMX interface attached by USB, with no other program using it. " + ex.Message
				+ " To pick one of several, run 'dotnet user-secrets set Dmx:SerialNumber <serial> --project PanoramicData.Dmx.IntegrationTest'.",
				ex);
		}
	}

	/// <summary>Frames per second over <paramref name="duration"/>, measured after the warm-up frames.</summary>
	public static async Task<double> MeasureRateAsync(DmxInterface dmx, TimeSpan duration, CancellationToken cancellationToken)
	{
		while (dmx.FramesSent < 60)
		{
			await Task.Delay(50, cancellationToken);
		}

		var startFrames = dmx.FramesSent;
		var stopwatch = System.Diagnostics.Stopwatch.StartNew();
		await Task.Delay(duration, cancellationToken);
		var frames = dmx.FramesSent - startFrames;
		return frames / stopwatch.Elapsed.TotalSeconds;
	}
}

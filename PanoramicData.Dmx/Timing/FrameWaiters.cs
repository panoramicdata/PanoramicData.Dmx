using System.Diagnostics.CodeAnalysis;

namespace PanoramicData.Dmx.Timing;

/// <summary>Picks the most precise frame waiter the platform offers.</summary>
[ExcludeFromCodeCoverage(Justification = "Platform switch with no logic of its own; the live refresh-rate test exercises it.")]
internal static class FrameWaiters
{
	public static IFrameWaiter Create()
		=> OperatingSystem.IsWindows()
			? (IFrameWaiter?)HighResolutionWaiter.TryCreate() ?? new StopSignalWaiter()
			: new StopSignalWaiter();
}

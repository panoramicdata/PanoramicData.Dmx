namespace PanoramicData.Dmx.Test.Support;

/// <summary>A clock that moves only when told to, counting in 100 ns ticks.</summary>
internal sealed class FakeTime : TimeProvider
{
	private long _now = 1_000_000;

	public override long TimestampFrequency => TimeSpan.TicksPerSecond;

	public override long GetTimestamp() => _now;

	public void Advance(TimeSpan by) => _now += by.Ticks;
}

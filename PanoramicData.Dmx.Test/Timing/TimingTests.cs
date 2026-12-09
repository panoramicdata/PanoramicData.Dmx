using PanoramicData.Dmx.Test.Support;
using PanoramicData.Dmx.Timing;

namespace PanoramicData.Dmx.Test.Timing;

public class TimingTests
{
	private static readonly TimeSpan Period = TimeSpan.FromMilliseconds(25);

	[Fact]
	public void NextDelay_OnTime_WaitsAFullPeriod()
	{
		var time = new FakeTime();
		var scheduler = new FrameScheduler(time, 40);

		scheduler.NextDelay().Should().Be(Period);
	}

	[Fact]
	public void NextDelay_AfterALateWakeUp_ShortensTheNextWait()
	{
		var time = new FakeTime();
		var scheduler = new FrameScheduler(time, 40);

		time.Advance(Period + TimeSpan.FromMilliseconds(6));
		var delay = scheduler.NextDelay();
		time.Advance(delay);

		delay.Should().Be(TimeSpan.Zero, "the first deadline has already passed");
		scheduler.NextDelay().Should().Be(TimeSpan.FromMilliseconds(19), "deadlines stay on the 25 ms grid");
	}

	[Fact]
	public void NextDelay_AfterAStall_SkipsAheadInsteadOfBursting()
	{
		var time = new FakeTime();
		var scheduler = new FrameScheduler(time, 40);

		time.Advance(TimeSpan.FromMilliseconds(200));

		scheduler.NextDelay().Should().Be(TimeSpan.Zero);
		scheduler.NextDelay().Should().Be(Period, "the deadline restarted from the stall, not 175 ms in the past");
	}

	[Fact]
	public void Reset_RestartsFromNow()
	{
		var time = new FakeTime();
		var scheduler = new FrameScheduler(time, 40);
		time.Advance(TimeSpan.FromSeconds(3));

		scheduler.Reset();

		scheduler.NextDelay().Should().Be(Period);
	}

	[Fact]
	public void DeadlineLoop_KeepsTheAverageRateDespiteOversleeping()
	{
		var time = new FakeTime();
		var waiter = new FakeWaiter(time, int.MaxValue) { Oversleep = TimeSpan.FromMilliseconds(7) };
		var scheduler = new FrameScheduler(time, 40);
		var start = time.GetTimestamp();

		for (var frame = 0; frame < 400; frame++)
		{
			waiter.Wait(scheduler.NextDelay());
		}

		var rate = 400 / time.GetElapsedTime(start).TotalSeconds;
		rate.Should().BeApproximately(40, 0.1);
	}

	[Fact]
	public void StopSignalWaiter_WaitsUntilStopped()
	{
		using var waiter = new StopSignalWaiter();

		waiter.Wait(TimeSpan.FromMilliseconds(1)).Should().BeTrue();
		waiter.Stop();
		waiter.Wait(TimeSpan.FromMinutes(1)).Should().BeFalse("a stopped waiter returns at once");
	}
}

using PanoramicData.Dmx.Test.Support;

namespace PanoramicData.Dmx.Test.Core;

public class DmxRefresherTests
{
	private readonly FakeTime _time = new();
	private readonly List<TimeSpan> _pauses = [];
	private readonly List<(DmxConnectionState State, Exception? Error)> _states = [];

	[Fact]
	public void Run_SendsEachUniverseOnScheduleThenBlacksOutAndCloses()
	{
		var driver = new FakeDriver(2);
		var universes = new[] { new DmxUniverse(), new DmxUniverse() };
		universes[0][1] = 11;
		universes[1][512] = 22;
		var waiter = new FakeWaiter(_time, 2);
		var refresher = Create(driver, universes, waiter, new DmxInterfaceOptions());

		refresher.Run();

		refresher.FramesSent.Should().Be(3);
		driver.Sent.Take(6).Select(s => s.Universe).Should().Equal(0, 1, 0, 1, 0, 1);
		driver.Sent[0].Slots[0].Should().Be(11);
		driver.Sent[1].Slots[511].Should().Be(22);
		waiter.Waits.Should().OnlyContain(w => w == TimeSpan.FromMilliseconds(25));
		driver.Sent.Skip(6).Should().HaveCount(6).And.OnlyContain(s => s.Slots.All(b => b == 0), "the blackout is three all-zero frames per universe");
		_pauses.Should().Equal(TimeSpan.FromMilliseconds(25), TimeSpan.FromMilliseconds(25));
		driver.Disconnects.Should().Be(1);
		driver.IsDisposed.Should().BeTrue();
		waiter.IsDisposed.Should().BeTrue();
		refresher.State.Should().Be(DmxConnectionState.Disconnected);
		_states.Should().Equal((DmxConnectionState.Disconnected, null));
	}

	[Fact]
	public void Run_SendsWarmUpFramesOfZeroFirst()
	{
		var driver = new FakeDriver(1) { WarmUpFrames = 2 };
		var universe = new DmxUniverse();
		universe[1] = 99;

		Create(driver, [universe], new FakeWaiter(_time, 3), new DmxInterfaceOptions { BlackoutOnClose = false }).Run();

		driver.Sent.Select(s => s.Slots[0]).Should().Equal(0, 0, 99, 99);
	}

	[Fact]
	public void Run_WithBlackoutOff_ClosesWithoutSendingIt()
	{
		var driver = new FakeDriver(1);

		Create(driver, [new DmxUniverse()], new FakeWaiter(_time, 0), new DmxInterfaceOptions { BlackoutOnClose = false }).Run();

		driver.Sent.Should().ContainSingle();
		driver.Disconnects.Should().Be(1);
	}

	[Fact]
	public void Run_AfterAFailedWrite_ReconnectsWithBackoffAndResumes()
	{
		var driver = new FakeDriver(1) { WarmUpFrames = 1 };
		driver.FailingSends.Add(1);
		driver.ConnectFailures.Enqueue(new IOException("still gone"));
		driver.ConnectFailures.Enqueue(new DmxException("not attached"));
		var options = new DmxInterfaceOptions { ReconnectDelay = TimeSpan.FromSeconds(1), MaxReconnectDelay = TimeSpan.FromSeconds(3), BlackoutOnClose = false };
		var waiter = new FakeWaiter(_time, 5);
		var refresher = Create(driver, [new DmxUniverse()], waiter, options);

		refresher.Run();

		waiter.Waits.Should().Equal(
			TimeSpan.FromMilliseconds(25),
			TimeSpan.FromSeconds(1),
			TimeSpan.FromSeconds(2),
			TimeSpan.FromSeconds(3),
			TimeSpan.FromMilliseconds(25),
			TimeSpan.FromMilliseconds(25));
		driver.Connects.Should().Be(1);
		refresher.Reconnects.Should().Be(1);
		refresher.LastError.Should().BeOfType<DmxException>();
		_states.Select(s => s.State).Should().Equal(DmxConnectionState.Reconnecting, DmxConnectionState.Connected, DmxConnectionState.Disconnected);
		_states[0].Error.Should().BeOfType<IOException>();
		driver.Disconnects.Should().Be(2);
		driver.Sent.Select(s => s.Slots.Length).Should().HaveCount(3);
	}

	[Fact]
	public void Run_StoppedWhileReconnecting_ClosesWithoutABlackout()
	{
		var driver = new FakeDriver(1);
		driver.FailingSends.Add(0);
		var refresher = Create(driver, [new DmxUniverse()], new FakeWaiter(_time, 0), new DmxInterfaceOptions());

		refresher.Run();

		driver.Sent.Should().BeEmpty();
		refresher.State.Should().Be(DmxConnectionState.Disconnected);
		refresher.FramesSent.Should().Be(0);
		refresher.LastError.Should().BeOfType<IOException>();
	}

	[Fact]
	public void Run_AFailingBlackout_IsRecordedAndTheDeviceStillCloses()
	{
		var driver = new FakeDriver(1);
		driver.FailingSends.Add(1);
		var refresher = Create(driver, [new DmxUniverse()], new FakeWaiter(_time, 0), new DmxInterfaceOptions());

		refresher.Run();

		refresher.LastError.Should().BeOfType<IOException>();
		driver.Sent.Should().ContainSingle();
		driver.IsDisposed.Should().BeTrue();
	}

	[Theory]
	[InlineData(0)]
	[InlineData(1)]
	public void Run_AnUnexpectedException_PropagatesAfterReleasingTheDevice(int buggySend)
	{
		var driver = new FakeDriver(1);
		driver.BuggySends.Add(buggySend);
		var waiter = new FakeWaiter(_time, 0);

		FluentActions.Invoking(Create(driver, [new DmxUniverse()], waiter, new DmxInterfaceOptions()).Run).Should().Throw<InvalidOperationException>();

		driver.IsDisposed.Should().BeTrue();
		waiter.IsDisposed.Should().BeTrue();
	}

	private DmxRefresher Create(FakeDriver driver, DmxUniverse[] universes, FakeWaiter waiter, DmxInterfaceOptions options)
		=> new(driver, universes, options, _time, waiter, _pauses.Add, (state, error) => _states.Add((state, error)));
}

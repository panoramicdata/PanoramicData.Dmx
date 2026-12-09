using PanoramicData.Dmx.Test.Support;
using PanoramicData.Dmx.Timing;

namespace PanoramicData.Dmx.Test.Core;

public class DmxInterfaceTests
{
	private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

	[Fact]
	public void Interface_RefreshesOnItsOwnThreadUntilDisposed()
	{
		var driver = new FakeDriver(2);
		var dmx = Create(driver, new DmxInterfaceOptions { RefreshRate = 44 });
		dmx.Universes[1][3] = 7;

		SpinWait.SpinUntil(() => dmx.FramesSent >= 3, Patience).Should().BeTrue();
		dmx.Dispose();

		dmx.Device.Should().BeSameAs(driver.Device);
		dmx.Universes.Should().HaveCount(2);
		dmx.Universe.Should().BeSameAs(dmx.Universes[0]);
		dmx.State.Should().Be(DmxConnectionState.Disconnected);
		dmx.ReconnectCount.Should().Be(0);
		dmx.LastError.Should().BeNull();
		driver.IsDisposed.Should().BeTrue();
		lock (driver.Sent)
		{
			driver.Sent.Should().Contain(s => s.Universe == 1 && s.Slots[2] == 7);
			driver.Sent[^1].Slots.Should().OnlyContain(b => b == 0, "closing sends the blackout last");
		}
	}

	[Fact]
	public void Blackout_ZeroesEveryUniverse()
	{
		using var dmx = Create(new FakeDriver(2), new DmxInterfaceOptions());
		dmx.Universes[0][1] = 1;
		dmx.Universes[1][1] = 1;

		dmx.Blackout();

		dmx.Universes.Should().OnlyContain(u => u.ToArray().All(b => b == 0));
	}

	[Fact]
	public void StateChanged_IsRaisedAndAThrowingHandlerDoesNotStopTheRefresher()
	{
		var driver = new FakeDriver(1);
		driver.FailingSends.Add(1);
		using var gate = new ManualResetEventSlim();
		driver.SendGate = gate;
		var states = new List<DmxConnectionState>();
		var dmx = Create(driver, new DmxInterfaceOptions { ReconnectDelay = TimeSpan.FromMilliseconds(1) });
		dmx.StateChanged += (_, e) =>
		{
			lock (states)
			{
				states.Add(e.State);
			}

			throw new InvalidOperationException("handler bug");
		};
		gate.Set();

		SpinWait.SpinUntil(() => dmx.ReconnectCount == 1 && dmx.FramesSent >= 2, Patience).Should().BeTrue();
		dmx.Dispose();

		states.Should().Equal(DmxConnectionState.Reconnecting, DmxConnectionState.Connected, DmxConnectionState.Disconnected);
		dmx.LastError.Should().BeOfType<IOException>();
	}

	[Fact]
	public void Dispose_FromAStateChangedHandler_DoesNotDeadlock()
	{
		var driver = new FakeDriver(1);
		driver.FailingSends.Add(0);
		using var gate = new ManualResetEventSlim();
		driver.SendGate = gate;
		var dmx = Create(driver, new DmxInterfaceOptions { ReconnectDelay = TimeSpan.FromMinutes(1) });
		using var disposedFromHandler = new ManualResetEventSlim();
		dmx.StateChanged += (sender, e) =>
		{
			if (e.State == DmxConnectionState.Reconnecting)
			{
				((DmxInterface)sender!).Dispose();
				disposedFromHandler.Set();
			}
		};
		gate.Set();

		disposedFromHandler.Wait(Patience, TestContext.Current.CancellationToken).Should().BeTrue();
		SpinWait.SpinUntil(() => driver.IsDisposed, Patience).Should().BeTrue();
		dmx.Dispose();

		dmx.State.Should().Be(DmxConnectionState.Disconnected);
	}

	[Fact]
	public void Dispose_Twice_IsHarmless()
	{
		var dmx = Create(new FakeDriver(1), new DmxInterfaceOptions());

		dmx.Dispose();
		dmx.Dispose();

		dmx.State.Should().Be(DmxConnectionState.Disconnected);
	}

	private static DmxInterface Create(FakeDriver driver, DmxInterfaceOptions options)
		=> new(driver, options, TimeProvider.System, new StopSignalWaiter(), _ => { });
}

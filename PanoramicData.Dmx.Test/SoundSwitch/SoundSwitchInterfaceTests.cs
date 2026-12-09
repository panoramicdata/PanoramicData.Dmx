using PanoramicData.Dmx.SoundSwitch;
using PanoramicData.Dmx.Test.Support;

namespace PanoramicData.Dmx.Test.SoundSwitch;

public class SoundSwitchInterfaceTests
{
	private readonly FakeUsbBackend _backend = new();
	private readonly FakeTime _time = new();

	[Fact]
	public void Open_ConnectsAndStartsRefreshing()
	{
		_backend.Devices.Add(FakeUsbBackend.Micro);
		var waiter = new FakeWaiter(_time, 1);

		var dmx = SoundSwitchInterface.Open(new SoundSwitchOptions { BlackoutOnClose = false }, _backend, waiter, _time, _ => { });
		SpinWait.SpinUntil(() => waiter.IsDisposed, TimeSpan.FromSeconds(10)).Should().BeTrue();
		dmx.Dispose();

		dmx.Device.SerialNumber.Should().Be("MICRO-B");
		dmx.FramesSent.Should().Be(2);
		var frames = _backend.Handed[0].Writes.Skip(2).Select(w => w.Data).ToList();
		frames.Should().HaveCount(2).And.OnlyContain(f => f.Length == 522 && f.Skip(10).All(b => b == 0), "the first 50 frames after opening a Micro are warm-up zeros");
	}

	[Fact]
	public void Open_WithNoDevice_ThrowsAndCleansUp()
	{
		var waiter = new FakeWaiter(_time, 0);

		FluentActions.Invoking(() => SoundSwitchInterface.Open(new SoundSwitchOptions(), _backend, waiter, _time, _ => { })).Should().Throw<DmxException>();

		waiter.IsDisposed.Should().BeTrue();
	}

	[Fact]
	public void Open_WhenTheDeviceCannotBeOpened_WrapsTheIOException()
	{
		_backend.Devices.Add(FakeUsbBackend.Micro);
		_backend.OpenFailures.Enqueue(new IOException("Access is denied."));
		var waiter = new FakeWaiter(_time, 0);

		FluentActions.Invoking(() => SoundSwitchInterface.Open(new SoundSwitchOptions(), _backend, waiter, _time, _ => { }))
			.Should().Throw<DmxException>().WithMessage("*could not be opened: Access is denied.*")
			.WithInnerException<IOException>();

		waiter.IsDisposed.Should().BeTrue();
	}

	[Fact]
	public void Open_ValidatesTheOptions()
	{
		FluentActions.Invoking(() => SoundSwitchInterface.Open(null!, _backend, new FakeWaiter(_time, 0), _time, _ => { })).Should().Throw<ArgumentNullException>();
		FluentActions.Invoking(() => SoundSwitchInterface.Open(new SoundSwitchOptions { RefreshRate = 0 }, _backend, new FakeWaiter(_time, 0), _time, _ => { })).Should().Throw<ArgumentOutOfRangeException>();
		_backend.Queries.Should().BeEmpty();
	}
}

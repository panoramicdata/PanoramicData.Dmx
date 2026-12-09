using PanoramicData.Dmx.SoundSwitch;
using PanoramicData.Dmx.Test.Support;

namespace PanoramicData.Dmx.Test.SoundSwitch;

public class SoundSwitchDriverTests
{
	private readonly FakeUsbBackend _backend = new();
	private readonly List<TimeSpan> _pauses = [];

	[Fact]
	public void Connect_Micro_PreparesThePipeSendsTheInitPacketsThenSettles()
	{
		_backend.Devices.Add(FakeUsbBackend.Micro);
		using var driver = CreateDriver(new SoundSwitchOptions());

		driver.Connect();

		var transport = _backend.Handed.Should().ContainSingle().Subject;
		transport.Prepared.Should().Equal((0x01, TimeSpan.FromMilliseconds(500)));
		transport.Writes.Select(w => w.Data).Should().SatisfyRespectively(
			p => p.Should().Equal(SoundSwitchProtocol.InitPacketA),
			p => p.Should().Equal(SoundSwitchProtocol.InitPacketB));
		transport.Writes.Should().OnlyContain(w => w.Endpoint == 0x01);
		_pauses.Should().Equal(TimeSpan.FromMilliseconds(200));
		driver.Device.Kind.Should().Be(DmxInterfaceKind.SoundSwitchMicro);
		driver.WarmUpFrames.Should().Be(50);
	}

	[Fact]
	public void Connect_ControlOne_SendsFourInitPacketsWithoutSettling()
	{
		_backend.Devices.Add(FakeUsbBackend.ControlOne);
		using var driver = CreateDriver(new SoundSwitchOptions());

		driver.Connect();

		_backend.Handed[0].Writes.Should().HaveCount(4);
		_backend.Handed[0].Writes[3].Data.Should().Equal(SoundSwitchProtocol.InitPacketC);
		_pauses.Should().BeEmpty();
		driver.WarmUpFrames.Should().Be(2);
	}

	[Theory]
	[InlineData("09021900010200803209040000010000000007050102400000")]
	[InlineData("09021900010100803209040000010000000007050202400000")]
	[InlineData("09021900010100803209040000010000000007050103400000")]
	[InlineData("09021900010100803209040000010000000007050102200000")]
	[InlineData("09021900010100803209040100010000000007050102400000")]
	[InlineData("09021900010100803209040001010000000007050102400000")]
	public void Connect_ADeviceWithAnotherLayout_IsRefusedAndClosed(string descriptor)
	{
		_backend.Devices.Add(FakeUsbBackend.Micro);
		_backend.Transports.Enqueue(new FakeTransport { Descriptor = Convert.FromHexString(descriptor) });
		using var driver = CreateDriver(new SoundSwitchOptions());

		FluentActions.Invoking(driver.Connect).Should().Throw<DmxException>().WithMessage("*SoundSwitch layout*");

		_backend.Handed[0].IsDisposed.Should().BeTrue();
		_backend.Handed[0].Writes.Should().BeEmpty();
	}

	[Fact]
	public void Connect_AShortInitWrite_FailsAndCloses()
	{
		_backend.Devices.Add(FakeUsbBackend.Micro);
		_backend.Transports.Enqueue(new FakeTransport { ShortWriteLength = 3 });
		using var driver = CreateDriver(new SoundSwitchOptions());

		FluentActions.Invoking(driver.Connect).Should().Throw<IOException>().WithMessage("*accepted 3 of 12 bytes*");

		_backend.Handed[0].IsDisposed.Should().BeTrue();
		FluentActions.Invoking(() => driver.Device).Should().Throw<InvalidOperationException>();
	}

	[Fact]
	public void Send_WritesAFrameForTheUniverse()
	{
		_backend.Devices.Add(FakeUsbBackend.ControlOne);
		using var driver = CreateDriver(new SoundSwitchOptions());
		driver.Connect();
		var slots = new byte[512];
		slots[0] = 255;

		driver.Send(1, slots);

		var frame = _backend.Handed[0].Writes[^1].Data;
		frame.Should().HaveCount(522);
		frame[8].Should().Be(1);
		frame[10].Should().Be(255);
	}

	[Fact]
	public void Send_OutsideTheDevicesUniverses_Throws()
	{
		_backend.Devices.Add(FakeUsbBackend.Micro);
		using var driver = CreateDriver(new SoundSwitchOptions());
		driver.Connect();

		FluentActions.Invoking(() => driver.Send(1, new byte[512])).Should().Throw<ArgumentOutOfRangeException>();
		FluentActions.Invoking(() => driver.Send(-1, new byte[512])).Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void Send_BeforeConnectOrAfterDisconnect_Throws()
	{
		_backend.Devices.Add(FakeUsbBackend.Micro);
		using var driver = CreateDriver(new SoundSwitchOptions());

		FluentActions.Invoking(() => driver.Send(0, new byte[512])).Should().Throw<InvalidOperationException>();
		driver.Connect();
		driver.Disconnect();
		FluentActions.Invoking(() => driver.Send(0, new byte[512])).Should().Throw<InvalidOperationException>();
		_backend.Handed[0].IsDisposed.Should().BeTrue();
	}

	[Fact]
	public void Connect_Again_ClosesTheOldTransportAndReturnsToTheSameSerialNumber()
	{
		_backend.Devices.AddRange([FakeUsbBackend.Micro, FakeUsbBackend.Micro with { SerialNumber = "OTHER", Path = "other" }]);
		using var driver = CreateDriver(new SoundSwitchOptions { DevicePath = FakeUsbBackend.Micro.Path });
		driver.Connect();
		_backend.Devices.Reverse();

		driver.Connect();

		_backend.Handed[0].IsDisposed.Should().BeTrue();
		_backend.Opened.Should().Equal(FakeUsbBackend.Micro, FakeUsbBackend.Micro);
	}

	[Fact]
	public void Connect_ADeviceWithNoSerialNumber_KeepsUsingTheOptions()
	{
		var anonymous = FakeUsbBackend.Micro with { SerialNumber = null };
		_backend.Devices.AddRange([anonymous, FakeUsbBackend.ControlOne]);
		using var driver = CreateDriver(new SoundSwitchOptions { DevicePath = anonymous.Path });
		driver.Connect();

		driver.Connect();

		_backend.Opened.Should().Equal(anonymous, anonymous);
	}

	[Fact]
	public void Dispose_ClosesTheTransport()
	{
		_backend.Devices.Add(FakeUsbBackend.Micro);
		var driver = CreateDriver(new SoundSwitchOptions());
		driver.Connect();

		driver.Dispose();

		_backend.Handed[0].IsDisposed.Should().BeTrue();
	}

	private SoundSwitchDriver CreateDriver(SoundSwitchOptions options) => new(_backend, options, _pauses.Add);
}

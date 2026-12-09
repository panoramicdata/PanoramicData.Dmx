using PanoramicData.Dmx.SoundSwitch;
using PanoramicData.Dmx.Test.Support;
using PanoramicData.Dmx.Usb;

namespace PanoramicData.Dmx.Test.SoundSwitch;

public class SoundSwitchDiscoveryTests
{
	private readonly FakeUsbBackend _backend = new();

	[Fact]
	public void Query_AsksForBothMicroIdsAndTheControlOne_WithTheVendorGuidForMicros()
	{
		var query = SoundSwitchDiscovery.Query;

		query.VendorId.Should().Be(0x15E4);
		query.ProductIds.Should().BeEquivalentTo(new ushort[] { 0x0053, 0x005A, 0x0054 });
		query.FallbackInterfaceGuids.Keys.Should().BeEquivalentTo(new ushort[] { 0x0053, 0x005A });
		query.FallbackInterfaceGuids.Values.Should().OnlyContain(g => g == SoundSwitchProtocol.MicroDriverInterfaceGuid);
	}

	[Fact]
	public void Find_DescribesEachKind_MicrosFirst()
	{
		_backend.Devices.AddRange([FakeUsbBackend.ControlOne, FakeUsbBackend.Micro]);

		var devices = SoundSwitchInterface.GetDevices(_backend);

		devices.Should().Equal(
			new DmxDeviceInfo(DmxInterfaceKind.SoundSwitchMicro, "SoundSwitch DMX Micro Interface", 0x15E4, 0x005A, "MICRO-B", FakeUsbBackend.Micro.Path, 1),
			new DmxDeviceInfo(DmxInterfaceKind.SoundSwitchControlOne, "SoundSwitch Control One", 0x15E4, 0x0054, "C1", FakeUsbBackend.ControlOne.Path, 2));
		_backend.Queries.Should().Equal(SoundSwitchDiscovery.Query);
	}

	[Fact]
	public void Find_OrdersMicrosBySerialNumberThenPath()
	{
		_backend.Devices.AddRange([
			FakeUsbBackend.Micro with { SerialNumber = "B", Path = "2" },
			FakeUsbBackend.Micro with { SerialNumber = "B", Path = "1" },
			FakeUsbBackend.Micro with { SerialNumber = "A", Path = "3" }]);

		SoundSwitchInterface.GetDevices(_backend).Select(d => d.DevicePath).Should().Equal("3", "1", "2");
	}

	[Fact]
	public void Select_WithNothingGiven_TakesTheFirst()
	{
		_backend.Devices.AddRange([FakeUsbBackend.Micro, FakeUsbBackend.ControlOne]);

		SoundSwitchDiscovery.Select(SoundSwitchDiscovery.Find(_backend), null, null).Usb.Should().Be(FakeUsbBackend.Micro);
	}

	[Fact]
	public void Select_BySerialNumber_IgnoresCase()
	{
		_backend.Devices.AddRange([FakeUsbBackend.Micro, FakeUsbBackend.ControlOne]);

		SoundSwitchDiscovery.Select(SoundSwitchDiscovery.Find(_backend), "c1", null).Usb.Should().Be(FakeUsbBackend.ControlOne);
	}

	[Fact]
	public void Select_ByPath_IgnoresCase()
	{
		_backend.Devices.AddRange([FakeUsbBackend.Micro, FakeUsbBackend.ControlOne]);

		SoundSwitchDiscovery.Select(SoundSwitchDiscovery.Find(_backend), null, FakeUsbBackend.ControlOne.Path.ToUpperInvariant()).Usb.Should().Be(FakeUsbBackend.ControlOne);
	}

	[Fact]
	public void Select_WithNoMatch_ThrowsNamingWhatWasWanted()
	{
		IReadOnlyList<(DmxDeviceInfo, UsbDeviceIdentity)> none = [];

		FluentActions.Invoking(() => SoundSwitchDiscovery.Select(none, "XYZ", null)).Should().Throw<DmxException>().WithMessage("*serial number 'XYZ'*");
		FluentActions.Invoking(() => SoundSwitchDiscovery.Select(none, null, "p")).Should().Throw<DmxException>().WithMessage("*at 'p'*");
		FluentActions.Invoking(() => SoundSwitchDiscovery.Select(none, null, null)).Should().Throw<DmxException>().WithMessage("No SoundSwitch interface is attached*");
	}
}

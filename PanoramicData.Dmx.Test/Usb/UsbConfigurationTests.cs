using PanoramicData.Dmx.Test.Support;
using PanoramicData.Dmx.Usb;

namespace PanoramicData.Dmx.Test.Usb;

public class UsbConfigurationTests
{
	[Fact]
	public void Parse_TheMicroDescriptor_FindsOneBulkOutEndpoint()
	{
		var configuration = UsbConfiguration.Parse(FakeTransport.SoundSwitchDescriptor);

		configuration.ConfigurationValue.Should().Be(1);
		configuration.Endpoints.Should().ContainSingle().Which.Should().Be(new UsbEndpoint(0, 0, 0x01, 0x02, 64));
		configuration.Endpoints[0].IsBulk.Should().BeTrue();
	}

	[Fact]
	public void Parse_TracksTheInterfaceAndAlternateSettingOfEachEndpoint()
	{
		var raw = Convert.FromHexString(
			"0902000002010080FA"
			+ "09040000010000000007058103080001"
			+ "090401010100000000" + "07050203400000"
			+ "0624000000FF");

		var configuration = UsbConfiguration.Parse(raw);

		configuration.Endpoints.Should().Equal(
			new UsbEndpoint(0, 0, 0x81, 0x03, 8),
			new UsbEndpoint(1, 1, 0x02, 0x03, 64));
		configuration.Endpoints.Should().OnlyContain(e => !e.IsBulk);
	}

	[Theory]
	[InlineData("")]
	[InlineData("0902190001")]
	[InlineData("090419000101008032")]
	public void Parse_RejectsAnythingButAConfigurationDescriptor(string hex)
		=> FluentActions.Invoking(() => UsbConfiguration.Parse(Convert.FromHexString(hex))).Should().Throw<DmxException>();

	[Theory]
	[InlineData("090219000101008032" + "01")]
	[InlineData("090219000101008032" + "0904000001")]
	[InlineData("090219000101008032" + "0000")]
	[InlineData("090219000101008032" + "0204")]
	[InlineData("090219000101008032" + "0305AA")]
	public void Parse_StopsAtATruncatedOrShortDescriptor(string hex)
		=> UsbConfiguration.Parse(Convert.FromHexString(hex)).Endpoints.Should().BeEmpty();
}

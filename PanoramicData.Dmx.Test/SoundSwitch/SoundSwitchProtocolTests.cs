using PanoramicData.Dmx.SoundSwitch;

namespace PanoramicData.Dmx.Test.SoundSwitch;

public class SoundSwitchProtocolTests
{
	[Fact]
	public void InitPacketA_IsTheDocumentedBytes()
		=> SoundSwitchProtocol.InitPacketA.Should().Equal(Convert.FromHexString("735452740200040000000100"));

	[Fact]
	public void InitPacketB_IsTheDocumentedBytes()
		=> SoundSwitchProtocol.InitPacketB.Should().Equal(Convert.FromHexString("73545274020004000100FFFF"));

	[Fact]
	public void InitPacketC_IsTheDocumentedBytes()
		=> SoundSwitchProtocol.InitPacketC.Should().Equal(Convert.FromHexString("735452740200040001000100"));

	[Fact]
	public void InitializationPackets_Micro_SendsAThenB()
		=> SoundSwitchProtocol.InitializationPackets(DmxInterfaceKind.SoundSwitchMicro)
			.Should().SatisfyRespectively(
				p => p.Should().Equal(SoundSwitchProtocol.InitPacketA),
				p => p.Should().Equal(SoundSwitchProtocol.InitPacketB));

	[Fact]
	public void InitializationPackets_ControlOne_SendsABAC()
		=> SoundSwitchProtocol.InitializationPackets(DmxInterfaceKind.SoundSwitchControlOne)
			.Should().SatisfyRespectively(
				p => p.Should().Equal(SoundSwitchProtocol.InitPacketA),
				p => p.Should().Equal(SoundSwitchProtocol.InitPacketB),
				p => p.Should().Equal(SoundSwitchProtocol.InitPacketA),
				p => p.Should().Equal(SoundSwitchProtocol.InitPacketC));

	[Theory]
	[InlineData(0)]
	[InlineData(1)]
	public void WriteFrame_IsTheHeaderThenTheSlots(byte port)
	{
		var slots = Enumerable.Range(0, 512).Select(i => (byte)i).ToArray();
		var frame = new byte[522];

		SoundSwitchProtocol.WriteFrame(frame, port, slots);

		frame[..10].Should().Equal(0x73, 0x54, 0x52, 0x74, 0x01, 0x00, 0x02, 0x02, port, 0x00);
		frame[10..].Should().Equal(slots);
	}

	[Fact]
	public void WriteFrame_RejectsWrongLengths()
	{
		FluentActions.Invoking(() => SoundSwitchProtocol.WriteFrame(new byte[521], 0, new byte[512])).Should().Throw<ArgumentOutOfRangeException>();
		FluentActions.Invoking(() => SoundSwitchProtocol.WriteFrame(new byte[522], 0, new byte[511])).Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void Identifiers_MatchTheDevices()
	{
		SoundSwitchProtocol.VendorId.Should().Be(0x15E4);
		SoundSwitchProtocol.MicroDriverInterfaceGuid.Should().Be(new Guid("D1AC763B-3888-46C8-AB2F-99C060EE0599"));
	}
}

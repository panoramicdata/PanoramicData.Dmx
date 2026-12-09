namespace PanoramicData.Dmx.Test.Core;

public class DmxFixtureProfileTests
{
	public static TheoryData<DmxFixtureProfile, DmxChannelFunction[]> StandardProfiles => new()
	{
		{ DmxFixtureProfile.Dimmer, [DmxChannelFunction.Dimmer] },
		{ DmxFixtureProfile.Rgb, [DmxChannelFunction.Red, DmxChannelFunction.Green, DmxChannelFunction.Blue] },
		{ DmxFixtureProfile.DimmerRgb, [DmxChannelFunction.Dimmer, DmxChannelFunction.Red, DmxChannelFunction.Green, DmxChannelFunction.Blue] },
		{ DmxFixtureProfile.Rgbw, [DmxChannelFunction.Red, DmxChannelFunction.Green, DmxChannelFunction.Blue, DmxChannelFunction.White] },
		{ DmxFixtureProfile.DimmerRgbw, [DmxChannelFunction.Dimmer, DmxChannelFunction.Red, DmxChannelFunction.Green, DmxChannelFunction.Blue, DmxChannelFunction.White] },
	};

	[Theory]
	[MemberData(nameof(StandardProfiles))]
	public void StandardProfiles_HaveTheirLayouts(DmxFixtureProfile profile, DmxChannelFunction[] channels)
	{
		profile.Channels.Should().Equal(channels);
		profile.ChannelCount.Should().Be(channels.Length);
		profile.ToString().Should().Be(profile.Name);
	}

	[Fact]
	public void OffsetOf_FindsTheFirstMatchOrMinusOne()
	{
		var profile = new DmxFixtureProfile("Custom", [DmxChannelFunction.Mode, DmxChannelFunction.Speed, DmxChannelFunction.Mode]);

		profile.OffsetOf(DmxChannelFunction.Mode).Should().Be(0);
		profile.OffsetOf(DmxChannelFunction.Speed).Should().Be(1);
		profile.OffsetOf(DmxChannelFunction.Uv).Should().Be(-1);
	}

	[Fact]
	public void Constructor_CopiesTheChannels()
	{
		var channels = new List<DmxChannelFunction> { DmxChannelFunction.Pan, DmxChannelFunction.Tilt };
		var profile = new DmxFixtureProfile("Moving head", channels);

		channels.Add(DmxChannelFunction.Amber);

		profile.ChannelCount.Should().Be(2);
	}

	[Fact]
	public void Constructor_RejectsBadInput()
	{
		FluentActions.Invoking(() => new DmxFixtureProfile(" ", [DmxChannelFunction.Dimmer])).Should().Throw<ArgumentException>();
		FluentActions.Invoking(() => new DmxFixtureProfile("Empty", [])).Should().Throw<ArgumentException>().Which.ParamName.Should().Be("channels");
		FluentActions.Invoking(() => new DmxFixtureProfile("Null", null!)).Should().Throw<ArgumentNullException>();
		FluentActions.Invoking(() => new DmxFixtureProfile("Huge", Enumerable.Repeat(DmxChannelFunction.Generic, 513))).Should().Throw<ArgumentOutOfRangeException>();
		new DmxFixtureProfile("Full", Enumerable.Repeat(DmxChannelFunction.Generic, 512)).ChannelCount.Should().Be(512);
	}
}

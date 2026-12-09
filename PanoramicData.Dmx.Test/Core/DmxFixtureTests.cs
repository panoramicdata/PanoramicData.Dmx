namespace PanoramicData.Dmx.Test.Core;

public class DmxFixtureTests
{
	private readonly DmxUniverse _universe = new();

	[Fact]
	public void DimmerRgb_AtSeventeen_WritesChannelsSeventeenToTwenty()
	{
		var fixture = new DmxFixture(_universe, 17, DmxFixtureProfile.DimmerRgb);

		fixture.SetDimmer(200);
		fixture.SetColour(10, 20, 30);

		_universe.ToArray()[16..20].Should().Equal(200, 10, 20, 30);
		fixture.Get(DmxChannelFunction.Dimmer).Should().Be(200);
		fixture.Universe.Should().BeSameAs(_universe);
		fixture.Address.Should().Be(17);
		fixture.Profile.Should().BeSameAs(DmxFixtureProfile.DimmerRgb);
	}

	[Fact]
	public void SetColour_WithWhite_WritesFourChannels()
	{
		var fixture = new DmxFixture(_universe, 1, DmxFixtureProfile.Rgbw);

		fixture.SetColour(1, 2, 3, 4);

		_universe.ToArray()[..4].Should().Equal(1, 2, 3, 4);
	}

	[Fact]
	public void MissingChannel_IsNotSupported()
	{
		var fixture = new DmxFixture(_universe, 1, DmxFixtureProfile.Rgb);

		fixture.Has(DmxChannelFunction.Dimmer).Should().BeFalse();
		fixture.Has(DmxChannelFunction.Red).Should().BeTrue();
		FluentActions.Invoking(() => fixture.SetDimmer(1)).Should().Throw<NotSupportedException>().WithMessage("*'RGB' profile has no Dimmer channel*");
		FluentActions.Invoking(() => fixture.SetColour(1, 2, 3, 4)).Should().Throw<NotSupportedException>();
		_universe.ToArray().Should().OnlyContain(b => b == 0);
	}

	[Fact]
	public void SetChannel_IsOneBasedWithinTheFixture()
	{
		var fixture = new DmxFixture(_universe, 100, new DmxFixtureProfile("Two generic", [DmxChannelFunction.Generic, DmxChannelFunction.Generic]));

		fixture.SetChannel(2, 77);

		_universe[101].Should().Be(77);
		FluentActions.Invoking(() => fixture.SetChannel(0, 1)).Should().Throw<ArgumentOutOfRangeException>();
		FluentActions.Invoking(() => fixture.SetChannel(3, 1)).Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void Set_And_ChannelOf_UseTheFirstMatchingChannel()
	{
		var fixture = new DmxFixture(_universe, 5, new DmxFixtureProfile("Strobe twice", [DmxChannelFunction.Strobe, DmxChannelFunction.Strobe]));

		fixture.Set(DmxChannelFunction.Strobe, 3);

		fixture.ChannelOf(DmxChannelFunction.Strobe).Should().Be(5);
		_universe[5].Should().Be(3);
		_universe[6].Should().Be(0);
	}

	[Fact]
	public void Blackout_ZeroesOnlyTheFixturesChannels()
	{
		_universe.SetChannels(1, [9, 9, 9, 9, 9, 9]);
		var fixture = new DmxFixture(_universe, 2, DmxFixtureProfile.DimmerRgb);

		fixture.Blackout();

		_universe.ToArray()[..6].Should().Equal(9, 0, 0, 0, 0, 9);
	}

	[Fact]
	public void Constructor_RejectsAFixtureThatDoesNotFit()
	{
		FluentActions.Invoking(() => new DmxFixture(_universe, 0, DmxFixtureProfile.Rgb)).Should().Throw<ArgumentOutOfRangeException>();
		FluentActions.Invoking(() => new DmxFixture(_universe, 510, DmxFixtureProfile.DimmerRgb)).Should().Throw<ArgumentOutOfRangeException>().WithMessage("*start at channel 509 or lower*");
		FluentActions.Invoking(() => new DmxFixture(null!, 1, DmxFixtureProfile.Rgb)).Should().Throw<ArgumentNullException>();
		FluentActions.Invoking(() => new DmxFixture(_universe, 1, null!)).Should().Throw<ArgumentNullException>();
		new DmxFixture(_universe, 509, DmxFixtureProfile.DimmerRgb).ChannelOf(DmxChannelFunction.Blue).Should().Be(512);
	}
}

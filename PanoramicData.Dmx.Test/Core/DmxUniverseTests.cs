namespace PanoramicData.Dmx.Test.Core;

public class DmxUniverseTests
{
	[Fact]
	public void NewUniverse_IsAllZeroAnd512Long()
	{
		var universe = new DmxUniverse();

		universe.ToArray().Should().HaveCount(512).And.OnlyContain(b => b == 0);
		DmxUniverse.ChannelCount.Should().Be(512);
	}

	[Fact]
	public void Indexer_IsOneBased()
	{
		var universe = new DmxUniverse();

		universe[1] = 10;
		universe[512] = 20;

		universe[1].Should().Be(10);
		universe[512].Should().Be(20);
		universe.ToArray()[0].Should().Be(10);
		universe.ToArray()[511].Should().Be(20);
	}

	[Theory]
	[InlineData(0)]
	[InlineData(513)]
	public void Indexer_OutsideTheUniverse_Throws(int channel)
	{
		var universe = new DmxUniverse();

		FluentActions.Invoking(() => universe[channel]).Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("channel");
		FluentActions.Invoking(() => universe[channel] = 1).Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void SetChannels_WritesConsecutiveChannels()
	{
		var universe = new DmxUniverse();

		universe.SetChannels(510, [1, 2, 3]);

		universe[510].Should().Be(1);
		universe[511].Should().Be(2);
		universe[512].Should().Be(3);
	}

	[Fact]
	public void SetChannels_PastTheEnd_ThrowsAndChangesNothing()
	{
		var universe = new DmxUniverse();

		FluentActions.Invoking(() => universe.SetChannels(511, [1, 2, 3])).Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("values");
		FluentActions.Invoking(() => universe.SetChannels(0, [1])).Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("firstChannel");
		universe.ToArray().Should().OnlyContain(b => b == 0);
	}

	[Fact]
	public void Clear_ZeroesEveryChannel()
	{
		var universe = new DmxUniverse();
		universe.SetChannels(1, [9, 9, 9]);

		universe.Clear();

		universe.ToArray().Should().OnlyContain(b => b == 0);
	}

	[Fact]
	public void ToArray_IsACopy()
	{
		var universe = new DmxUniverse();

		universe.ToArray()[0] = 99;

		universe[1].Should().Be(0);
	}

	[Fact]
	public void Set_WithABadChannel_ChangesNothing()
	{
		var universe = new DmxUniverse();

		FluentActions.Invoking(() => universe.Set([1, 600], [5, 5])).Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("channels");
		universe[1].Should().Be(0);
	}
}

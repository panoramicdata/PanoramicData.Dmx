using PanoramicData.Dmx.SoundSwitch;

namespace PanoramicData.Dmx.Test.Core;

public class OptionsAndModelTests
{
	[Fact]
	public void Defaults_AreFortyHertzWithBackoffAndBlackout()
	{
		var options = new SoundSwitchOptions();

		options.RefreshRate.Should().Be(40);
		options.ReconnectDelay.Should().Be(TimeSpan.FromSeconds(1));
		options.MaxReconnectDelay.Should().Be(TimeSpan.FromSeconds(10));
		options.BlackoutOnClose.Should().BeTrue();
		options.SerialNumber.Should().BeNull();
		options.DevicePath.Should().BeNull();
		DmxInterfaceOptions.MinRefreshRate.Should().Be(1);
		DmxInterfaceOptions.MaxRefreshRate.Should().Be(44);
		FluentActions.Invoking(options.Validate).Should().NotThrow();
	}

	[Theory]
	[InlineData(0.5)]
	[InlineData(45)]
	[InlineData(double.NaN)]
	public void Validate_RejectsARefreshRateOutOfRange(double rate)
		=> FluentActions.Invoking(new DmxInterfaceOptions { RefreshRate = rate }.Validate).Should().Throw<ArgumentOutOfRangeException>().Which.ParamName.Should().Be("RefreshRate");

	[Fact]
	public void Validate_RejectsBadReconnectDelays()
	{
		FluentActions.Invoking(new DmxInterfaceOptions { ReconnectDelay = TimeSpan.Zero }.Validate).Should().Throw<ArgumentOutOfRangeException>();
		FluentActions.Invoking(new DmxInterfaceOptions { MaxReconnectDelay = TimeSpan.FromMilliseconds(500) }.Validate).Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void Validate_RejectsBothSerialNumberAndDevicePath()
		=> FluentActions.Invoking(new SoundSwitchOptions { SerialNumber = "a", DevicePath = "b" }.Validate).Should().Throw<ArgumentException>();

	[Fact]
	public void Validate_ChecksTheBaseOptionsToo()
		=> FluentActions.Invoking(new SoundSwitchOptions { RefreshRate = 100 }.Validate).Should().Throw<ArgumentOutOfRangeException>();

	[Fact]
	public void DmxException_HasTheStandardConstructors()
	{
		var inner = new IOException("inner");

		new DmxException().Message.Should().NotBeNullOrEmpty();
		new DmxException("message").Message.Should().Be("message");
		new DmxException("message", inner).InnerException.Should().BeSameAs(inner);
	}

	[Fact]
	public void StateChangedEventArgs_CarryTheStateAndError()
	{
		var error = new IOException("gone");

		var args = new DmxStateChangedEventArgs(DmxConnectionState.Reconnecting, error);

		args.State.Should().Be(DmxConnectionState.Reconnecting);
		args.Error.Should().BeSameAs(error);
	}
}

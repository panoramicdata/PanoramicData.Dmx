using PanoramicData.Dmx.SoundSwitch;

namespace PanoramicData.Dmx.IntegrationTest;

/// <summary>
/// Sends real DMX. The test rig is two DimmerRgb fixtures at addresses 1 and 17; only channels 1 to 4 and 17 to 20 are
/// driven, at moderate levels, and every test ends dark.
/// </summary>
public class LiveDeviceTests
{
	private static CancellationToken Token => TestContext.Current.CancellationToken;

	[Fact]
	public void GetDevices_FindsTheAttachedInterface()
	{
		var devices = SoundSwitchInterface.GetDevices();

		devices.Should().NotBeEmpty("a SoundSwitch interface must be attached for the live tests");
		devices.Should().OnlyContain(d => d.VendorId == 0x15E4 && d.DevicePath.Length > 0);
		devices.Should().OnlyContain(d => d.UniverseCount == (d.Kind == DmxInterfaceKind.SoundSwitchControlOne ? 2 : 1));
	}

	[Fact]
	public async Task Open_RefreshesAtFortyFramesPerSecond()
	{
		using var dmx = LiveInterface.Open(static _ => { });

		var rate = await LiveInterface.MeasureRateAsync(dmx, TimeSpan.FromSeconds(4), Token);

		TestContext.Current.SendDiagnosticMessage($"Achieved {rate:F2} frames per second on {dmx.Device.ProductName} {dmx.Device.SerialNumber}.");
		rate.Should().BeInRange(38, 42);
		dmx.State.Should().Be(DmxConnectionState.Connected);
		dmx.LastError.Should().BeNull();
	}

	[Fact]
	public async Task Open_AtThirtyFramesPerSecond_HoldsThatRate()
	{
		using var dmx = LiveInterface.Open(static o => o.RefreshRate = 30);

		var rate = await LiveInterface.MeasureRateAsync(dmx, TimeSpan.FromSeconds(3), Token);

		TestContext.Current.SendDiagnosticMessage($"Achieved {rate:F2} frames per second at a requested 30.");
		rate.Should().BeInRange(28.5, 31.5);
	}

	[Fact]
	public async Task Fixtures_DimmerRgbAtOneAndSeventeen_ShowColoursAndFadeThenGoDark()
	{
		var dmx = LiveInterface.Open(static _ => { });
		try
		{
			var first = new DmxFixture(dmx.Universe, 1, DmxFixtureProfile.DimmerRgb);
			var second = new DmxFixture(dmx.Universe, 17, DmxFixtureProfile.DimmerRgb);
			first.SetDimmer(128);
			second.SetDimmer(128);
			first.SetColour(128, 0, 0);
			second.SetColour(0, 0, 128);
			await Task.Delay(TimeSpan.FromSeconds(2), Token);

			first.SetColour(90, 0, 128);
			second.SetColour(128, 40, 0);
			for (var step = 0; step <= 40; step++)
			{
				var level = (byte)(step * 128 / 40);
				first.SetDimmer(level);
				second.SetDimmer((byte)(128 - level));
				await Task.Delay(50, Token);
			}

			dmx.Universe.ToArray()[..4].Should().Equal(128, 90, 0, 128);
			dmx.Universe.ToArray()[16..20].Should().Equal(0, 128, 40, 0);
			dmx.Universe.ToArray()[4..16].Should().OnlyContain(b => b == 0, "channels the rig does not document stay at zero");
			dmx.State.Should().Be(DmxConnectionState.Connected);
			dmx.LastError.Should().BeNull();
		}
		finally
		{
			dmx.Blackout();
			await Task.Delay(200, CancellationToken.None);
			dmx.Dispose();
		}

		dmx.State.Should().Be(DmxConnectionState.Disconnected);
	}

	[Fact]
	public void Open_BySerialNumber_OpensTheSameDevice()
	{
		DmxDeviceInfo device;
		using (var first = LiveInterface.Open(static _ => { }))
		{
			device = first.Device;
		}

		device.SerialNumber.Should().NotBeNullOrEmpty();
		using var second = LiveInterface.Open(o => o.SerialNumber = device.SerialNumber);

		second.Device.Should().Be(device);
	}

	[Fact]
	public void Dispose_ReleasesTheDeviceForTheNextOpen()
	{
		var first = LiveInterface.Open(static _ => { });
		first.Dispose();

		first.State.Should().Be(DmxConnectionState.Disconnected);
		using var second = LiveInterface.Open(static _ => { });
		second.State.Should().Be(DmxConnectionState.Connected);
	}
}

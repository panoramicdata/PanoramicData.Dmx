using PanoramicData.Dmx.Test.Support;
using PanoramicData.Dmx.Usb;
using PanoramicData.Dmx.Usb.Windows;

namespace PanoramicData.Dmx.Test.Usb;

public class WinUsbBackendTests
{
	private const string Serial = "A1B2C3D4E5F6071829304152";
	private const string ZadigGuid = "{AA9568EE-1892-4A28-BA9E-5DFC3282925B}";
	private static readonly Guid VendorGuid = new("D1AC763B-3888-46C8-AB2F-99C060EE0599");
	private static readonly string MicroPath = $@"\\?\usb#vid_15e4&pid_005a#{Serial.ToLowerInvariant()}#{ZadigGuid.ToLowerInvariant()}";

	private static readonly string[] NotAGuid = ["not a guid"];
	private static readonly UsbDeviceQuery Query = new(0x15E4, [0x0053, 0x005A, 0x0054], new Dictionary<ushort, Guid> { [0x005A] = VendorGuid });

	private readonly FakeWindowsApi _api = new();

	[Fact]
	public void Enumerate_AZadigBoundMicro_FindsItThroughItsRegistryGuid()
	{
		_api.Nodes.Add(MicroNode(deviceKey: new[] { ZadigGuid, string.Empty }, parameters: null));
		_api.Paths[new Guid(ZadigGuid)] = [@"\\?\usb#vid_1234&pid_0001#other#{x}", MicroPath];

		var devices = new WinUsbBackend(_api).Enumerate(Query);

		devices.Should().ContainSingle().Which.Should().Be(new UsbDeviceIdentity(0x15E4, 0x005A, Serial, MicroPath, "SoundSwitch DMX Micro Interface"));
		_api.WantedChecks.Should().Contain(ids => ids.Contains(@"USB\VID_15E4&PID_005A&REV_0200"));
	}

	[Fact]
	public void Enumerate_ReadsGuidsFromDeviceParametersWhenTheDeviceKeyHasNone()
	{
		_api.Nodes.Add(MicroNode(deviceKey: null, parameters: ZadigGuid));
		_api.Paths[new Guid(ZadigGuid)] = [MicroPath];

		new WinUsbBackend(_api).Enumerate(Query).Should().ContainSingle();
	}

	[Fact]
	public void Enumerate_WithNoRegisteredGuid_FallsBackToTheVendorDriverGuid()
	{
		var vendorPath = $@"\\?\USB#VID_15E4&PID_005A#{Serial}#{{{VendorGuid}}}";
		_api.Nodes.Add(MicroNode(deviceKey: NotAGuid, parameters: 42));
		_api.Paths[VendorGuid] = [vendorPath];

		new WinUsbBackend(_api).Enumerate(Query).Should().ContainSingle().Which.Path.Should().Be(vendorPath);
	}

	[Fact]
	public void Enumerate_AProductWithNoFallback_IsSkippedWithoutARegisteredGuid()
	{
		_api.Nodes.Add(new WindowsDeviceNode([@"USB\VID_15E4&PID_0054"], @"USB\VID_15E4&PID_0054\C1", null, "USB Composite Device", null, null));

		new WinUsbBackend(_api).Enumerate(Query).Should().BeEmpty();
	}

	[Fact]
	public void Enumerate_SkipsANodeWhosePathIsNotPresent()
	{
		_api.Nodes.Add(MicroNode(deviceKey: ZadigGuid, parameters: null));
		_api.Paths[new Guid(ZadigGuid)] = [@"\\?\usb#vid_15e4&pid_005a#another-serial#{x}"];

		new WinUsbBackend(_api).Enumerate(Query).Should().BeEmpty();
	}

	[Fact]
	public void Enumerate_IgnoresNodesForOtherDevicesAndDuplicatePaths()
	{
		_api.IgnoreFilter = true;
		_api.Nodes.Add(MicroNode(deviceKey: ZadigGuid, parameters: null));
		_api.Nodes.Add(MicroNode(deviceKey: ZadigGuid, parameters: null) with { FriendlyName = null, DeviceDescription = null });
		_api.Nodes.Add(new WindowsDeviceNode([@"USB\VID_15E4&PID_9999", "garbage"], @"USB\VID_15E4&PID_9999\X", null, null, ZadigGuid, null));
		_api.Paths[new Guid(ZadigGuid)] = [MicroPath];

		new WinUsbBackend(_api).Enumerate(Query).Should().ContainSingle().Which.Description.Should().Be("SoundSwitch DMX Micro Interface");
	}

	[Fact]
	public void Enumerate_AnInstanceIdEndingInASeparator_HasNoSerialNumber()
	{
		_api.Nodes.Add(new WindowsDeviceNode([@"USB\VID_15E4&PID_005A"], "USB\\VID_15E4&PID_005A\\", "Friendly", null, ZadigGuid, null));
		_api.Paths[new Guid(ZadigGuid)] = [MicroPath];

		var device = new WinUsbBackend(_api).Enumerate(Query).Should().ContainSingle().Subject;

		device.SerialNumber.Should().BeNull();
		device.Description.Should().Be("Friendly");
	}

	[Fact]
	public void Open_OpensTheDevicePath()
	{
		var transport = new FakeTransport();
		_api.Transport = transport;

		new WinUsbBackend(_api).Open(FakeUsbBackend.Micro).Should().BeSameAs(transport);
		_api.OpenedPaths.Should().Equal(FakeUsbBackend.Micro.Path);
	}

	[Fact]
	public void NullArguments_Throw()
	{
		var backend = new WinUsbBackend(_api);

		FluentActions.Invoking(() => backend.Enumerate(null!)).Should().Throw<ArgumentNullException>();
		FluentActions.Invoking(() => backend.Open(null!)).Should().Throw<ArgumentNullException>();
	}

	[Theory]
	[InlineData(@"USB\VID_15E4&PID_005A&REV_0200", 0x15E4, 0x005A)]
	[InlineData(@"usb\vid_15e4&pid_0054&mi_00", 0x15E4, 0x0054)]
	public void ParseIds_ReadsVendorAndProduct(string hardwareId, int vendorId, int productId)
		=> WinUsbBackend.ParseIds(hardwareId).Should().Be(((ushort)vendorId, (ushort)productId));

	[Fact]
	public void ParseIds_WithoutIds_IsNull()
		=> WinUsbBackend.ParseIds(@"USB\ROOT_HUB30").Should().BeNull();

	[Fact]
	public void RegistryValues_ReadStringsAndMultiStrings()
	{
		RegistryValues.AsStrings(new[] { "a", string.Empty, "b" }).Should().Equal("a", "b");
		RegistryValues.AsStrings("one").Should().Equal("one");
		RegistryValues.AsStrings(string.Empty).Should().BeEmpty();
		RegistryValues.AsStrings(7).Should().BeEmpty();
		RegistryValues.AsStrings(null).Should().BeEmpty();
		RegistryValues.SplitMultiString("first\0second\0\0").Should().Equal("first", "second");
	}

	private static WindowsDeviceNode MicroNode(object? deviceKey, object? parameters)
		=> new([@"USB\VID_15E4&PID_005A&REV_0200", @"USB\VID_15E4&PID_005A"], $@"USB\VID_15E4&PID_005A\{Serial}", null, "SoundSwitch DMX Micro Interface", deviceKey, parameters);

	private sealed class FakeWindowsApi : IWindowsDeviceApi
	{
		public List<WindowsDeviceNode> Nodes { get; } = [];

		public Dictionary<Guid, List<string>> Paths { get; } = [];

		public List<IReadOnlyList<string>> WantedChecks { get; } = [];

		public List<string> OpenedPaths { get; } = [];

		public IUsbTransport Transport { get; set; } = new FakeTransport();

		public bool IgnoreFilter { get; set; }

		public IReadOnlyList<WindowsDeviceNode> FindUsbDevices(Func<IReadOnlyList<string>, bool> isWanted)
		{
			WantedChecks.AddRange(Nodes.Select(n => n.HardwareIds));
			return [.. Nodes.Where(n => isWanted(n.HardwareIds) || IgnoreFilter)];
		}

		public IReadOnlyList<string> GetInterfacePaths(Guid interfaceGuid) => Paths.TryGetValue(interfaceGuid, out var paths) ? paths : [];

		public IUsbTransport Open(string path)
		{
			OpenedPaths.Add(path);
			return Transport;
		}
	}
}

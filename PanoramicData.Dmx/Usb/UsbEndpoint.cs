namespace PanoramicData.Dmx.Usb;

/// <summary>An endpoint described in a configuration descriptor.</summary>
internal sealed record UsbEndpoint(byte InterfaceNumber, byte AlternateSetting, byte Address, byte Attributes, ushort MaxPacketSize)
{
	/// <summary>Whether the endpoint does bulk transfers.</summary>
	public bool IsBulk => (Attributes & 0x3) == 0x2;
}

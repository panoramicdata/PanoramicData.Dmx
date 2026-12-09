namespace PanoramicData.Dmx.Usb;

/// <summary>The parts of a raw USB configuration descriptor that matter for bulk output.</summary>
internal sealed record UsbConfiguration(byte ConfigurationValue, IReadOnlyList<UsbEndpoint> Endpoints)
{
	private const byte ConfigurationType = 0x02;
	private const byte InterfaceType = 0x04;
	private const byte EndpointType = 0x05;

	/// <summary>Reads a configuration descriptor followed by its interface and endpoint descriptors.</summary>
	/// <exception cref="DmxException">The bytes are not a configuration descriptor.</exception>
	public static UsbConfiguration Parse(byte[] raw)
	{
		if (raw.Length < 9 || raw[1] != ConfigurationType)
		{
			throw new DmxException("The device returned a malformed USB configuration descriptor.");
		}

		var endpoints = new List<UsbEndpoint>();
		byte interfaceNumber = 0;
		byte alternate = 0;
		foreach (var descriptor in Descriptors(raw))
		{
			if (descriptor[1] == InterfaceType && descriptor.Length >= 4)
			{
				interfaceNumber = descriptor[2];
				alternate = descriptor[3];
			}
			else if (descriptor[1] == EndpointType && descriptor.Length >= 6)
			{
				endpoints.Add(new UsbEndpoint(interfaceNumber, alternate, descriptor[2], descriptor[3], (ushort)(descriptor[4] | (descriptor[5] << 8))));
			}
		}

		return new UsbConfiguration(raw[5], endpoints);
	}

	private static IEnumerable<byte[]> Descriptors(byte[] raw)
	{
		var offset = 0;
		while (offset + 2 <= raw.Length)
		{
			var length = raw[offset];
			if (length < 2 || offset + length > raw.Length)
			{
				yield break;
			}

			yield return raw[offset..(offset + length)];
			offset += length;
		}
	}
}

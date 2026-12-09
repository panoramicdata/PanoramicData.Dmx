namespace PanoramicData.Dmx.Usb;

/// <summary>One open USB device. Every member throws <see cref="IOException"/> when the platform call fails.</summary>
internal interface IUsbTransport : IDisposable
{
	/// <summary>The raw active configuration descriptor, with its interface and endpoint descriptors.</summary>
	byte[] ReadConfigurationDescriptor();

	/// <summary>Resets a bulk OUT endpoint and sets its transfer timeout.</summary>
	void PrepareBulkOut(byte endpoint, TimeSpan timeout);

	/// <summary>Writes <paramref name="data"/> to a bulk OUT endpoint, returning the number of bytes the device accepted.</summary>
	int Write(byte endpoint, ReadOnlySpan<byte> data);
}

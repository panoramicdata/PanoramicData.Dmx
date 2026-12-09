namespace PanoramicData.Dmx;

/// <summary>A DMX device could not be found, opened or written to.</summary>
public sealed class DmxException : Exception
{
	/// <summary>Creates the exception with no message.</summary>
	public DmxException()
	{
	}

	/// <summary>Creates the exception with a message.</summary>
	public DmxException(string message)
		: base(message)
	{
	}

	/// <summary>Creates the exception with a message and the exception that caused it.</summary>
	public DmxException(string message, Exception innerException)
		: base(message, innerException)
	{
	}
}

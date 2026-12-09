namespace PanoramicData.Dmx;

/// <summary>The new state of a <see cref="DmxInterface"/>, and the error that caused it, if any.</summary>
public sealed class DmxStateChangedEventArgs : EventArgs
{
	/// <summary>Creates the event data.</summary>
	public DmxStateChangedEventArgs(DmxConnectionState state, Exception? error)
	{
		State = state;
		Error = error;
	}

	/// <summary>The state the interface has moved to.</summary>
	public DmxConnectionState State { get; }

	/// <summary>The failure that caused a move to <see cref="DmxConnectionState.Reconnecting"/>, otherwise null.</summary>
	public Exception? Error { get; }
}

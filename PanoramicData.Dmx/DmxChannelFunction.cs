namespace PanoramicData.Dmx;

/// <summary>What one channel of a fixture controls.</summary>
public enum DmxChannelFunction
{
	/// <summary>A channel with no helper of its own; set it with <see cref="DmxFixture.SetChannel"/>.</summary>
	Generic = 0,

	/// <summary>Master intensity.</summary>
	Dimmer = 1,

	/// <summary>Red intensity.</summary>
	Red = 2,

	/// <summary>Green intensity.</summary>
	Green = 3,

	/// <summary>Blue intensity.</summary>
	Blue = 4,

	/// <summary>White intensity.</summary>
	White = 5,

	/// <summary>Amber intensity.</summary>
	Amber = 6,

	/// <summary>Ultraviolet intensity.</summary>
	Uv = 7,

	/// <summary>Strobe rate.</summary>
	Strobe = 8,

	/// <summary>Built-in program or mode selection.</summary>
	Mode = 9,

	/// <summary>Built-in program speed.</summary>
	Speed = 10,

	/// <summary>Pan position.</summary>
	Pan = 11,

	/// <summary>Tilt position.</summary>
	Tilt = 12,
}

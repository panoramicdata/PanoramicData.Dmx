# Third-party notices

PanoramicData.Dmx contains no third-party code. Its SoundSwitch support is an independent implementation of a USB
protocol that was learned from the following project, which is credited here.

## QLC+ SoundSwitch Integration

- Source: https://github.com/jloops412/qlcplus-soundswitch-integration
- Files consulted: `qlcplus/plugins/soundswitch/soundswitchprotocol.h`, `soundswitchprotocol.cpp` and
  `soundswitchdevice.cpp`
- Copyright (c) 2026 QLC+ SoundSwitch Integration contributors
- Licence: Apache License, Version 2.0 (https://www.apache.org/licenses/LICENSE-2.0)

The protocol facts taken from it are: the USB vendor and product IDs, the configuration, interface and bulk OUT endpoint,
the 12-byte initialisation packets for each device, the 522-byte DMX frame layout, the device discovery through
`DeviceInterfaceGUIDs` with the SoundSwitch driver's interface GUID as a fallback, the pipe policies, the warm-up frames
after opening, and the repeated blackout on closing.

## Trademarks

SoundSwitch is a trademark of inMusic Brands, Inc. PanoramicData.Dmx is an independent open-source project by Panoramic
Data Limited. It is not made, endorsed or supported by inMusic Brands or SoundSwitch.

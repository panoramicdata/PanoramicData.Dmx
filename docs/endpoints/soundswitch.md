# SoundSwitch USB packets

Source: the Apache-2.0 [QLC+ SoundSwitch Integration](https://github.com/jloops412/qlcplus-soundswitch-integration)
plug-in (`soundswitchprotocol.h`, `soundswitchprotocol.cpp`, `soundswitchdevice.cpp`); see THIRD_PARTY_NOTICES.md.

Every packet is written to bulk OUT endpoint `0x01` (configuration 1, interface 0, alternate setting 0, 64-byte packets).
The device has no IN endpoint, so it never confirms a packet: only a lit fixture proves one arrived. One row per packet
or sequence the library sends. `Protocol member` is the code that builds or sends it; `Test` is `TestClass.TestMethod`
in PanoramicData.Dmx.Test; `Verified live` says which hardware has received it from this library.

| Packet | Devices | Bytes | Protocol member | Test | Verified live |
|---|---|---|---|---|---|
| Initialisation A | Micro, Control One | `73 54 52 74 02 00 04 00 00 00 01 00` (`sTRt` ...) | `SoundSwitchProtocol.InitPacketA` | `SoundSwitchProtocolTests.InitPacketA_IsTheDocumentedBytes` | Micro 0x005A |
| Initialisation B | Micro, Control One | `73 54 52 74 02 00 04 00 01 00 FF FF` | `SoundSwitchProtocol.InitPacketB` | `SoundSwitchProtocolTests.InitPacketB_IsTheDocumentedBytes` | Micro 0x005A |
| Initialisation C | Control One | `73 54 52 74 02 00 04 00 01 00 01 00` | `SoundSwitchProtocol.InitPacketC` | `SoundSwitchProtocolTests.InitPacketC_IsTheDocumentedBytes` | not yet |
| Micro initialisation sequence | Micro | A, B, then a 200 ms pause | `SoundSwitchProtocol.InitializationPackets`, `SoundSwitchDriver.Connect` | `SoundSwitchProtocolTests.InitializationPackets_Micro_SendsAThenB`, `SoundSwitchDriverTests.Connect_Micro_PreparesThePipeSendsTheInitPacketsThenSettles` | Micro 0x005A |
| Control One initialisation sequence | Control One | A, B, A, C | `SoundSwitchProtocol.InitializationPackets`, `SoundSwitchDriver.Connect` | `SoundSwitchProtocolTests.InitializationPackets_ControlOne_SendsABAC`, `SoundSwitchDriverTests.Connect_ControlOne_SendsFourInitPacketsWithoutSettling` | not yet |
| DMX frame, port 0 | Micro, Control One | `73 54 52 74 01 00 02 02 00 00` then 512 slot values (522 bytes) | `SoundSwitchProtocol.WriteFrame`, `SoundSwitchDriver.Send` | `SoundSwitchProtocolTests.WriteFrame_IsTheHeaderThenTheSlots`, `DmxRefresherTests.Run_SendsEachUniverseOnScheduleThenBlacksOutAndCloses` | Micro 0x005A |
| DMX frame, port 1 | Control One | `73 54 52 74 01 00 02 02 01 00` then 512 slot values | `SoundSwitchProtocol.WriteFrame`, `SoundSwitchDriver.Send` | `SoundSwitchDriverTests.Send_WritesAFrameForTheUniverse` | not yet |
| Warm-up frames | Micro (50), Control One (2) | all-zero DMX frames after every open, before the universes' values | `SoundSwitchDriver.WarmUpFrames`, `DmxRefresher.Run` | `DmxRefresherTests.Run_SendsWarmUpFramesOfZeroFirst`, `SoundSwitchInterfaceTests.Open_ConnectsAndStartsRefreshing` | Micro 0x005A |
| Blackout on close | Micro, Control One | three all-zero DMX frames per port, 25 ms apart | `DmxRefresher.Run` | `DmxRefresherTests.Run_SendsEachUniverseOnScheduleThenBlacksOutAndCloses` | Micro 0x005A |

# Changelog

## Unreleased

## 1.0

Initial release.

- `DmxUniverse`: 512 channels numbered from 1, safe to set from any thread, sent as a consistent snapshot.
- `DmxInterface`: a background refresher (40 frames per second by default, 1 to 44) on a dedicated thread with
  absolute deadlines and, on Windows, a high-resolution timer; reconnect with backoff, pinned to the serial number;
  `State`, `StateChanged`, `FramesSent`, `ReconnectCount` and `LastError`; a blackout on close.
- `DmxFixture` and `DmxFixtureProfile`: dimmer, colour and per-function helpers over a channel layout, with built-in
  `Dimmer`, `Rgb`, `DimmerRgb`, `Rgbw` and `DimmerRgbw` profiles.
- SoundSwitch DMX Micro Interface (`15E4:005A` and `15E4:0053`, one universe) and Control One (`15E4:0054`, two
  universes): discovery by USB vendor and product ID, selection by serial number or device path.
- Windows through WinUSB, with either a Zadig-bound WinUSB driver or SoundSwitch's own driver; Linux and macOS through
  libusb-1.0.
- Verified live: the DMX Micro `15E4:005A` on Windows with Zadig WinUSB. Unit-verified only: `15E4:0053`, the Control
  One, SoundSwitch's own driver, Linux and macOS.

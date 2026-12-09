# PanoramicData.Dmx

[![NuGet](https://img.shields.io/nuget/v/PanoramicData.Dmx.svg)](https://www.nuget.org/packages/PanoramicData.Dmx)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)
[![.NET 11.0](https://img.shields.io/badge/.NET-11.0-512BD4.svg)](https://dotnet.microsoft.com/)
[![CI](https://github.com/panoramicdata/PanoramicData.Dmx/actions/workflows/ci.yml/badge.svg)](https://github.com/panoramicdata/PanoramicData.Dmx/actions/workflows/ci.yml)
[![Codacy Badge](https://app.codacy.com/project/badge/Grade/eb16aebcbba04cdca78b0073f67aeed8)](https://app.codacy.com/gh/panoramicdata/PanoramicData.Dmx/dashboard)
[![Codacy Coverage](https://app.codacy.com/project/badge/Coverage/eb16aebcbba04cdca78b0073f67aeed8)](https://app.codacy.com/gh/panoramicdata/PanoramicData.Dmx/dashboard)

> **Need help with APIs or .NET?** Panoramic Data are experts in APIs and .NET, and we can help with your development. [Contact us](https://www.panoramicdata.com/contact-us) or see our [software services](https://www.panoramicdata.com/services/software).

Vendor-neutral DMX512 lighting output for .NET: a 512-channel universe, a background refresher that keeps sending it to
the hardware (with reconnect, and a blackout when you close), and simple fixture helpers that turn "make this light red"
into channel values. The first supported hardware is the SoundSwitch DMX Micro Interface and the SoundSwitch Control
One, over USB, on Windows, Linux and macOS.

Supports .NET 11.0.

PanoramicData.Dmx is an independent open-source project by Panoramic Data Limited. It is not made, endorsed or supported
by inMusic Brands or SoundSwitch. SoundSwitch is a trademark of inMusic Brands, Inc. The SoundSwitch USB protocol was
learned from the Apache-2.0 [QLC+ SoundSwitch Integration](https://github.com/jloops412/qlcplus-soundswitch-integration)
project; see [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

## Installation

```shell
dotnet add package PanoramicData.Dmx
```

Then set up the USB driver for your platform (see [Driver setup](#driver-setup)).

## Quick start

Two fixtures with a dimmer, red, green, blue layout, at DMX addresses 1 and 17:

```csharp
using PanoramicData.Dmx;
using PanoramicData.Dmx.SoundSwitch;

using var dmx = SoundSwitchInterface.Open();

var left = new DmxFixture(dmx.Universe, 1, DmxFixtureProfile.DimmerRgb);
var right = new DmxFixture(dmx.Universe, 17, DmxFixtureProfile.DimmerRgb);

left.SetColour(255, 0, 0);
right.SetColour(0, 0, 255);

// Cross-fade the two dimmers over about two seconds.
for (var level = 0; level <= 255; level += 5)
{
	left.SetDimmer((byte)level);
	right.SetDimmer((byte)(255 - level));
	await Task.Delay(40);
}
```

Disposing `dmx` sends a blackout and closes the device. Check the fixture is in DMX mode at the right address: a fixture
running its own programs ignores DMX and looks exactly like a broken connection.

## Devices

| Device | USB ID | Universes | Status |
|---|---|---|---|
| SoundSwitch DMX Micro Interface | `15E4:005A` | 1 | Verified live on Windows with a Zadig-bound WinUSB driver |
| SoundSwitch DMX Micro Interface | `15E4:0053` | 1 | Unit-verified only: same protocol, never run against this ID |
| SoundSwitch Control One | `15E4:0054` | 2 | Unit-verified only: never run against hardware |

| Platform and driver | Status |
|---|---|
| Windows, WinUSB bound with Zadig | Verified live |
| Windows, SoundSwitch's own driver | Unit-verified only: discovery and open are written for it, but never run |
| Linux, libusb-1.0 | Unit-verified only: the library loads libusb and enumerates in a container; live verification pending |
| macOS, libusb-1.0 | Unit-verified only: live verification pending |

```csharp
foreach (var device in SoundSwitchInterface.GetDevices())
{
	Console.WriteLine($"{device.ProductName} {device.SerialNumber} ({device.UniverseCount} universes) at {device.DevicePath}");
}

using var chosen = SoundSwitchInterface.Open(new SoundSwitchOptions { SerialNumber = "A1B2C3D4E5F6071829304152" });
```

With neither `SerialNumber` nor `DevicePath` set, the first interface found is opened (Micros first, then by serial
number). `DmxException` is thrown when none matches.

## Driver setup

### Windows

The interface needs a driver that WinUSB can open. Either:

- install SoundSwitch's own driver (it comes with the SoundSwitch software), or
- bind the generic WinUSB driver with [Zadig](https://zadig.akeo.ie/): Options > List All Devices, pick the SoundSwitch
  interface, choose WinUSB, then Replace Driver.

The library finds the device by its USB vendor and product ID, then reads the interface GUID that the bound driver
registered, so it works with either driver and needs no configuration. The Control One has not been tried with Zadig: if
Zadig lists more than one entry for it, bind the one for interface 0 (`MI_00`), which carries DMX.

### Linux

Install libusb-1.0 (`sudo apt install libusb-1.0-0` on Debian and Ubuntu), then give your user access with a udev rule,
for example in `/etc/udev/rules.d/70-soundswitch.rules`, and replug the interface:

```text
SUBSYSTEM=="usb", ATTR{idVendor}=="15e4", ATTR{idProduct}=="0053|0054|005a", TAG+="uaccess"
```

A kernel driver bound to the interface is detached automatically when it is opened.

### macOS

```shell
brew install libusb
```

The library looks for libusb in the default search path and in the Homebrew and MacPorts folders.

## Universes and fixtures

A `DmxUniverse` holds 512 channel values, numbered 1 to 512. Set them from any thread; every refresh sends a consistent
snapshot.

```csharp
dmx.Universe[1] = 255;                          // one channel
dmx.Universe.SetChannels(17, [255, 0, 128, 0]);  // consecutive channels, in the same frame
dmx.Blackout();                                  // every channel of every universe to zero
```

A `DmxFixture` is patched at a start address with a `DmxFixtureProfile`, the list of what each of its channels does
(`Dimmer`, `Red`, `Green`, `Blue`, `White`, `Amber`, `Uv`, `Strobe`, `Mode`, `Speed`, `Pan`, `Tilt` or `Generic`):

```csharp
var wash = new DmxFixture(dmx.Universe, 33, DmxFixtureProfile.Rgbw);
wash.SetColour(255, 120, 0, 40);                 // red, green, blue and white together

var custom = new DmxFixtureProfile("My par", [DmxChannelFunction.Red, DmxChannelFunction.Green, DmxChannelFunction.Blue, DmxChannelFunction.Strobe]);
var par = new DmxFixture(dmx.Universe, 50, custom);
par.Set(DmxChannelFunction.Strobe, 0);
par.SetChannel(1, 255);                          // by position within the fixture
```

A helper for a channel the profile lacks throws `NotSupportedException`. The built-in profiles are `Dimmer`, `Rgb`,
`DimmerRgb`, `Rgbw` and `DimmerRgbw`; they are common layouts, not descriptions of any particular product. Only
`DimmerRgb` has been checked against real fixtures. Read your fixture's manual for its layout and DMX mode.

On a Control One, `dmx.Universes[0]` and `dmx.Universes[1]` are its two outputs.

## Refresh, threading and reconnect

`Open` finds the device, initialises it and starts a background thread that sends every universe at `RefreshRate`
frames per second (default 40, from 1 to 44). The device never confirms a frame, so the thread keeps sending even when
nothing changes. On Windows the thread waits on a high-resolution timer; measured on a Micro, 40, 30 and 44 frames per
second were held to within 0.05. After opening, the thread first sends a few all-zero frames (50 on a Micro, 2 on a
Control One), as the protocol's reference implementation does.

If a write fails (the cable is pulled, say), the thread closes the device, waits `ReconnectDelay` (default 1 second,
doubling up to `MaxReconnectDelay`, default 10 seconds) and opens it again, returning to the same serial number, and
carries on. Watch it with `State` and the `StateChanged` event:

```csharp
dmx.StateChanged += (_, e) => Console.WriteLine($"DMX {e.State}: {e.Error?.Message}");
Console.WriteLine($"{dmx.State}, {dmx.FramesSent} frames, {dmx.ReconnectCount} reconnects, last error: {dmx.LastError?.Message}");
```

`StateChanged` is raised on the refresher thread, so handlers must return quickly. The thread starts inside `Open`, so a change
can happen before you subscribe: read `State` after subscribing. Disposing stops the thread, sends
three all-zero frames to every universe (unless `BlackoutOnClose` is false) and closes the device.

## Errors

- `DmxException`: no matching device is attached, it could not be opened, or it does not have the expected USB layout.
- `ArgumentOutOfRangeException`: a channel outside 1 to 512, a fixture that does not fit, or an option out of range.
- `NotSupportedException`: a fixture helper for a channel its profile lacks.
- `PlatformNotSupportedException`: a platform other than Windows, Linux or macOS.

Failures after opening never throw into your code: they show as `State`, `LastError` and `StateChanged`.

## Commands

[docs/endpoints/soundswitch.md](docs/endpoints/soundswitch.md) lists every packet the library sends to a SoundSwitch
interface, with the code that builds it, its tests, and whether it has been verified on hardware. See
[docs/TESTING.md](docs/TESTING.md) for the unit and live tests.

## Quality

Unit tests cover 100% of lines and branches, with the USB layer behind fakes, so they run anywhere (CI runs them on
Linux). Live tests run against a real interface. The build treats warnings as errors.

## Licence

MIT. See [LICENSE](LICENSE). Third-party credits are in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

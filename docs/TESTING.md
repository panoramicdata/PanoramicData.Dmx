# Testing

## Unit tests

`PanoramicData.Dmx.Test` needs no hardware and runs in CI on every push and pull request:

```shell
dotnet test --project PanoramicData.Dmx.Test/PanoramicData.Dmx.Test.csproj
```

The USB layer sits behind internal interfaces (`IUsbBackend`, `IUsbTransport`, `IWindowsDeviceApi`) with fakes, and
timing behind `TimeProvider` and `IFrameWaiter`, so the tests never load `winusb.dll` or libusb. They pin the exact bytes
of every packet, the device selection rules, the refresh schedule (including skipping ahead after a stall), reconnect
with backoff, and the blackout on close. Only the thin native adapters are excluded from coverage
(`[ExcludeFromCodeCoverage]`); everything else is held at 100% of lines and branches. Skipped tests fail the run
(`failSkips`). `InventoryTests` keeps `docs/endpoints/soundswitch.md` and `SoundSwitchProtocol` in step.

Coverage, as CI collects it:

```shell
dotnet build PanoramicData.Dmx.Test/PanoramicData.Dmx.Test.csproj
./PanoramicData.Dmx.Test/bin/Debug/net11.0/PanoramicData.Dmx.Test --coverage --coverage-settings "$PWD/coverage.config" --coverage-output-format cobertura --coverage-output coverage.cobertura.xml
```

(`--coverage-settings` must be an absolute path.)

## Integration tests

`PanoramicData.Dmx.IntegrationTest` runs against a real SoundSwitch interface attached by USB, with its driver set up as
the README describes:

```powershell
dotnet user-secrets set Dmx:SerialNumber <serial number> --project PanoramicData.Dmx.IntegrationTest
dotnet test --project PanoramicData.Dmx.IntegrationTest/PanoramicData.Dmx.IntegrationTest.csproj
```

- `Dmx:SerialNumber` is optional; without it the first interface found is used. It can also be an environment variable
  (`Dmx__SerialNumber`).
- No interface attached fails the tests with a message saying so; nothing is skipped.
- The tests run one at a time (`parallelizeTestCollections` is false): only one process can hold the device.

What they check: discovery finds the interface; the refresher holds 40 and 30 frames per second; two `DimmerRgb`
fixtures at addresses 1 and 17 show red, green, blue and a fade; reopening by serial number reaches the same device; and
disposing releases it for the next open.

### Safety rules

Lights may be attached and lit while the tests run.

- Drive only channels 1 to 4 and 17 to 20, at moderate levels. Never send full values on any other channel: on an
  unknown fixture it may be a strobe, a motor or a mode select.
- Every test ends with a blackout, and disposing the interface sends one.
- Never send anything to the device other than the initialisation packets and DMX frames in
  [endpoints/soundswitch.md](endpoints/soundswitch.md).

CI does not run the integration tests: they need the hardware.

## Verification status

| Area | Status |
|---|---|
| DMX Micro `15E4:005A`, Windows, Zadig WinUSB | Verified live: all six integration tests, 39.99 Hz at 40, 29.97 at 30, 43.99 at 44 |
| DMX Micro `15E4:0053` | Unit-verified only |
| Control One `15E4:0054` (two universes) | Unit-verified only |
| Windows with SoundSwitch's own driver | Unit-verified only |
| Linux, libusb | Unit tests pass in a Linux container, and libusb loads and enumerates there; never run against a device |
| macOS, libusb | Unit-verified only |

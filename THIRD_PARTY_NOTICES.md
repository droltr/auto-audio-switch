# Third-Party Notices

AutoAudioSwitch is licensed under the GPL-3.0-or-later license (see [LICENSE](LICENSE)).

## Application runtime dependencies

`AutoAudioSwitch.App` and `AutoAudioSwitch.Core` have **zero NuGet runtime dependencies** (verified in [AutoAudioSwitch.App.csproj](src/AutoAudioSwitch.App/AutoAudioSwitch.App.csproj) and [AutoAudioSwitch.Core.csproj](src/AutoAudioSwitch.Core/AutoAudioSwitch.Core.csproj)).

Self-contained release builds bundle the following Microsoft runtime components:

| Component | Version | License | Notes |
| --- | --- | --- | --- |
| .NET Runtime & Windows Desktop (Windows Forms) | .NET 10 (`net10.0-windows`) | MIT License | Bundled in self-contained release builds (`--self-contained true`). |

## Installer tool

| Component | Version | License | Notes |
| --- | --- | --- | --- |
| Inno Setup | 6.3 or newer (per the script header) | Inno Setup License | Used at build time (`ISCC.exe`) to compile `installer/AutoAudioSwitch.iss` into `AutoAudioSwitch-Setup-<version>.exe`. |

## Test-only dependencies

The following packages are used only by the unit test project, which is not part of this repository. They are not shipped with the application. Versions are read from that project file; license names are given as recorded by the author and were not re-checked against the packages:

| Package | Version | License |
| --- | --- | --- |
| `Microsoft.NET.Test.Sdk` | `18.13.0` | MIT License |
| `xunit.v3` | `4.0.4` | Apache-2.0 |
| `xunit.runner.visualstudio` | `4.0.2` | Apache-2.0 |

These packages pull in further test-only packages transitively (for example `Microsoft.Testing.Platform` 2.5.3, as listed in the restore assets); they are not listed individually here.

## Interface layout references

As noted in [CoreAudioInterop.cs](src/AutoAudioSwitch.App/Audio/CoreAudioInterop.cs), the undocumented Windows `IPolicyConfig` COM interface GUIDs and vtable method order were checked by the original author against the following projects (stated in the source comment, not re-checked here) (referenced for interface layout only; no source code is copied):

- **Sunshine** (`https://github.com/LizardByte/Sunshine`)
- **com-policy-config** `0.6.0` (`https://crates.io/crates/com-policy-config`)

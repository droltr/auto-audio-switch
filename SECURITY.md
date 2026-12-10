# Security Policy

## Supported versions

Security fixes are provided only for the latest public release.

| Version | Supported |
| --- | --- |
| Latest release (`0.2.0`) | Yes |
| Older builds | No |

## Reporting a vulnerability

Please do not open a public GitHub issue for security vulnerabilities.

Instead, report vulnerabilities privately on GitHub using **Security > Advisories > Report a vulnerability** in the repository:
`https://github.com/droltr/auto-audio-switch/security/advisories/new`

When submitting a report, please include:

- The application version and Windows version.
- Steps to reproduce the issue or a minimal proof of concept.
- What the impact is (for example, local privilege escalation, arbitrary file overwrite, or installer hijacking).

Do not include personal secrets, tokens, or unrelated private system data in your report.

## Scope

In scope:

- The AutoAudioSwitch application (`AutoAudioSwitch.App` and `AutoAudioSwitch.Core`), including process inspection, settings/log file handling, registry autostart handling, and COM interop.
- The Inno Setup installer script (`installer/AutoAudioSwitch.iss`) and build/release scripts.

Out of scope:

- Windows Core Audio internals or third-party game launchers.
- SmartScreen warnings caused by the absence of a paid code-signing certificate.

[简体中文](README.md) | **English** | [繁體中文](README-ZH_TW.md)

<div align="center">

<img src="PCL.Launcher/Assets/Images/brand-wordmark.svg" alt="PCLCE-65534" width="320" height="56">

# PCLCE-65534

**A personally maintained fork of PCL Community Edition**

![Version](https://img.shields.io/badge/version-65534.11.3.2-2f6fd0?style=for-the-badge)
![.NET](https://img.shields.io/badge/.NET-10-512BD4?style=for-the-badge&logo=dotnet)
![Platform](https://img.shields.io/badge/platform-Windows%20x64-0078D4?style=for-the-badge&logo=windows)

[Historical downloads](https://github.com/CGZN/PCLCE-65534/releases) |
[Changelog](CHANGELOG.md) |
[PCLCE Lite (successor)](https://github.com/CGZN/PCLCE-Lite-Release) |
[Upstream PCL CE](https://github.com/PCL-Community/PCL-CE) |
[PCL original](https://github.com/Meloong-Git/PCL)

</div>

> [!IMPORTANT]
> **This project is archived**: PCLCE-65534 is no longer developed or maintained. The repository is read-only and no longer accepts new issues or pull requests.
> The project has been succeeded by **PCLCE Lite** — visit [CGZN/PCLCE-Lite-Release](https://github.com/CGZN/PCLCE-Lite-Release) for downloads, source code, and issue reporting.
> Existing releases, source code, and history in this repository are kept for reference only.

## What is this

PCLCE-65534 is maintained by **CGZN**. It is a secondary development based on [PCL Community Edition](https://github.com/PCL-Community/PCL-CE), which in turn derives from [Plain Craft Launcher 2](https://github.com/Meloong-Git/PCL).

The goal of this fork is subtraction and hardening: drop the community services and promotional modules this build does not need, fill in security protections missing upstream, and simplify a few screens.

> ⚠️ This is a **third-party personal fork**. It is not published by the PCL authors or the PCL CE team.
> Please report problems to [PCLCE Lite's Issues](https://github.com/CGZN/PCLCE-Lite-Release/issues), **not** to PCL or PCL CE upstream.

> **Archive status**: This project is archived and no longer maintained. The repository is read-only; further development, releases, and issue reporting have moved to [PCLCE Lite](https://github.com/CGZN/PCLCE-Lite-Release). Existing releases, licensing, and credits remain unchanged.

## Versioning

Versions follow `65534.<version>` (for example `65534.11.3.2`). The `65534` prefix is fixed; the rest increments with each change.

This branch split from upstream `dev` at [`5f4dbc2e`](https://github.com/PCL-Community/PCL-CE/commit/5f4dbc2e5dc870929c26f09491a3dafe184c7680) (2026-11-22, #3839, 69 commits after `v2.15.1`); later upstream commits are ported as needed.

> `"upstream": "2.12.1"` in `PCL.Launcher/Resources/metadata.json` keeps its upstream meaning — the original PCL2 version — and is not the PCL CE baseline of this branch.

## Differences from upstream

### Privacy and network access

- Removed telemetry reporting, the region policy module, and the Link / EasyTier multiplayer modules.
- Removed the community notice card on the launch page, the snapshot-build promo banner in Personalization, and the "let's go international" banner plus translation platform entry in Language settings.

The announcement data source and the community DoH server (`doh.pysio.online`) are used normally; no domain-level restrictions are applied.

### Downloads and loaders

- Loader compatibility is advisory only: Forge, NeoForge, OptiFine, etc. can be selected together; notices are merged on the cards, and selections are no longer greyed out, cleared, or rejected by the install pipeline.
- When several main loaders are selected, only one is actually installed (Forge + NeoForge resolves to NeoForge); verify the combination yourself.
- OptiFine builds that require a specific NeoForge version (`RequiredNeoForgeVersion`) are recognised; version lists are sorted accordingly and never hidden.

### Launch security

| Feature | Description |
|---|---|
| Pre-launch security check | Detects instances using vulnerable Log4j2 (< 2.10) or `lwjgl-freetype` (< 3.4) before launch. Notice only, never blocks; "don't show again" is available |
| Legacy Log4j mitigation | Injects `-Dlog4j.configurationFile` for 1.7.2–1.16.5, pointing at Mojang's official patch configs (bundled `client-1.12.xml` / `client-1.7.xml`). Covers the gap where `-Dlog4j2.formatMsgNoLookups` is a no-op on those versions |
| Minecraft2Shell mitigation | Rewrites `lwjgl-freetype` 3.4.3 / 3.4.1 to Mojang's patched branch while assembling the library list; 3.3.3 is not covered, so the pre-launch notice still applies |
| Version JSON `logging` field | Implements the official `logging.client` channel: downloads the config into `assets/log_configs`, verifies SHA1, then injects the argument. Falls back to the bundled config on failure without interrupting launch |
| Argument precedence | User / modpack supplied > debug-level log4j config > version JSON official config > bundled mitigation |

The legacy Log4j fix can be disabled per instance under Instance settings → Advanced ("disable legacy Log4j mitigation"), or globally via `LaunchAdvanceDisableLegacyLog4jFix`.

### Version file maintenance

The Manage card on the instance overview page gains **Verify version files**:

- Walks `inheritsFrom` down to the base vanilla version and compares `libraries`, `assetIndex`, `downloads`, and `logging` against Mojang's manifest;
- Shows the diff as a list and only writes after confirmation, keeping a `.pclbak` backup alongside;
- Preserves loader sections, `inheritsFrom`, and personal edits — only official fields are synced.

This addresses "version JSON never refreshes after installation". For example, after the November 2026 `lwjgl-freetype` fix, old instances stayed on the vulnerable `3.3.3`. Only the version file is updated; native libraries are fetched by the file completion pass on the next launch.

### Other

- The title bar brand is now plain white `PCLCE-65534` text in DengXian; the PCL mark and CE badge are gone.
- The application icon is replaced with this branch's own blue rounded-square mark carrying a single white `PCLCE-65534` wordmark; upstream icons are no longer used (`icon.png` / `icon.ico` / `icon.icns` / `icon-mac.png` / `icon.svg`).
- Fixed preset instance icons not rendering; relative paths in existing configs are normalized to packaged resource URIs.
- The About page shows `PCLCE-65534` and links source code to this repository.
- The Minecraft purchase prompt required by the PCL license is kept: skipped when a Microsoft profile exists, otherwise shown with a "maybe later" option that does not block launch.

## Supported platforms

| Platform | Architecture | Status |
|---|---|---|
| Windows 10 1809 (17763)+ / Windows 11 | x64 | Archived (unmaintained) |
| Windows 10 1809+ / Windows 11 | ARM64 | ⚠️ Untested |
| Linux (glibc desktop distributions) | x64 / ARM64 | ⚠️ Untested |
| macOS 12+ | ARM64 / x64 | ⚠️ Untested |

Framework-dependent builds require the [.NET 10 Runtime](https://get.dot.net/10); Releases also provide a self-contained portable build. Only Windows x64 builds are currently published; Windows 8.1 / 7 and earlier are untested.

## Building

```bash
# Restore
dotnet restore "PCL Community Edition.slnx"

# Build
dotnet build "PCL Community Edition.slnx" -c Beta

# Publish for a single platform (framework-dependent)
dotnet publish PCL.Launcher/PCL.Launcher.csproj \
  -c Beta -r win-x64 -p:Platform=x64 --no-self-contained \
  -o dist/win-x64

# Publish portable build (includes the .NET runtime)
dotnet publish PCL.Launcher/PCL.Launcher.csproj \
  -c Beta -r win-x64 -p:Platform=x64 --self-contained true \
  -o dist/win-x64-portable
```

Then run `scripts/verify-artifact.sh win-x64 dist/<output-dir>` to validate the output.

`Beta` is the release configuration; local `Debug` builds omit the purchase and donation prompts.

> If `dotnet restore` fails with `NU1301` (SSL EOF), a system proxy is usually intercepting `api.nuget.org`:
> `NO_PROXY="api.nuget.org,*.nuget.org,nuget.org" HTTPS_PROXY="" HTTP_PROXY="" ALL_PROXY="" dotnet restore ...`

## Project layout

| Directory | Contents |
|---|---|
| `PCL.Launcher/` | Avalonia UI layer: pages, controls, view models |
| `PCL.Launcher.Core/` | Launch, download, and install logic; security checks live in `Launch/Security` |
| `PCL.Core/` | Infrastructure: configuration, logging, networking, Minecraft models |
| `PCL.Core.UI/`, `PCL.Platform/` | Cross-platform UI abstractions and platform adapters |
| `PCL.Localization/` | Localization resources (`Languages/*.axaml`) |
| `PCL.Core.Test/` | Unit tests |
| `scripts/` | Packaging, publishing, and artifact verification scripts |

## License and compliance

- `PCL.Launcher/`, `PCL.Launcher.Core/`: [PCL custom license](PCL.Launcher.Core/LICENCE)
- Everything else: [Apache License 2.0](LICENSE)

As required by the PCL license, this fork:

1. States clearly that it is an independent third-party work based on PCL, with a name starting with "PCL" plus a third-party suffix;
2. Keeps the original author **龙腾猫跃 (Meloong)** credited on the About page together with the donation link;
3. Publishes its source and continues to follow the original license;
4. Keeps the Minecraft purchase prompt;
5. Keeps blue as the interface's primary hue and offers no donation-unlock-like features.

## Credits

- [龙腾猫跃](https://github.com/Meloong-Git) — author of Plain Craft Launcher
- [PCL Community](https://github.com/PCL-Community) — maintainers of PCL Community Edition
- Every third-party component listed in `PCL.Launcher/Resources/metadata.json`

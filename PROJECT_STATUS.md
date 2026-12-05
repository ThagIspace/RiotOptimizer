# Project status

Last updated: 2026-12-05
Version: 2.5 (development)
Branch: main

## VALORANT graphics synchronization
- The old `sg.*` edits in `[ScalabilityGroups]` did not synchronize the actual graphics options observed in game.
- Account graphics are in `%LOCALAPPDATA%\VALORANT\Saved\Config\<account-id>-ap\Windows\RiotUserSettings.ini`, `[Settings]`; VSync is in the paired `WindowsClient\GameUserSettings.ini`, `[/Script/ShooterGame.ShooterGameUserSettings]`.
- The owner manually changed TextureQuality and DetailQuality from 0 to 2 and observed both change from Low to High in game. This is evidence for those two values only.
- Observed mappings, specific to the tested game version: Material 0 / absent / 1; Texture, Detail and UI 0 / absent / 2; AntiAliasing absent / 1 / 2; AnisotropicFiltering 1 / 8 / 16 (2 and 4 unverified); Bloom 0 / absent. Vignette, ImproveClarity, AdaptiveSharpen and Shadows are absent / True for off / on. DisableDistortion is True / absent for off / on. VSync is False / True.
- Implemented account selection, re-discovery, selective graphics writes, file read-back, per-file backups, supported-key restore and explicit unlock. Legacy backups are preserved. Multithreaded Rendering and Resolution Quality are not edited.
- Missing, duplicate or unsupported values may need user attention; game versions can change these formats. A successful file write is not proof of in-game application.

## Verification and remaining work
- Source review only; no build, automated tests or gameplay verification were requested or performed.
- Windows build and full in-game verification of the implementation and all mappings remain pending.

# Changelog

Notable development changes are recorded here. Earlier history remains available in Git.

## [Unreleased]

### 2026-12-05 — VALORANT account graphics synchronization
- Replaced ineffective `sg.*` editing with account-specific `RiotUserSettings.ini` graphics and paired `GameUserSettings.ini` VSync editing, based on observed mappings documented in PROJECT_STATUS.md.
- The owner confirmed TextureQuality and DetailQuality 0 to 2 changes in game; other mappings and game versions still require verification.
- Added account selection, selective writes, separate backups and selective restore, read-back verification and explicit unlock. VALORANT files are no longer automatically locked; League behavior remains unchanged.
- Windows build and full gameplay verification remain pending; source review only.

### 2026-12-05
- Added project instructions, current status and development changelog.
- Documentation only; no application code changed.

### 2026-12-05 — v2.5 development baseline (efc9ccb)
- Compact UI and dropdown graphics settings introduced in recent updates.
- VALORANT configuration compatibility and saved-value verification improved.
- Resolution Quality editing disabled pending support verification.
- Windows build and in-game verification remain pending.


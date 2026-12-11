## [2.1.10] - 2026-12-12

### Changed
- `packages-list.json`: Perception 0.2.0.

## [2.1.9] - 2026-12-11

### Added
- `packages-list.json`: Perception (`com.fixer33.perception` 0.1.0) in the Tools group.

### Changed
- `packages-list.json`: UI Core 2.0.2, Input Manager 1.2.1, Interaction System 1.1.0, Vision Cone 0.3.1.

## [2.1.8] - 2026-12-02

### Changed
- `packages-list.json`: Core 4.0.2.

## [2.1.7] - 2026-12-02

### Changed
- `packages-list.json`: Test Automation 1.1.0.

## [2.1.6] - 2026-11-30

### Added
- `packages-list.json`: Gameplay Basics (`com.fixer33.gameplay-basics` 1.0.0) and Vision Cone (`com.fixer33.vision-cone` 0.3.0) in the Tools group.

## [2.1.5] - 2026-11-28

### Changed
- `packages-list.json`: Core 3.1.0, Platform Services 1.1.0, UI Core 1.8.0 (depends on Core only again).

## [2.1.4] - 2026-11-28

### Changed
- `packages-list.json`: Build Finish Notifier replaced by Build Tools (`com.fixer33.build-tools`, renamed package); versions bumped for Core 3.0.0, Utilities 1.4.0, Input Manager 1.2.0.

### Added
- Platform Services (`com.fixer33.platform-services`, depends on Core) in the Core group; Interaction System (`com.fixer33.interaction-system`) in the Tools group.

## [2.1.3] - 2026-11-28

### Added
- Input Manager and Test Automation (depends on Input Manager) in the Tools group of `packages-list.json`.

## [2.1.2] - 2026-11-20

### Added
- Redesigned window: dark tokens, group cards, status badges.
- Package state model (not installed, installed, update available) with version comparison.
- Row selection and bulk action bar: Install / Update / Remove selected.
- "Update all" and per-row Update.
- Safe removal: dependency check and confirmation listing dependents.
- Progress view with a summary of operation results.
- Search and All / Installed / Updates filters.
- Optional `Version` field in `packages-list.json` for update detection; list updated with current package versions.
- Editor tests for state resolution and dependency checks.
- Documentation: package description, usage guide, open questions.

### Fixed
- Empty stylesheet caused by unsupported USS selectors.
- Null guard in `PollRequest`.

### Changed
- Editor assembly no longer references the removed GUID dependency (empty `references`).
- README updated.

## [2.1.1] - 2026-04-16

### Added
- Added "TextFx" package

## [2.1.0] - 2026-03-24

### Added
- Added "Unity Utility Library (gitamend)" to the default packages list.
- Added "Modular console" to the default packages list.
- Added "UniTask" to the Core packages list.

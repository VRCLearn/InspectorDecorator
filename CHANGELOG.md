# Changelog

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Versions follow [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.3.0] - 2026-12-28

### Added

- Install EditorIcons through VPM for shared icon resolution. Manual installs can omit it and use Unity icons.

### Changed

- Match icon pack rules against each script's assigned icon before applying overrides. The closest matching type wins. Update icon packs to the `VRCLearn.EditorIconRules` contract.

## [1.2.0] - 2026-12-17

### Changed

- The X shortcut for removing a component is now opt-in, including after an update. It asks for confirmation by default and stays inactive in Play Mode.
- Align bookmark and component terminology and explain how component windows are counted.

### Fixed

- Refresh titles, versions, tabs and shortcut labels when switching editor themes.
- Cancel a bookmark press with Escape even before dragging. Middle-click a bookmark in the overflow list to remove it without affecting its target.
- Undo only the affected bookmarks after closing an additive scene, preserving unrelated entries added later.
- Keep unsaved scene bookmarks in toolbar order and Undo history without writing temporary entries to disk. Saving the scene makes them permanent in place.
- Undo and redo preference changes and resets independently of other edits. Restored preferences are saved to disk.

## [1.1.0] - 2026-12-16

### Added

- Change the shared language and reset InspectorDecorator settings from the Tools menu.

### Changed

- Use UnityDecorator to host the shared preferences page when installed.
- Keep the InspectorDecorator commands in a consistent order near the end of the Tools menu.

## [1.0.0] - 2026-12-16

### Added

- Add selection history and draggable GameObject and asset bookmarks above the native Inspector.
- Alt-click a component header for a temporary inspector, or Alt-drag to pin it at its original size while preserving the grab point.
- Limit the number of Inspector windows per component, with three allowed by default.
- Queue multiple components for a single paste.
- Paste matching values, reset script fields and keep selected Play Mode edits.
- Add folding, isolation, toggle and removal shortcuts with optional animations.
- Customize component headers and use the shared UnityDecorator preferences and language.
- Include VRCIcons through VPM while keeping the editor assembly independent.
- Display component artwork from installed icon packs in native Inspector headers and control it independently in preferences.

[Unreleased]: https://github.com/VRCLearn/InspectorDecorator/compare/1.2.0...HEAD
[1.2.0]: https://github.com/VRCLearn/InspectorDecorator/compare/1.1.0...1.2.0
[1.1.0]: https://github.com/VRCLearn/InspectorDecorator/compare/1.0.0...1.1.0
[1.0.0]: https://github.com/VRCLearn/InspectorDecorator/releases/tag/1.0.0

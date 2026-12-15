# Changelog

## Unreleased

### Changed

- Declare VRCIcons 1.0.0 or later as a VPM dependency. UPM installation remains independent.

- Add a shared UnityDecorator home page in Preferences for language selection, installed versions, settings shortcuts and the VRCLearn GitHub link.
- Store preferences separately from favorites under `UserSettings/UnityDecorator/`.
- Align component shortcuts with HierarchyDecorator: plain click toggles native-enabled components, Alt-click inspects, and Ctrl/Shift/Command clicks remain native.
- Centralize display-default restoration, keep favorites, and return to the General settings tab.
- Keep component foldouts when a fixed GameObject inspector rebuilds its contents.

### Fixed

- Scroll keyboard-selected favorite rows into view while the search field keeps focus.
- Reject invalid favorite drops before accepting them and allow dragging saved references out of the list.
- Keep existing scene favorites checked and removable during Play Mode while rejecting new runtime scene favorites.
- Preserve native enable eligibility, read-only protection, Undo and prefab override recording.
- Refresh close-button language and theme hints and share the language preference with other UnityDecorator tools.


## 0.1.0 — Unreleased

- Add native Inspector header component shortcuts and a GameObject favorite star.
- Add fixed native inspectors that retain their target across selection changes.
- Add project-local object, component and asset favorites with search, ordering and missing-target handling.
- Add personal display settings and opt-in smoke validation.

- Align popup dimensions, pin/drag behavior, icon-only shortcuts, flat favorites rows and General/Visual settings with HierarchyDecorator.
- Add the matching six-option language selector and independent reference artwork GUIDs.

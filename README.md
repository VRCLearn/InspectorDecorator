# InspectorDecorator

<a href="https://github.com/VRCLearn/UnityDecorator"><img src="https://raw.githubusercontent.com/VRCLearn/InspectorDecorator/main/Packages/com.vrclearn.inspectordecorator/Documentation~/UnityDecorator.svg" align="right" width="84" height="60" alt="UnityDecorator"></a>

[![Latest release](https://img.shields.io/github/v/release/VRCLearn/InspectorDecorator?color=ebcb65)](https://github.com/VRCLearn/InspectorDecorator/releases/latest)
![Unity 2022.3 or newer](https://img.shields.io/badge/Unity-2022.3%2B-555555)
[![MIT or Apache-2.0](https://img.shields.io/badge/license-MIT%20OR%20Apache--2.0-555555)](LICENSE.md)
[![Install via VPM](https://img.shields.io/badge/VPM-Install-ebcb65)](https://vrclearn.github.io/InspectorDecorator/)

Enhance the Unity Inspector with bookmarks, component pinning, multi-component editing and Play Mode change retention.

## Features

- Revisit selections and bookmark objects or assets.
- Pin component windows and copy several components in one operation.
- Capture component values during Play Mode and apply them on return to Edit Mode.

## Requirements

Unity **2022.3 or newer**. InspectorDecorator runs only in the Unity Editor. Install one copy per project.

## Installation

### VPM

Open the [VPM repository](https://vrclearn.github.io/InspectorDecorator/), add it to VCC or ALCOMD3, then install **InspectorDecorator**. To add the repository manually, use `https://vrclearn.github.io/InspectorDecorator/index.json`.

VPM also installs [VRCIcons](https://github.com/VRCLearn/VRCIcons) 1.0.0 or later.

### Unity Package Manager

In Package Manager, choose **Add package from git URL** and enter the URL below. Append `#` and a [release tag](https://github.com/VRCLearn/InspectorDecorator/releases) to pin a version.

```text
https://github.com/VRCLearn/InspectorDecorator.git?path=/Packages/com.vrclearn.inspectordecorator
```

For a local checkout, choose **Add package from disk** and select `Packages/com.vrclearn.inspectordecorator/package.json`.

### UnityPackage

Download the `.unitypackage` from the [latest release](https://github.com/VRCLearn/InspectorDecorator/releases/latest) and import it into Unity. The files appear under `Assets/VRCLearn/InspectorDecorator`.

**UPM and UnityPackage** do not install VPM dependencies. This tool works independently of the other Decorator packages and VRCIcons.

## Getting Started

Open **Tools → UnityDecorator → InspectorDecorator → Settings** or select **UnityDecorator → InspectorDecorator** in Preferences.

Alt-click a component header to open its window, then click the pin to keep it open.

## Usage

### Component actions and bookmarks

| Task | Interaction |
| --- | --- |
| Revisit a selection | Use the arrows above the Inspector. Selection history is local to the editor session. |
| Bookmark a GameObject or asset | Drag it onto the bar, or right-click the bar to add the current selection. Drag to reorder. Right-click for **Move to Front** or **Remove Bookmark**. Middle-click to remove. |
| Open or pin a component | Alt-click its title bar to open a temporary window, preferably to the left of the Inspector. It closes when it loses focus. Click the pin to keep it open, or Alt-drag the title bar to pin a window with the same dimensions as the component. The point you grab stays under the pointer. A collapsed component opens expanded at its original width while the Inspector stays collapsed. |
| Copy multiple components | Click the copy icon on each desired header. Click again to remove a component from the clipboard. |
| Add the copied components | Select the destination, then click **Paste Components** below **Add Component**. One Undo reverses the batch. Transform values can only be pasted onto an existing Transform. |
| Paste values | Click the clipboard icon on a matching header. If several copies match, choose one from the menu. Use the × button under Add Component to clear the clipboard. |
| Keep a Play Mode edit | Click Save on an existing component during play. Click again to cancel. Returning to Edit Mode applies the values captured at click time. Save the scene normally to keep the changes on disk. |
| Reset a field | Hover a standard script field in Edit Mode and click its reset icon, or use the context menu. Prefab instances revert the selected override. |
| Locate a script | Hide the Script field in settings and click the script icon on a standard component header. Double-click to open it. |

The clipboard preserves the copied values. When adding components together, references between those components and references to their owner are remapped to the destination. Incompatible additions and missing scene links cancel the batch. Play-only objects and references cannot be kept.

### Keyboard shortcuts

Focus an Inspector. Hover the component header for single-component actions. Text editing and multi-object editing keep their native controls.

| Keys | Action |
| --- | --- |
| Ctrl/Cmd + Shift + E | Collapse all components, or expand all when collapsed |
| Shift + E | Expand the hovered component and collapse the others |
| A | Toggle an enabled component |
| X | Remove the hovered component in Edit Mode. Off by default. Transform and required dependencies are protected. |

Enable **Remove Component** under **Inspector Shortcuts** to use **X**. The confirmation shows the component and GameObject names. **Confirm Before Removing** is on by default. Unity Undo restores the removed component.

## Preferences and Data

The appearance page can hide Help, Presets or the default Script field. Minimal mode shows component actions on hover.

Under **Components**, **Enable Icon Packs** is on by default. Turn it off to show the original Unity icons in Inspector headers and floating windows. This preference is independent of HierarchyDecorator.

Under **Components**, each component can have up to three Inspector windows by default. Change **Windows per Component** or disable **Allow Multiple Windows per Component** to reuse one window. HierarchyDecorator has its own independent limit. Lowering either limit keeps existing windows open.

Preferences and bookmarks are personal to each project.

- `UserSettings/UnityDecorator/InspectorDecorator.Settings.asset` stores preferences.
- `UserSettings/UnityDecorator/InspectorDecorator.Data.asset` stores bookmarks. Bookmarks in an untitled scene stay off disk until the first save, retaining their position. Undo and Redo cover adding, reordering and removing bookmarks.
- Language is shared with other UnityDecorator tools through Unity's EditorPrefs.
- Play Mode saves use Unity SessionState and are consumed when play ends.

Restoring defaults keeps bookmarks and language. Custom component inspectors continue to render their own fields. Header integrations rely on Unity Editor internals and should be checked when upgrading Unity.

## UnityDecorator Suite

| Package | Purpose |
| --- | --- |
| [UnityDecorator](https://github.com/VRCLearn/UnityDecorator) | Suite installation, shared preferences and Scene view MSAA |
| [AnimationDecorator](https://github.com/VRCLearn/AnimationDecorator) | Animator layers, state labels and node colors |
| [HierarchyDecorator](https://github.com/VRCLearn/HierarchyDecorator) | Hierarchy controls, bookmarks and tree guides |
| **[InspectorDecorator](https://github.com/VRCLearn/InspectorDecorator)** | Component tools, bookmarks and Play Mode edits |
| [ProjectDecorator](https://github.com/VRCLearn/ProjectDecorator) | Folder colors, icons and navigation |

[VRCIcons](https://github.com/VRCLearn/VRCIcons) is a companion icon library for VRChat and Modular Avatar.

## License

Choose [MIT](LICENSE-MIT.md) or [Apache-2.0](LICENSE-APACHE.md). See [LICENSE.md](LICENSE.md) for the license declaration and [NOTICE.md](NOTICE.md) for the scope of the grant.

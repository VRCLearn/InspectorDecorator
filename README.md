<p align="center">
  <a href="https://github.com/VRCLearn/UnityDecorator"><img src="Packages/com.vrclearn.inspectordecorator/Documentation~/UnityDecorator.svg" width="84" alt="UnityDecorator"></a>
</p>

<p align="center">
  <strong>English</strong> &nbsp; · &nbsp; <a href="docs/README.ja-JP.md">日本語</a> &nbsp; · &nbsp; <a href="docs/README.ko-KR.md">한국어</a> &nbsp; · &nbsp; <a href="docs/README.zh-CN.md">简体中文</a> &nbsp; · &nbsp; <a href="docs/README.zh-TW.md">繁體中文</a>
</p>

<h1 align="center"><img src="docs/assets/demos/en-US/overview.svg" width="100%" alt="InspectorDecorator · Selection history and bookmarks. Pin, copy and paste components."></h1>

<p align="center">
  <a href="https://vrclearn.github.io/InspectorDecorator/"><img src="docs/assets/buttons/en-US/vpm.svg" alt="Install with VPM"></a>
  <a href="https://github.com/VRCLearn/InspectorDecorator/releases/latest"><img src="docs/assets/buttons/en-US/download.svg" alt="Download .unitypackage"></a>
  <a href="#install-via-git"><img src="docs/assets/buttons/en-US/upm.svg" alt="Install via Git"></a>
</p>

<p align="center">Unity 2022.3+ &nbsp; · &nbsp; Editor only &nbsp; · &nbsp; <a href="#installation">Installation</a> &nbsp; · &nbsp; <a href="#usage">User guide</a></p>

## Features

### Selection history and bookmarks

Use the arrows to revisit selections. Drag objects or assets to the top bar to bookmark them, or **right-click the bar** to add the current selection.

<p align="center"><img src="docs/assets/demos/en-US/bookmarks.svg" alt="Selection history and bookmarks"></p>

### Floating component inspectors

**Alt-click a component header** to open its inspector. Click the pin to keep it open when focus changes. **Alt-drag** the header to open a pinned window directly.

<p align="center"><img src="docs/assets/demos/en-US/pin.svg" alt="Floating component inspectors"></p>

### Multi-component clipboard

Click the **copy icon** on each component you want. Select a destination and use **Paste Components** to add them together. One Undo reverses the batch.

<p align="center"><img src="docs/assets/demos/en-US/clipboard.svg" alt="Multi-component clipboard"></p>

## Installation

Requires **Unity 2022.3 or newer**. Install once per project. The tools run only in the Editor.

### Install via Git

In Package Manager, choose **Add package from git URL** and enter the URL below. Append `#` and a [release tag](https://github.com/VRCLearn/InspectorDecorator/releases) to pin a version.

```text
https://github.com/VRCLearn/InspectorDecorator.git?path=/Packages/com.vrclearn.inspectordecorator
```

For a local checkout, choose **Add package from disk** and select `Packages/com.vrclearn.inspectordecorator/package.json`.

### VPM & UnityPackage

**Using VCC or ALCOMD3?** [Add the VPM repository](https://vrclearn.github.io/InspectorDecorator/), then install **InspectorDecorator** in your project. VPM includes [VRCIcons](https://github.com/VRCLearn/VRCIcons) 1.0.0 or later.

<details>
<summary><strong>Manual VPM repository URL</strong></summary>

Copy this URL into your package manager.

```text
https://vrclearn.github.io/InspectorDecorator/index.json
```

</details>

<details>
<summary><strong>UnityPackage · direct download</strong></summary>

Download the `.unitypackage` from the [latest release](https://github.com/VRCLearn/InspectorDecorator/releases/latest) and import it into Unity. The files appear under `Assets/VRCLearn/InspectorDecorator`.

</details>

**UPM and UnityPackage** do not install VPM dependencies. This tool works independently of the other Decorator packages and VRCIcons.

## Usage

Open **Tools → UnityDecorator → InspectorDecorator → Settings** or select **UnityDecorator → InspectorDecorator** in Preferences.

<details>
<summary><strong>Component actions and bookmarks</strong></summary>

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

</details>

<details>
<summary><strong>Keyboard shortcuts</strong></summary>

Focus an Inspector. Hover the component header for single-component actions. Text editing and multi-object editing keep their native controls.

| Keys | Action |
| --- | --- |
| Ctrl/Cmd + Shift + E | Collapse all components, or expand all when collapsed |
| Shift + E | Expand the hovered component and collapse the others |
| A | Toggle an enabled component |
| X | Remove the hovered component in Edit Mode. Off by default. Transform and required dependencies are protected. |

Enable **Remove Component** under **Inspector Shortcuts** to use **X**. The confirmation shows the component and GameObject names. **Confirm Before Removing** is on by default. Unity Undo restores the removed component.

</details>

<details>
<summary><strong>Preferences and Data</strong></summary>

The appearance page can hide Help, Presets or the default Script field. Minimal mode shows component actions on hover.

Under **Components**, **Enable Icon Packs** is on by default. Turn it off to show the original Unity icons in Inspector headers and floating windows. This preference is independent of HierarchyDecorator.

Under **Components**, each component can have up to three Inspector windows by default. Change **Windows per Component** or disable **Allow Multiple Windows per Component** to reuse one window. HierarchyDecorator has its own independent limit. Lowering either limit keeps existing windows open.

Preferences and bookmarks are personal to each project.

- `UserSettings/UnityDecorator/InspectorDecorator.Settings.asset` stores preferences.
- `UserSettings/UnityDecorator/InspectorDecorator.Data.asset` stores bookmarks. Bookmarks in an untitled scene stay off disk until the first save, retaining their position. Undo and Redo cover adding, reordering and removing bookmarks.
- Language is shared with other UnityDecorator tools through Unity's EditorPrefs.
- Play Mode saves use Unity SessionState and are consumed when play ends.

Restoring defaults keeps bookmarks and language. Custom component inspectors continue to render their own fields. Header integrations rely on Unity Editor internals and should be checked when upgrading Unity.

</details>

## UnityDecorator Suite

[**UnityDecorator**](https://github.com/VRCLearn/UnityDecorator) · [ProjectDecorator](https://github.com/VRCLearn/ProjectDecorator) · [HierarchyDecorator](https://github.com/VRCLearn/HierarchyDecorator) · [AnimationDecorator](https://github.com/VRCLearn/AnimationDecorator) · [VRCIcons](https://github.com/VRCLearn/VRCIcons)

## License

Choose [MIT](LICENSE-MIT.md) or [Apache-2.0](LICENSE-APACHE.md) (`MIT OR Apache-2.0`). See [NOTICE.md](NOTICE.md) for the scope of the grant.

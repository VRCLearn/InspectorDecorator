# InspectorDecorator

An editor-only extension for the Unity Inspector, part of [UnityDecorator](https://github.com/VRCLearn). Requires Unity 2022.3 or later.

## Using the Inspector

| Task | Interaction |
| --- | --- |
| Revisit a selection | Use the arrows above the Inspector. Selection history is local to the editor session. |
| Bookmark a GameObject or asset | Drag it onto the bar, or right-click the bar to add the current selection. Drag to reorder. Right-click an icon to remove it. |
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
| X | Remove a component, respecting Transform and required dependencies |

## Preferences and data

Open **Tools → UnityDecorator → InspectorDecorator → Settings** for navigation, component tools, appearance, animations and shortcuts. The appearance page can hide Help, Presets or the default Script field. Minimal mode shows component actions on hover.

Under **Components**, **Enable Icon Packs** is on by default. Turn it off to show the original Unity icons in Inspector headers and floating windows. This preference is independent of HierarchyDecorator.

Under **Components**, each component can have up to three Inspector windows by default. Change **Windows per Component** or disable **Allow Multiple Windows per Component** to reuse one window. HierarchyDecorator has its own independent limit. Lowering either limit keeps existing windows open.

Preferences and bookmarks are personal to each project.

- `UserSettings/UnityDecorator/InspectorDecorator.Settings.asset` stores preferences.
- `UserSettings/UnityDecorator/InspectorDecorator.Data.asset` stores bookmarks. Bookmarks in an untitled scene remain temporary until the scene is saved.
- Language is shared with other UnityDecorator tools through Unity's EditorPrefs.
- Play Mode saves use Unity SessionState and are consumed when play ends.

Restoring defaults keeps bookmarks and language. Custom component inspectors continue to render their own fields. Header integrations rely on Unity Editor internals and should be checked when upgrading Unity.

## Installation

Add the [VPM repository](https://vrclearn.github.io/InspectorDecorator/) or install the UnityPackage from [Releases](https://github.com/VRCLearn/InspectorDecorator/releases). For a local UPM checkout, use **Add package from disk** in Unity Package Manager and select this repository's `package.json`. VPM installations include VRCIcons 1.0.0 or later. InspectorDecorator also works independently without it. The package adds no runtime assembly.

## License

Choose [MIT](LICENSE-MIT.md) or [Apache-2.0](LICENSE-APACHE.md). See [LICENSE.md](LICENSE.md) and [NOTICE.md](NOTICE.md).

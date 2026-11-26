# InspectorDecorator

Lightweight Unity Inspector shortcuts and personal favorites by VRCLearn, using HierarchyDecorator's compact component-popup and settings style. Unity **2022.3 or newer**; Editor only. Independent of HierarchyDecorator, ProjectDecorator and any game-specific SDK.

## Features

- **Component shortcuts:** the native GameObject Inspector header shows a compact icon for each attached component. Click an icon to inspect that component in a separate window. Right-click it to add or remove a component favorite. Missing scripts are indicated without hiding Unity's own warnings.
- **Compact inspectors:** click a component icon or the Inspect icon in the header, or choose **Tools > InspectorDecorator > Inspect Selection**. The 420 px popup uses the same compact header, body spacing and theme colors as HierarchyDecorator. It keeps its target when selection changes. Click the pin or drag its title to keep it open; click away to close an unpinned popup. Native color, object, gradient and curve pickers can still be used. Open several pinned targets side by side.
- **Favorites:** use the header star for a GameObject, the component icon context menu for a component, or drag objects/assets/components into **Tools > InspectorDecorator > Favorites**. Search by name, type or path; click a flat row to locate it, or use its hover Inspect icon / double-click to inspect it. Use the star to remove it. Right-click for inspection, reordering and removal; clear search before reordering. The plus icon adds the selection, and the list accepts dragged objects.
- **Settings:** **Tools > InspectorDecorator > Settings**, also available in **Preferences > InspectorDecorator**. General and Visual tabs use the same sections, typography and spacing as HierarchyDecorator. Disable header/component shortcuts, hide the favorites button, or change disabled-icon dimming. The language selector supports Auto, English, Japanese, Korean, Traditional Chinese and Simplified Chinese. Restoring display defaults keeps favorites.

Fixed inspectors use Unity's native `InspectorElement`, so IMGUI and UI Toolkit custom inspectors keep their original drawing and serialized editing behavior. The plugin does not install a global `CustomEditor`, replace the native Inspector or add runtime components. Multi-object Inspector editing remains native; extra shortcuts are shown only for a single GameObject.

## Install

In Unity's Package Manager, choose **Add package from git URL**:

```text
https://github.com/VRCLearn/InspectorDecorator.git
```

For source installation, copy the `InspectorDecorator` folder and its `.meta` file into `Assets/VRCLearn/`. Install only one copy per Unity project. The root package manifest also includes an empty VPM dependency map, ready for future VPM distribution; no VPM listing or release archive is published yet.

## Personal data and limitations

Settings and favorites are stored in **`UserSettings/InspectorDecorator.asset`**, outside scenes and imported assets. Keep `UserSettings/` out of version control. Merely adding a favorite does not dirty its scene or prefab.

Favorites use Unity's stable `GlobalObjectId` identity, including GUIDs and local object IDs. **Save scene changes before adding new scene-object or component favorites.** This also ensures newly created objects/components can be found after reopening the project. Existing favorites remain available while editing; removing them never requires saving the scene. Scene favorites cannot be added in Play Mode. Assets can still be favorited in Play Mode.

A favorite in an unloaded scene remains in the list as unavailable; open its scene with Unity's normal scene workflow to resolve it again. The plugin never silently opens or replaces scenes. Deleted targets remain removable. Moving an asset or scene keeps its favorite as long as Unity preserves its `.meta` GUID. Moving a scene object to a different scene changes its identity and requires favoriting it again.

Custom editors still control their own behavior and may rely on being hosted specifically by Unity's Inspector window. Asset import settings that require an `AssetImporterEditor` are outside this first version; fixed asset inspectors show the asset object's own editor. Favorites are one ordered list; pages, groups and animations are outside this first version.

## Validation

`Tests~/Editor/InspectorDecoratorSmokeProbe.cs` is an opt-in integration probe. Copy it into an isolated Unity project's `Assets/Editor`, install this package, **save its empty baseline scene first**, and invoke `InspectorDecoratorValidation.SmokeProbe.Run`. Unity does not allow opening an additive fixture scene while the existing scene is untitled. The probe returns normally when successful and throws on failure. It checks saved-scene/object/component/asset identity, duplicate prevention, reordering, missing/unloaded targets, persistence and fixed-inspector selection independence. It creates test assets only inside that isolated project. It does not exercise interactive mouse input or render custom editors; those need graphical Editor checks.

## License

[MIT](LICENSE.md). Popup, settings and flat-list UI are adapted from [HierarchyDecorator](https://github.com/VRCLearn/HierarchyDecorator), originally created by Damian Slocombe (Wooshii); its copyright notice is retained. Copied artwork has independent asset GUIDs for coexistence. No code or artwork from paid editor extensions is included.

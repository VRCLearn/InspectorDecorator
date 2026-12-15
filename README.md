# InspectorDecorator

Lightweight Unity Inspector shortcuts and personal favorites by VRCLearn, using HierarchyDecorator's compact component-popup and settings style. Unity **2022.3 or newer**; Editor only. Independent of HierarchyDecorator, ProjectDecorator and any game-specific SDK.

## Features

- **Component shortcuts:** the native GameObject Inspector header shows a compact icon for each attached component. A plain click toggles components that expose a native enable checkbox; **Alt-click** opens a separate component inspector. Ctrl, Shift and Command clicks retain their native behavior. The click-to-toggle preference can be disabled. Right-click it to add or remove a component favorite. Missing scripts are indicated without hiding Unity's own warnings.
- **Compact inspectors:** Alt-click a component icon, click the Inspect icon in the header, or choose **Tools > UnityDecorator > InspectorDecorator > Inspect Selection**. The 420 px popup uses the same compact header, body spacing and theme colors as HierarchyDecorator. It keeps its target when selection changes. Click the pin or drag its title to keep it open; GameObject inspectors retain component foldouts when their contents rebuild; click away to close an unpinned popup. Native color, object, gradient and curve pickers can still be used. Open several pinned targets side by side.
- **Favorites:** use the header star for a GameObject, the component icon context menu for a component, or drag objects/assets/components into **Tools > UnityDecorator > InspectorDecorator > Favorites**. Search by name, type or path; click a flat row to locate it, or use its hover Inspect icon, Alt-click or double-click to inspect it. Up/Down navigate the filtered results and scroll the selected row into view; Enter opens its inspector. Drag a row into another Unity field to use its object or component reference. Use the star to remove it. Right-click for inspection, reordering and removal; clear search before reordering. The plus icon adds the selection, and the list accepts dragged objects.
- **Settings:** **Tools > UnityDecorator > InspectorDecorator > Settings**, also available in **UnityDecorator > InspectorDecorator** in the Preferences window. General and Visual tabs use the same sections, typography and spacing as HierarchyDecorator. Disable header/component shortcuts, turn plain-click component toggling on or off, hide the favorites button, or change disabled-icon dimming. Select the **UnityDecorator** parent in Preferences to set the shared language, see installed versions, open a tool’s settings or visit VRCLearn on GitHub. The language selector supports Auto, English, Japanese, Korean, Traditional Chinese and Simplified Chinese. The selection applies to all installed UnityDecorator tools that share the preference. Restoring display defaults returns to General and keeps favorites and the language preference.

Fixed inspectors use Unity's native `InspectorElement`, so IMGUI and UI Toolkit custom inspectors keep their original drawing and serialized editing behavior. The plugin does not install a global `CustomEditor`, replace the native Inspector or add runtime components. Multi-object Inspector editing remains native; extra shortcuts are shown only for a single GameObject.

## Install this development build

The VPM manifest requires VRCIcons 1.0.0 or later. Local installation through Unity Package Manager works without it.

This build is still being adjusted locally. In Unity's Package Manager, choose **Add package from disk** and select this checkout's root `package.json`.

Alternatively, copy the package into `Packages/com.vrclearn.inspectordecorator`, or copy the `InspectorDecorator` folder and its `.meta` file into `Assets/VRCLearn/`. Keep the license and copyright notices with source distributions. Install only one copy per Unity project. No VPM listing or release archive is published yet.

## Personal data and limitations

Display preferences are saved in `UserSettings/UnityDecorator/InspectorDecorator.Settings.asset`. Favorites are saved separately in `UserSettings/UnityDecorator/InspectorDecorator.Data.asset`. Restoring preferences leaves personal data intact. Keep `UserSettings/` out of version control. Merely adding a favorite does not dirty its scene or prefab.

Favorites use Unity's stable `GlobalObjectId` identity, including GUIDs and local object IDs. **Save scene changes before adding new scene-object or component favorites.** This also ensures newly created objects/components can be found after reopening the project. Existing favorites remain available while editing; removing them never requires saving the scene. New scene favorites cannot be added in Play Mode. Existing scene favorites remain checked and can be removed; persistent assets can still be added or removed in Play Mode. Invalid drag targets show a rejected cursor before a drop.

A favorite in an unloaded scene remains in the list as unavailable; open its scene with Unity's normal scene workflow to resolve it again. The plugin never silently opens or replaces scenes. Deleted targets remain removable. Moving an asset or scene keeps its favorite as long as Unity preserves its `.meta` GUID. Moving a scene object to a different scene changes its identity and requires favoriting it again.

Custom editors still control their own behavior and may rely on being hosted specifically by Unity's Inspector window. Asset import settings that require an `AssetImporterEditor` are outside this first version; fixed asset inspectors show the asset object's own editor. Favorites are one ordered list; pages, groups and animations are outside this first version.

## Validation

`Tests~/Editor/InspectorDecoratorSmokeProbe.cs` is an opt-in integration probe. Copy it into an isolated Unity project's `Assets/Editor`, install this package, **save its empty baseline scene first**, and invoke `InspectorDecoratorValidation.SmokeProbe.Run`. Unity does not allow opening an additive fixture scene while the existing scene is untitled. The probe returns normally when successful and throws on failure. It checks saved-scene/object/component/asset identity, duplicate prevention, reordering, missing/unloaded targets, persistence and fixed-inspector selection independence. It creates test assets only inside that isolated project. It does not exercise interactive mouse input or render custom editors; those need graphical Editor checks.

Additional opt-in probes require an isolated, saved-baseline project marked with `ProjectSettings/InspectorDecoratorValidation.enabled`:

- `InspectorDecoratorValidation.HeaderProbe.Run()` drives the real default-header callback and mouse events, including toggle Undo/Redo, modifiers, read-only protection, prefab overrides and fixed-inspector foldouts. It writes `Logs/InspectorDecoratorHeaderProbe/report.json`.
- `InspectorDecoratorValidation.InteractionProbe.Run()` drives the Favorites window's native keyboard, search and drag events. It writes `Logs/InspectorDecoratorInteractionProbe.json`. `RunListOnly()` runs independent list/search/drag checks and explicitly excludes Enter/popup hosting checks in its report. Both graphical probes are asynchronous and leave their Editor open when finished; wait for the report before closing it.
- `InspectorDecoratorValidation.PlayModeProbe.Run()` actually enters and exits Play Mode with domain reload, checks saved-scene versus runtime/asset favorite behavior, restores its original settings and scene setup, writes `Logs/InspectorPlayMode/final.json`, and exits the disposable Editor.

## License

[MIT](LICENSE.md). Base GUI style definitions and the settings header/tab layout include portions adapted from [WooshiiDev/HierarchyDecorator](https://github.com/WooshiiDev/HierarchyDecorator), Copyright (c) 2020 - 2024 Damian Slocombe (Wooshii). Their copyright and permission notices are retained. InspectorDecorator additions are Copyright (c) 2026 VRCLearn. Artwork has independent asset GUIDs for coexistence. No code or artwork from paid editor extensions is included.

# Validation — 2026-11-26

Validated on Windows with Unity 2022.3.22f1 and 6000.0.67f1 in disposable projects, with HierarchyDecorator, ProjectDecorator and InspectorDecorator installed together.

- Both Editor-only assemblies compile against the actual APIs of both Unity versions.
- ProjectDecorator: main assets/folders, GUID move tracking, duplicate prevention, ordering, missing entries, independent color/icon reset, personal settings persistence, and rejection of subasset rows.
- InspectorDecorator: saved scene/object/component/prefab identity, unsaved changes rejection, duplicate prevention, ordering, GUID moves, closed/reopened scenes, missing entries, and a fixed window kept alive during scene unload/reload.
- Native graphical windows: Project list and thumbnail modes, folder palette, both favorites windows, GameObject header shortcuts and fixed component inspector.
- Editor restart preserves favorites. The fixed component inspector keeps its target when the main selection changes; its native serialized editor supports editing, Undo and Redo.
- Screenshots were inspected for both dark and light themes. Palette controls and the footer remain visible; the component Inspect button is not clipped.

The smoke probes are opt-in files under `Tests~/Editor`. Copy them into an isolated project's `Assets/Editor`; save an empty baseline scene before running the InspectorDecorator probe. Their public `Run()` methods throw on failure and return on success. Batch callers should use `-quit`, or call them from a driver that records the result and exits.

Unity 6000.0.67f1 has a separately reproduced native Chinese AudioSource-inspector font-atlas assertion (`kAllowDontSaveObjectsToBePersistent`). A project with none of these plugins reproduces the same assertion in `AudioSourceInspector`/TextCore. Final graphical checks used a Transform/BoxCollider fixture to isolate plugin behavior. No workaround or error suppression was added to the plugins.

Third-party custom inspectors were not individually tested. Fixed inspectors delegate rendering to Unity's native InspectorElement; asset importer settings are outside this version's scope.

## HierarchyDecorator style correction

- Compared the original HierarchyDecorator and both independent plugins in the same native Editor, theme and fixture. The palette uses the reference tile geometry and artwork; settings use the reference typography, tabs and compact section layout. Favorites use flat 18 px rows.
- Unity 2022.3 dark and light graphical checks cover the real GUI entrypoints, component popup, palette, both settings tabs, favorites, native Inspector header, and Project list/thumbnail views. The dark BoxCollider popup PNG is byte-identical to the original reference screenshot.
- Re-ran both native smoke probes on Unity 2022.3.22f1 and 6000.0.67f1 after the correction. Each version passes the Project probe's 39 checks, the Inspector probe and independent-assembly coexistence checks. Color/icon Apply and Undo/Redo restore both in-memory and saved settings.
- Headless execution explicitly reports `inputChecksRun=false`; those input assertions are verified separately inside an actual EditorWindow.OnGUI callback. Ordinary clicks/double-clicks preserve native input, and Alt-click arms the palette.
- Installed both embedded packages into an existing VRChat avatar test project. All 63 distribution files match the source, both editor assemblies are loaded, compilation is complete and Console has no errors. Existing scenes remain clean.

The Unity 6 graphical comparison captures all 16 windows but remains failed because it records two native `kDontSaveInEditor` GUI assertions: one in the unmodified HierarchyDecorator reference settings and one in InspectorDecorator settings. Both raw assertions are retained. The same assertion was also independently reproduced in native TextCore previously, but these two GUI stacks do not establish a font-related cause. This graphical run is not reported as a zero-error pass, and no suppression or workaround was added to product code.

## InspectorDecorator basics — 2026-11-27

- Recompiled the final package against the installed Unity 2022.3.22f1 and 6000.0.67f1 Editor assemblies; both compile successfully.
- The native header probe completed 23 checks in the foreground graphical Unity 2022.3 Editor: component toggles, Undo/Redo, modifier preservation, read-only/no-op protection, Alt inspection, prefab overrides, multi-object behavior and GameObject popup foldout rebuilding.
- Actual Play Mode runs pass 26 checks on each Unity version, including an Enter Play Mode domain reload, existing scene-favorite removal, runtime-object rejection, persistent-asset add/remove, and restoration of the original settings bytes and scene setup.
- Native list checks confirm search filtering, Up/Down navigation and full visibility of the keyboard-selected row in an actual 340 x 180 client area. A background graphical rerun remains incomplete: native popup hosting timed out, and a separate list-only run reached the drag-out stage but did not observe the expected native drag payload. The earlier search-clearing timeout was traced to an incorrectly constructed Backspace event in the test; using Unity's native keyboard-event factory resolves it. These failed reports are retained; they are not counted as complete interaction passes. Drag-out/drop completion is not yet established by those runs. A final diagnostic rerun stopped progressing and was terminated only in the disposable QA project; it produced no new interaction report and is recorded as aborted, not as a pass.
- Native dark/light settings style samples match the current Editor label, bold-label and mini-label colors. Theme-switch testing reloads the scripting domain, so subsequent diagnostics use one theme per Editor process and do not modify global language preferences.
- Synced the embedded package into Test-Avatar after backing up overwritten distribution files; all 33 distribution files match their source SHA-256 values. The target Editor imported the package, completed compilation and reported no Console errors. No scene, avatar asset or project setting was written by the synchronization.

Third-party custom-inspector coverage and the earlier Unity 6 GUI assertion limitation still apply. No commit, push or release was performed for this work.

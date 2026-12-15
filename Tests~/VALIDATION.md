# Editor validation

Use a disposable Unity project with the Physics and UI Toolkit modules. The checks create a scratch scene and prefab, change the selection and modify per-project preferences. Never run the checks in a working project.

1. Copy the package to `Packages/com.vrclearn.inspectordecorator`. Copy `Tests~/Fixtures/InspectorSample.cs` to `Assets` in the disposable project.
2. Copy the C# files from `Tests~/Editor` into the **test copy** of `InspectorDecorator/Editor` so they share the editor assembly. Create the empty file `Library/AllowInspectorTests`.
3. Start Unity with the project path, a separate log file, and `-executeMethod VRCLearn.InspectorDecorator.Editor.InspectorDecoratorChecks.<method>`. Use a new editor process for each method, in the order below.

| Method | Mode | What to check |
| --- | --- | --- |
| `Run` | `-batchmode -nographics -quit` | Copy, reference remapping, rollback, Undo and Redo, prefab defaults, bookmark editing |
| `RunUI` | Interactive editor | Native header buttons, navigation, foldouts, shortcuts, deletion, Alt-click placement on either side and dismissal on focus loss, drag from a collapsed header without expanding the source, off-center Alt-drag with matching component dimensions and live movement before release, Escape cancellation |
| `RunInstantUI` | Interactive editor | Repeat header and keyboard actions with both animations disabled |
| `RunIntegration` | Interactive editor | Field reset, locking, text entry, multi-selection, real button clicks, appearance and preferences |
| `RunPlay` | Interactive editor | Saving, canceling, prefab and scene references, runtime-only objects |
| `RunNoReload` | Interactive editor | Repeat Play Mode checks with domain reload disabled |

The interactive checks close the test editor on completion. Inspect `Library/InspectorDecoratorChecks.log` for the pass markers. Watch the Unity log for compilation errors, exceptions and assertions. Review the Inspector and preference captures in the test project's Library folder.

## Manual coverage

- Drag scene objects and assets onto the navigation bar, reorder bookmarks, remove one and undo. Reopen the project and confirm saved bookmarks resolve.
- Lock one of two Inspectors and switch selections. Confirm component actions always affect the object shown in the originating window.
- Check shortcuts in a text field, on a required component, during multi-selection and after changing settings.
- Open **Tools → UnityDecorator → InspectorDecorator → Settings**. Check all pages and the installed version. Change language on UnityDecorator home and restore it. Reset preferences without changing bookmarks.
- Import the clean package without any test fixtures. Verify the editor assembly has no runtime package dependencies and no errors appear in the Console.

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace InspectorDecoratorValidation
{
    // Opt-in graphical regression probe. Copy into a disposable project's Assets/Editor.
    // Run() schedules native GUI work and returns; poll ReportPath for completion.
    public static class HeaderProbe
    {
        public const string ReportPath = "Logs/InspectorDecoratorHeaderProbe/report.json";
        private const string MarkerPath = "ProjectSettings/InspectorDecoratorValidation.enabled";
        private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy;

        [Serializable]
        private sealed class Report
        {
            public string version;
            public bool graphical;
            public bool passed;
            public string[] checks;
            public string[] errors;
            public string[] diagnostics;
        }

        private sealed class Wait
        {
            internal Func<bool> ready;
            internal string description;
        }

        public sealed class ProbeWindow : EditorWindow
        {
            internal UnityEditor.Editor editor;
            internal Action guiAction;
            internal Rect rowRect;
            internal Rect headerTail;
            internal int repaints;
            internal int inputVersion;
            internal bool mouseDownConsumed;

            internal void SetTargets(params Object[] targets)
            {
                if (editor != null) DestroyImmediate(editor);
                editor = UnityEditor.Editor.CreateEditor(targets);
                rowRect = default;
                Repaint();
            }

            private void OnGUI()
            {
                if (editor == null || editor.target == null) return;
                Event evt = Event.current;
                bool mouseDown = evt.type == EventType.MouseDown;
                try
                {
                    // Use Unity's real DrawHeader pipeline; this invokes the installed plugin.
                    editor.DrawHeader();
                    if (evt.type == EventType.Repaint)
                    {
                        headerTail = GUILayoutUtility.GetLastRect();
                        repaints++;
                    }
                    if (mouseDown)
                    {
                        mouseDownConsumed = evt.type == EventType.Used;
                        inputVersion++;
                    }
                    Action action = guiAction;
                    guiAction = null;
                    action?.Invoke();
                }
                catch (ExitGUIException) { throw; }
                catch (Exception error) { pendingFailure = error; }
            }

            private void OnDisable()
            {
                if (editor != null) DestroyImmediate(editor);
                editor = null;
            }
        }

        private static readonly List<string> Checks = new List<string>();
        private static readonly List<string> Errors = new List<string>();
        private static readonly List<string> Diagnostics = new List<string>();
        private static string lastPopupState;
        private static double nextDiagnostic;
#if UNITY_EDITOR_WIN
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
        private static extern bool IsWindowVisible(IntPtr window);
#endif
        private static Type settingsType;
        private static Type popupType;
        private static Object settings;
        private static string settingsJson;
        private static Object originalSelection;
        private static Scene originalActive;
        private static Scene fixtureScene;
        private static string folder;
        private static string scenePath;
        private static GameObject owner;
        private static GameObject other;
        private static BoxCollider collider;
        private static ProbeWindow window;
        private static EditorWindow popup;
        private static IEnumerator<Wait> sequence;
        private static Wait currentWait;
        private static double deadline;
        private static Exception pendingFailure;
        private static bool running;

        public static void Run()
        {
            if (!File.Exists(MarkerPath)) throw new InvalidOperationException("A disposable project with " + MarkerPath + " is required.");
            if (Application.isBatchMode || SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                throw new InvalidOperationException("HeaderProbe requires a graphical Editor, native EditorWindow events and no -batchmode/-nographics.");
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Run HeaderProbe in Edit Mode.");
            if (running) throw new InvalidOperationException("HeaderProbe is already running.");
            if (string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
                throw new InvalidOperationException("Save an empty baseline scene in the disposable project before running HeaderProbe.");

            Checks.Clear();
            Errors.Clear();
            Diagnostics.Clear();
            lastPopupState = null;
            nextDiagnostic = 0;
            pendingFailure = null;
            running = true;
            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
            if (File.Exists(ReportPath)) File.Delete(ReportPath);
            Application.logMessageReceived += OnLog;
            try
            {
                Assembly assembly = AppDomain.CurrentDomain.GetAssemblies().Single(item => item.GetName().Name == "VRCLearn.InspectorDecorator.Editor");
                settingsType = assembly.GetType("InspectorDecorator.Editor.InspectorDecoratorSettings", true);
                popupType = assembly.GetType("InspectorDecorator.Editor.FocusedInspectorWindow", true);
                RuntimeHelpers.RunClassConstructor(assembly.GetType("InspectorDecorator.Editor.InspectorDecoratorHeader", true).TypeHandle);
                settings = (Object)settingsType.GetProperty("instance", Any).GetValue(null);
                settingsJson = EditorJsonUtility.ToJson(settings);
                originalSelection = Selection.activeObject;
                originalActive = SceneManager.GetActiveScene();
                SetSetting("showHeader", true);
                SetSetting("showComponentShortcuts", true);
                SetSetting("showFavoritesButton", true);
                SetSetting("clickToToggleComponent", true);

                folder = "Assets/InspectorHeaderProbe-" + Guid.NewGuid().ToString("N");
                AssetDatabase.CreateFolder("Assets", folder.Substring("Assets/".Length));
                scenePath = folder + "/Header.unity";
                fixtureScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(fixtureScene);
                owner = new GameObject("Header Probe");
                collider = owner.AddComponent<BoxCollider>();
                other = new GameObject("Other Header Target");
                other.AddComponent<BoxCollider>();
                EditorSceneManager.SaveScene(fixtureScene, scenePath);
                window = ScriptableObject.CreateInstance<ProbeWindow>();
                window.titleContent = new GUIContent("Inspector Header Probe");
                window.ShowUtility();
                window.position = new Rect(160, 100, 420, 250);
                window.SetTargets(owner);
                // Subscribe after plugin initialization. Observe its actual final GUILayout row.
                UnityEditor.Editor.finishedDefaultHeaderGUI += ObserveHeader;
                sequence = RunSequence();
                currentWait = null;
                EditorApplication.update += Tick;
            }
            catch (Exception error) { Finish(error); }
        }

        private static void ObserveHeader(UnityEditor.Editor editor)
        {
            if (window == null || editor != window.editor || editor.targets.Length != 1 || !GetSetting("showHeader")) return;
            if (Event.current.type == EventType.Repaint) window.rowRect = GUILayoutUtility.GetLastRect();
        }

        private static void Tick()
        {
            if (!running) return;
            try
            {
                if (pendingFailure != null) throw pendingFailure;
                if (currentWait != null)
                {
                    if (!currentWait.ready())
                    {
                        if (currentWait.description.IndexOf("inspector", StringComparison.OrdinalIgnoreCase) >= 0)
                            ObservePopupState(currentWait.description);
                        if (EditorApplication.timeSinceStartup > deadline)
                            throw new TimeoutException(currentWait.description + " " + lastPopupState);
                        if (window != null) window.Repaint();
                        if (popup != null) popup.Repaint();
                        return;
                    }
                    currentWait = null;
                }
                if (!sequence.MoveNext()) { Finish(null); return; }
                currentWait = sequence.Current;
                deadline = EditorApplication.timeSinceStartup + 12;
            }
            catch (Exception error) { Finish(error); }
        }

        private static Wait Render()
        {
            int previous = window.repaints;
            window.Repaint();
            return new Wait { ready = () => window != null && window.repaints > previous, description = "Native header repaint did not arrive." };
        }

        private static IEnumerator<Wait> RunSequence()
        {
            yield return Render();
            Check(window.rowRect.height > 0 && window.rowRect.height <= 24f && window.rowRect.width > 80f, "Observed the plugin's compact row through real Editor.DrawHeader.");

            bool consumed = ClickComponent(1, EventModifiers.None);
            Undo.FlushUndoRecordObjects();
            Check(consumed && !collider.enabled, "Plain Collider click is consumed and disables the native component.");
            Undo.PerformUndo();
            Check(collider.enabled, "Header Collider toggle supports Undo.");
            Undo.PerformRedo();
            Check(!collider.enabled, "Header Collider toggle supports Redo.");
            Undo.PerformUndo();
            EditorSceneManager.SaveScene(fixtureScene);
            yield return Render();

            foreach (EventModifiers modifier in new[] { EventModifiers.Control, EventModifiers.Shift, EventModifiers.Command })
            {
                consumed = ClickComponent(1, modifier);
                Check(!consumed && collider.enabled, modifier + " click stays unconsumed and does not toggle the Collider.");
            }
            int existingPopups = OwnedPopups().Count();
            consumed = ClickComponent(0, EventModifiers.None);
            Check(!consumed && OwnedPopups().Count() == existingPopups, "Transform plain click stays native and does not open an inspector.");

            SetSetting("clickToToggleComponent", false);
            yield return Render();
            consumed = ClickComponent(1, EventModifiers.None);
            Check(!consumed && collider.enabled, "Disabling Click To Toggle leaves a normal component click unconsumed.");
            SetSetting("clickToToggleComponent", true);
            collider.hideFlags = HideFlags.NotEditable;
            EditorSceneManager.SaveScene(fixtureScene);
            yield return Render();
            consumed = ClickComponent(1, EventModifiers.None);
            Check(!consumed && collider.enabled && !fixtureScene.isDirty, "A read-only component ignores header toggles and keeps the scene clean.");
            SetEnabled(collider, false);
            Check(collider.enabled && !fixtureScene.isDirty, "The shared enable editor protects read-only targets.");
            collider.hideFlags = HideFlags.None;
            EditorSceneManager.SaveScene(fixtureScene);

            Undo.FlushUndoRecordObjects();
            string undoBefore = UndoSnapshot();
            SetEnabled(collider, true);
            Undo.FlushUndoRecordObjects();
            Check(collider.enabled && !fixtureScene.isDirty && UndoSnapshot() == undoBefore, "Setting the same enable state leaves native Undo history and scene dirtiness unchanged.");
            Check((int)CallStatic(popupType, "GetTargetEnabledState", owner.transform) == -1, "Transform has no native enable checkbox.");
            SetEnabled(owner.transform, false);
            Check(!fixtureScene.isDirty, "A component with no native enable checkbox is not written.");

            yield return Render();
            consumed = ClickComponent(1, EventModifiers.Alt);
            Check(consumed && collider.enabled && !fixtureScene.isDirty, "Alt click requests inspection without toggling or dirtying its component.");
            ObservePopupState("Immediately after actual Alt mouse-down/up");
            yield return new Wait { ready = () => OwnedPopups().Any(HasHost), description = "Alt-click inspector did not get a native window host." };
            popup = OwnedPopups().First(HasHost);
            CallInstance(popup, "SetPinned", true);
            Check((Object)popupType.GetProperty("InspectedObject", Any).GetValue(popup) == collider, "The native popup inspects the Alt-clicked component.");
            ClosePopup();

            window.SetTargets(owner, other);
            SetSetting("showHeader", false);
            yield return Render();
            float nativeMultiHeight = window.headerTail.height;
            SetSetting("showHeader", true);
            yield return Render();
            Check(Mathf.Approximately(window.headerTail.height, nativeMultiHeight), "Multi-object DrawHeader gains no extension row.");

            string prefabPath = folder + "/Header.prefab";
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(owner, prefabPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, fixtureScene);
            BoxCollider instanceCollider = instance.GetComponent<BoxCollider>();
            EditorSceneManager.SaveScene(fixtureScene);
            window.SetTargets(instance);
            yield return Render();
            consumed = ClickComponent(1, EventModifiers.None);
            Undo.FlushUndoRecordObjects();
            Check(consumed && !instanceCollider.enabled, "A prefab instance uses the same native header toggle.");
            PropertyModification[] modifications = PrefabUtility.GetPropertyModifications(instance);
            Check(modifications != null && modifications.Any(item => item.propertyPath == "m_Enabled" && item.value == "0"), "The prefab component enable change is recorded as an override.");
            Undo.PerformUndo();
            Check(instanceCollider.enabled, "Prefab enable override supports Undo.");
            Undo.PerformRedo();
            Check(!instanceCollider.enabled, "Prefab enable override supports Redo.");
            Undo.PerformUndo();
            Undo.ClearUndo(instanceCollider);
            Undo.ClearUndo(instance);
            Object.DestroyImmediate(instance);
            EditorSceneManager.SaveScene(fixtureScene);

            window.SetTargets(owner);
            yield return Render();
            window.guiAction = () => popup = (EditorWindow)CallStatic(popupType, "Open", owner);
            yield return new Wait { ready = () => popup != null && HasHost(popup), description = "GameObject inspector did not open from a real OnGUI action." };
            CallInstance(popup, "SetPinned", true);
            yield return new Wait { ready = FoldoutReady, description = "The native component titlebar was not laid out." };
            var fields = (VisualElement)popupType.GetField("fields", Any).GetValue(popup);
            VisualElement titlebar = fields.ElementAt(0);
            Rect bar = titlebar.worldBound;
            Vector2 point = new Vector2(bar.x + 8f, bar.center.y) - popup.rootVisualElement.worldBound.position;
            SendClick(popup, point, EventModifiers.None);
            Check(((VisualElement)fields.ElementAt(1)).style.display.value == DisplayStyle.None, "A real native titlebar click collapses the component inspector.");
            CallInstance(popup, "RebuildFields");
            fields = (VisualElement)popupType.GetField("fields", Any).GetValue(popup);
            Check(((VisualElement)fields.ElementAt(1)).style.display.value == DisplayStyle.None, "Rebuilding the GameObject popup preserves its component foldout state.");
            ClosePopup();
        }

        private static void ObservePopupState(string stage)
        {
            // Observe only. Do not create a rootVisualElement, force delayCall,
            // pin before a native host exists, or change the native focus policy.
            string state = DescribePopupState();
            if (Diagnostics.Count < 40 && (state != lastPopupState || EditorApplication.timeSinceStartup >= nextDiagnostic))
            {
                Diagnostics.Add(EditorApplication.timeSinceStartup.ToString("F3") + " " + stage + ": " + state);
                nextDiagnostic = EditorApplication.timeSinceStartup + 1d;
            }
            lastPopupState = state;
        }

        private static string DescribePopupState()
        {
            EditorWindow focused = EditorWindow.focusedWindow;
            var callbacks = EditorApplication.delayCall?.GetInvocationList() ?? new Delegate[0];
            string queued = string.Join(",", callbacks.Select(item => item.Method.DeclaringType?.FullName + "." + item.Method.Name)
                .Where(name => name != null && name.IndexOf("FocusedInspectorWindow", StringComparison.Ordinal) >= 0));
            string state = "focused=" + (focused != null ? focused.GetType().FullName : "null") +
                "; probeHasFocus=" + (window != null && window.hasFocus) +
                "; delayTotal=" + callbacks.Length + "; popupDelay=[" + queued + "]";
#if UNITY_EDITOR_WIN
            using (var process = System.Diagnostics.Process.GetCurrentProcess())
            {
                IntPtr foreground = GetForegroundWindow();
                GetWindowThreadProcessId(foreground, out uint foregroundPid);
                IntPtr mainWindow = process.MainWindowHandle;
                state += "; qaPid=" + process.Id + "; foregroundPid=" + foregroundPid +
                    "; qaMainVisible=" + (mainWindow != IntPtr.Zero && IsWindowVisible(mainWindow)) +
                    "; qaMainHandle=" + mainWindow.ToInt64().ToString("X");
            }
#endif
            foreach (string name in new[] { "pendingWindow", "transientWindow" })
            {
                var value = popupType.GetField(name, Any)?.GetValue(null) as Object;
                state += "; global." + name + "=" + (value != null ? value.GetType().Name + "#" + value.GetInstanceID() : "null");
            }
            var owned = OwnedPopups().ToArray();
            state += "; ownedCount=" + owned.Length;
            foreach (EditorWindow item in owned)
            {
                state += "; window#" + item.GetInstanceID() + " host=" + HasHost(item) + " position=" + item.position;
                foreach (string name in new[] { "pinned", "openingQueued", "refreshQueued", "forceRebuild", "popupBounds", "pendingWindow", "transientWindow", "inspectedObject" })
                {
                    FieldInfo field = popupType.GetField(name, Any);
                    if (field == null) continue;
                    object value = field.GetValue(field.IsStatic ? null : item);
                    if (value is Object unityObject)
                        state += " " + name + "=" + (unityObject != null ? unityObject.GetType().Name + "#" + unityObject.GetInstanceID() : "null");
                    else state += " " + name + "=" + value;
                }
                foreach (string name in new[] { "fields", "measuringArea" })
                {
                    var element = popupType.GetField(name, Any)?.GetValue(item) as VisualElement;
                    state += " " + name + "=" + (element == null ? "null" : element.layout + "/panel=" + (element.panel != null));
                }
            }
            return state;
        }

        private static bool FoldoutReady()
        {
            if (popup == null) return false;
            var fields = popupType.GetField("fields", Any).GetValue(popup) as VisualElement;
            return fields != null && fields.childCount >= 2 && fields.ElementAt(0).worldBound.width > 0 && fields.ElementAt(0).worldBound.height > 0;
        }

        private static bool ClickComponent(int index, EventModifiers modifiers)
        {
            Rect row = window.rowRect;
            if (row.height <= 0 || row.width <= 80) throw new InvalidOperationException("No native header row was observed; input geometry is unverified.");
            Vector2 point = new Vector2(row.x + 4f + index * 18f + 8f, row.y + 2f + 8f);
            int previous = window.inputVersion;
            SendClick(window, point, modifiers);
            if (window.inputVersion == previous) throw new InvalidOperationException("The native EditorWindow did not receive the mouse-down event.");
            return window.mouseDownConsumed;
        }

        private static void SendClick(EditorWindow target, Vector2 point, EventModifiers modifiers)
        {
            target.Focus();
            target.SendEvent(new Event { type = EventType.MouseDown, button = 0, mousePosition = point, modifiers = modifiers, clickCount = 1 });
            target.SendEvent(new Event { type = EventType.MouseUp, button = 0, mousePosition = point, modifiers = modifiers, clickCount = 1 });
        }

        private static IEnumerable<EditorWindow> OwnedPopups()
        {
            if (popupType == null) return Enumerable.Empty<EditorWindow>();
            return Resources.FindObjectsOfTypeAll(popupType).OfType<EditorWindow>().Where(item =>
            {
                Object target = (Object)popupType.GetProperty("InspectedObject", Any).GetValue(item);
                return target != null && ((owner != null && target == owner) ||
                    (collider != null && target == collider) || (owner != null && target == owner.transform));
            });
        }
        private static bool HasHost(EditorWindow target) { return target != null && typeof(EditorWindow).GetField("m_Parent", Any).GetValue(target) != null; }
        private static void ClosePopup()
        {
            if (popup == null) return;
            if (HasHost(popup)) popup.Close();
            else Object.DestroyImmediate(popup);
            popup = null;
        }
        private static void SetEnabled(Object target, bool value) { CallStatic(popupType, "SetTargetEnabled", target, value); }
        private static bool GetSetting(string name) { return (bool)settingsType.GetField(name, Any).GetValue(settings); }
        private static void SetSetting(string name, bool value)
        {
            FieldInfo field = settingsType.GetField(name, Any);
            if (field == null) throw new MissingFieldException(settingsType.FullName, name);
            field.SetValue(settings, value);
        }
        private static object CallStatic(Type type, string name, params object[] args)
        {
            Type[] signature = args.Select(item => item is Object ? typeof(Object) : item.GetType()).ToArray();
            return type.GetMethod(name, Any, null, signature, null).Invoke(null, args);
        }
        private static object CallInstance(object target, string name, params object[] args)
        {
            return target.GetType().GetMethod(name, Any).Invoke(target, args);
        }
        private static string UndoSnapshot()
        {
            var names = new List<string>();
            object[] args = { names, 0 };
            MethodInfo method = typeof(Undo).GetMethod("GetUndoList", Any, null, new[] { typeof(List<string>), typeof(int).MakeByRefType() }, null);
            if (method == null) throw new MissingMethodException("Native Undo.GetUndoList is unavailable; cannot prove the no-op history check.");
            method.Invoke(null, args);
            return args[1] + "|" + string.Join("|", names);
        }
        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
            Checks.Add(message);
        }
        private static void OnLog(string message, string stack, LogType type)
        {
            if ((type == LogType.Error || type == LogType.Exception || type == LogType.Assert) && Errors.Count < 30)
                Errors.Add(type + ": " + message + "\n" + stack);
        }
        private static void Finish(Exception error)
        {
            running = false;
            EditorApplication.update -= Tick;
            UnityEditor.Editor.finishedDefaultHeaderGUI -= ObserveHeader;
            try
            {
                ClosePopup();
                foreach (EditorWindow item in OwnedPopups().ToArray())
                {
                    if (HasHost(item)) item.Close();
                    else Object.DestroyImmediate(item);
                }
                if (window != null) window.Close();
                window = null;
                if (owner != null)
                {
                    Undo.ClearUndo(owner);
                    foreach (Component item in owner.GetComponents<Component>()) if (item != null) Undo.ClearUndo(item);
                }
                if (fixtureScene.IsValid() && fixtureScene.isLoaded) EditorSceneManager.CloseScene(fixtureScene, true);
                if (originalActive.IsValid() && originalActive.isLoaded) SceneManager.SetActiveScene(originalActive);
                Selection.activeObject = originalSelection;
                if (settings != null && settingsJson != null)
                {
                    EditorJsonUtility.FromJsonOverwrite(settingsJson, settings);
                    CallInstance(settings, "SaveSettings");
                }
                if (!string.IsNullOrEmpty(folder)) AssetDatabase.DeleteAsset(folder);
            }
            catch (Exception cleanupError) { Errors.Add("Cleanup: " + cleanupError); }
            finally { Application.logMessageReceived -= OnLog; }
            if (error != null) Errors.Add(error.ToString());
            var report = new Report { version = Application.unityVersion, graphical = true, passed = error == null && Errors.Count == 0, checks = Checks.ToArray(), errors = Errors.ToArray(), diagnostics = Diagnostics.ToArray() };
            File.WriteAllText(ReportPath, JsonUtility.ToJson(report, true));
            Debug.Log("InspectorDecorator HeaderProbe finished: " + report.passed + "; " + Checks.Count + " checks. " + Path.GetFullPath(ReportPath));
            sequence = null;
            currentWait = null;
        }
    }
}

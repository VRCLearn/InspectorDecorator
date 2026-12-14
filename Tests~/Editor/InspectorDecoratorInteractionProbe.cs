using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace InspectorDecoratorValidation
{
    // Opt-in graphical integration test. Returns immediately and never exits the Editor.
    // Wait for Logs/InspectorDecoratorInteractionProbe.json or poll IsRunning.
    public static class InteractionProbe
    {
        private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy;
        private static readonly FieldInfo WindowHost = typeof(EditorWindow).GetField("m_Parent", BindingFlags.Instance | BindingFlags.NonPublic);
        private const string ReportPath = "Logs/InspectorDecoratorInteractionProbe.json";
        private const string Filter = "onlytargetz";
        private static Type settingsType, windowType, focusedType;
        private static Object settings, originalSelection;
        private static EditorWindow window;
        private static string originalSettings, folder;
        private static Scene originalActive, scene;
        private static GameObject[] targets;
        private static GameObject dropCandidate;
        private static Texture2D runtimeTexture;
        private static Object[] originalDragObjects;
        private static string[] originalDragPaths;
        private static HashSet<int> originalWindows;
        private static Report report;
        private static int phase;
        private static bool listOnly;
        private static bool capturedDragWait;
        private static double deadline, phaseStarted;
        private static Object expectedInspector;
        public static bool IsRunning { get; private set; }

        [Serializable]
        private sealed class DragSnapshot
        {
            public string stage;
            public bool eventHandled;
            public int observedHotControl;
            public int observedKeyboardControl;
            public string draggingId;
            public Vector2 pressPosition;
            public Vector2 scroll;
            public int selectedIndex;
            public string selection;
            public int selectionId;
            public bool hasFocus;
            public string focusedWindow;
            public string[] referenceNames;
            public int[] referenceIds;
        }

        [Serializable]
        private sealed class Report
        {
            public bool passed;
            public bool listOnly;
            public string unityVersion;
            public string phase;
            public string error;
            public bool nativeDropChecks;
            public string nativeDropSkipReason;
            public bool dragOutReferences;
            public string expectedDragId;
            public int expectedDragObjectId;
            public Vector2 dragDownPoint = new Vector2(60f, 40f);
            public Vector2 dragMovePoint = new Vector2(76f, 10f);
            public List<DragSnapshot> dragSnapshots = new List<DragSnapshot>();
            public int keyboardSelectedRow;
            public float keyboardScrollY;
            public Rect windowPosition;
            public Rect viewport;
            public Vector2 scroll;
            public int filteredCount;
            public float rowHeight;
            public float selectedRowTop;
            public float selectedRowBottom;
            public bool windowHasFocus;
            public bool searchFocusPending;
            public string focusedWindowType;
            public string search;
            public string expectedInspector;
            public string diagnosticsError;
            public List<string> checks = new List<string>();
        }

        public static void Run() => Start(false);
        // Independent list checks for Editors whose background popup hosting is unavailable.
        // This mode deliberately does not claim native Enter/popup checks.
        public static void RunListOnly() => Start(true);
        private static void Start(bool onlyList)
        {
            if (IsRunning) throw new InvalidOperationException("Interaction probe is already running.");
            if (!File.Exists("ProjectSettings/InspectorDecoratorValidation.enabled"))
                throw new InvalidOperationException("Requires the marked disposable InspectorDecorator validation project.");
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new InvalidOperationException("Requires a graphical Editor, not -nographics.");
            originalActive = SceneManager.GetActiveScene();
            if (!originalActive.IsValid() || string.IsNullOrEmpty(originalActive.path))
                throw new InvalidOperationException("Save the disposable baseline scene before running this probe.");
            Directory.CreateDirectory("Logs");
            if (File.Exists(ReportPath)) File.Delete(ReportPath);
            listOnly = onlyList;
            capturedDragWait = false;
            report = new Report { unityVersion = Application.unityVersion, listOnly = onlyList };
            originalSettings = null;
            folder = null;
            scene = default;
            window = null;
            runtimeTexture = null;
            originalWindows = new HashSet<int>(Resources.FindObjectsOfTypeAll<EditorWindow>().Select(item => item.GetInstanceID()));
            originalSelection = Selection.activeObject;
            originalDragObjects = DragAndDrop.objectReferences;
            originalDragPaths = DragAndDrop.paths;
            IsRunning = true;
            try
            {
                Assembly assembly = AppDomain.CurrentDomain.GetAssemblies().Single(item => item.GetName().Name == "VRCLearn.InspectorDecorator.Editor");
                settingsType = assembly.GetType("InspectorDecorator.Editor.InspectorDecoratorSettings", true);
                windowType = assembly.GetType("InspectorDecorator.Editor.InspectorFavoritesWindow", true);
                focusedType = assembly.GetType("InspectorDecorator.Editor.FocusedInspectorWindow", true);
                settings = (Object)settingsType.GetProperty("instance", Flags).GetValue(null);
                originalSettings = EditorJsonUtility.ToJson(settings);
                var serialized = new SerializedObject(settings);
                serialized.FindProperty("favorites").ClearArray();
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Call(settings, "SaveSettings");
                folder = "Assets/InspectorInteraction-" + Guid.NewGuid().ToString("N");
                AssetDatabase.CreateFolder("Assets", folder.Substring("Assets/".Length));
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(scene);
                targets = new GameObject[30];
                for (int i = 0; i < targets.Length; i++)
                    targets[i] = new GameObject(i == 27 ? Filter : "Interaction Favorite " + i.ToString("00"));
                dropCandidate = new GameObject("Valid Drop Candidate");
                Require(EditorSceneManager.SaveScene(scene, folder + "/Favorites.unity"), "Fixture scene saved");
                foreach (GameObject target in targets)
                    Require((bool)Call(settings, "TryAddFavorite", target, null), "Added saved fixture " + target.name);
                runtimeTexture = new Texture2D(1, 1) { name = "Unsaved runtime object" };
                window = (EditorWindow)ScriptableObject.CreateInstance(windowType);
                window.titleContent = new GUIContent("Inspector Favorites Interaction Probe");
                window.ShowUtility();
                // Native Show/ShowUtility may restore a prior container size.
                window.position = new Rect(100f, 100f, 340f, 180f);
                window.Focus();
                phase = 0;
                phaseStarted = EditorApplication.timeSinceStartup;
                deadline = phaseStarted + 90d;
                EditorApplication.update += Tick;
            }
            catch (Exception error) { Finish(error); }
        }

        private static object Call(object owner, string method, params object[] args)
        {
            try { return owner.GetType().GetMethod(method, Flags).Invoke(owner, args); }
            catch (TargetInvocationException error) { throw error.InnerException ?? error; }
        }
        private static T Field<T>(string name) => (T)windowType.GetField(name, Flags).GetValue(window);
        private static IList Favorites => (IList)settingsType.GetProperty("Favorites", Flags).GetValue(settings);
        private static void Require(bool value, string message)
        {
            if (!value) throw new InvalidOperationException(message);
            report.checks.Add(message);
        }
        private static void Next() { phase++; phaseStarted = EditorApplication.timeSinceStartup; }
        private static bool Wait(bool ready, string message)
        {
            if (!ready && EditorApplication.timeSinceStartup - phaseStarted > 15d)
                throw new TimeoutException(message);
            return ready;
        }
        private static void Key(KeyCode key, char character = '\0', EventModifiers modifiers = EventModifiers.None)
        {
            window.SendEvent(new Event { type = EventType.KeyDown, keyCode = key, character = character, modifiers = modifiers });
        }
        private static void ClearSearch()
        {
            window.Focus();
            windowType.GetField("focusSearch", Flags).SetValue(window, true);
            window.Repaint();
        }
        private static void SelectAllAndType(string value)
        {
            // Arrow navigation can end native text editing without removing keyboard focus.
            // Re-enter the actual SearchField exactly as a user does before replacing its text.
            window.SendEvent(new Event { type = EventType.MouseDown, button = 0, clickCount = 1, mousePosition = new Vector2(60f, 15f) });
            window.SendEvent(new Event { type = EventType.MouseUp, button = 0, mousePosition = new Vector2(60f, 15f) });
            Key(KeyCode.A, '\u0001', EventModifiers.Control);
            // Unity's native text-editor shortcut map includes FunctionKey for Backspace.
            window.SendEvent(Event.KeyboardEvent("backspace"));
            foreach (char character in value) Key(KeyCode.None, character);
        }
        private static bool HasNativeHost(EditorWindow item)
        {
            return item != null && WindowHost != null && WindowHost.GetValue(item) is Object host && host != null;
        }
        private static bool HasExpectedInspector()
        {
            return Resources.FindObjectsOfTypeAll(focusedType).OfType<EditorWindow>().Any(item =>
                HasNativeHost(item) && !originalWindows.Contains(item.GetInstanceID()) &&
                (Object)focusedType.GetProperty("InspectedObject", Flags).GetValue(item) == expectedInspector);
        }
        private static void CloseInspectors()
        {
            if (focusedType == null) return;
            foreach (EditorWindow item in Resources.FindObjectsOfTypeAll(focusedType).OfType<EditorWindow>().ToArray())
            {
                if (item == null || originalWindows.Contains(item.GetInstanceID())) continue;
                if (HasNativeHost(item)) item.Close();
                else Object.DestroyImmediate(item);
            }
        }

        private static void CaptureDrag(string stage, bool eventHandled = false)
        {
            if (window == null) return;
            Object selected = Selection.activeObject;
            EditorWindow focused = EditorWindow.focusedWindow;
            Object[] references = DragAndDrop.objectReferences ?? new Object[0];
            report.expectedDragObjectId = targets[0] != null ? targets[0].GetInstanceID() : 0;
            report.expectedDragId = (string)Favorites[0].GetType().GetField("globalId", Flags).GetValue(Favorites[0]);
            report.dragSnapshots.Add(new DragSnapshot
            {
                stage = stage,
                eventHandled = eventHandled,
                // Observed between synchronous dispatches, outside the target OnGUI call.
                observedHotControl = GUIUtility.hotControl,
                observedKeyboardControl = GUIUtility.keyboardControl,
                draggingId = Field<string>("draggingId"),
                pressPosition = Field<Vector2>("pressPosition"),
                scroll = Field<Vector2>("scroll"),
                selectedIndex = Field<int>("selectedIndex"),
                selection = selected != null ? selected.name : string.Empty,
                selectionId = selected != null ? selected.GetInstanceID() : 0,
                hasFocus = window.hasFocus,
                focusedWindow = focused != null ? focused.GetType().FullName : string.Empty,
                referenceNames = references.Select(item => item != null ? item.name + " (" + item.GetType().Name + ")" : "<null>").ToArray(),
                referenceIds = references.Select(item => item != null ? item.GetInstanceID() : 0).ToArray()
            });
        }

        private static void CaptureDiagnostics()
        {
            EditorWindow focused = EditorWindow.focusedWindow;
            report.focusedWindowType = focused != null ? focused.GetType().FullName : string.Empty;
            report.expectedInspector = expectedInspector != null ? expectedInspector.name : string.Empty;
            if (window == null) return;
            report.windowPosition = window.position;
            report.viewport = new Rect(2f, 31f, window.position.width - 4f, window.position.height - 33f);
            report.windowHasFocus = window.hasFocus;
            report.searchFocusPending = Field<bool>("focusSearch");
            report.search = Field<string>("search");
            report.keyboardSelectedRow = Field<int>("selectedIndex");
            report.scroll = Field<Vector2>("scroll");
            report.keyboardScrollY = report.scroll.y;
            report.filteredCount = Field<List<int>>("filtered").Count;
            report.rowHeight = Convert.ToSingle(windowType.GetField("RowHeight", Flags).GetRawConstantValue());
            report.selectedRowTop = report.keyboardSelectedRow * report.rowHeight;
            report.selectedRowBottom = report.selectedRowTop + report.rowHeight;
        }

        private static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Interaction probe timed out.");
                report.phase = phase.ToString();
                if (window == null) throw new InvalidOperationException("Favorites window closed before completion.");
                window.Repaint();
                CaptureDiagnostics();
                switch (phase)
                {
                    case 0:
                        if (!Wait(Field<object>("searchField") != null && !Field<bool>("focusSearch") && window.hasFocus, "Favorites OnGUI did not initialize and focus the search field.")) return;
                        Require(Mathf.Abs(report.windowPosition.width - 340f) <= 1f &&
                            Mathf.Abs(report.windowPosition.height - 180f) <= 1f, "Native Favorites OnGUI uses the requested 340x180 client area");
                        Key(KeyCode.I, 'i');
                        Next();
                        break;
                    case 1:
                        if (!Wait(Field<string>("search") == "i", "Search did not receive focused keyboard input.")) return;
                        Require(Field<List<int>>("filtered").Count == 30, "Initial search retains all fixture rows");
                        Require(report.filteredCount * report.rowHeight > report.viewport.height,
                            "Fixture list exceeds the actual native viewport height");
                        for (int i = 0; i < report.filteredCount; i++) Key(KeyCode.DownArrow);
                        Next();
                        break;
                    case 2:
                        int selected = Field<int>("selectedIndex");
                        Vector2 scroll = Field<Vector2>("scroll");
                        float rowHeight = Convert.ToSingle(windowType.GetField("RowHeight", Flags).GetRawConstantValue());
                        float viewportHeight = window.position.height - 33f;
                        // Capture actual geometry before any assertion can fail.
                        CaptureDiagnostics();
                        Require(selected == targets.Length - 1, "Down arrows reach the last row while search has focus");
                        Require(scroll.y > 0f && selected * rowHeight >= scroll.y - 1f &&
                            (selected + 1) * rowHeight <= scroll.y + viewportHeight + 1f, "Keyboard-selected row scrolls fully into view");
                        report.keyboardSelectedRow = selected;
                        report.keyboardScrollY = scroll.y;
                        Key(KeyCode.UpArrow);
                        Require(Field<int>("selectedIndex") == targets.Length - 2, "Up arrow selects the previous row");
                        expectedInspector = targets[targets.Length - 2];
                        if (!listOnly) Key(KeyCode.Return, '\n');
                        Next();
                        break;
                    case 3:
                        if (!listOnly && !Wait(HasExpectedInspector(), "Enter did not inspect the keyboard-selected target.")) return;
                        if (!listOnly) Require(true, "Enter opens the selected target in a focused inspector");
                        CloseInspectors();
                        ClearSearch();
                        Next();
                        break;
                    case 4:
                        if (!Wait(!Field<bool>("focusSearch") && window.hasFocus, "Search did not regain focus.")) return;
                        SelectAllAndType(Filter);
                        Next();
                        break;
                    case 5:
                        if (!Wait(Field<string>("search") == Filter && Field<List<int>>("filtered").Count == 1,
                            "Native search typing did not filter to the exact named target.")) return;
                        Require(Field<int>("selectedIndex") == -1 && Field<Vector2>("scroll").y == 0f, "Filtering resets row selection and scroll");
                        Key(KeyCode.DownArrow);
                        expectedInspector = targets[27];
                        if (!listOnly) Key(KeyCode.KeypadEnter, '\n');
                        Next();
                        break;
                    case 6:
                        if (!listOnly && !Wait(HasExpectedInspector(), "Filtered Enter inspected the wrong target.")) return;
                        if (!listOnly) Require(true, "Filtered keyboard selection resolves the correct favorite identity");
                        CloseInspectors();
                        ClearSearch();
                        Next();
                        break;
                    case 7:
                        if (!Wait(!Field<bool>("focusSearch") && window.hasFocus, "Search did not regain focus.")) return;
                        SelectAllAndType(string.Empty);
                        Next();
                        break;
                    case 8:
                        if (!Wait(Field<string>("search") == string.Empty && Field<List<int>>("filtered").Count == 30,
                            "Clearing the native search field did not restore the list.")) return;
                        CaptureDrag("beforeMouseDown");
                        bool downHandled = window.SendEvent(new Event { type = EventType.MouseDown, button = 0, clickCount = 1, mousePosition = report.dragDownPoint });
                        CaptureDrag("afterMouseDown", downHandled);
                        // Leave the list viewport while still inside the same native window.
                        CaptureDrag("beforeMouseDrag");
                        bool dragHandled = window.SendEvent(new Event { type = EventType.MouseDrag, button = 0, mousePosition = report.dragMovePoint });
                        CaptureDrag("afterMouseDrag", dragHandled);
                        Next();
                        break;
                    case 9:
                        if (!capturedDragWait) { CaptureDrag("firstDragWaitTick"); capturedDragWait = true; }
                        if (!Wait(DragAndDrop.objectReferences.Length == 1 && DragAndDrop.objectReferences[0] == targets[0],
                            "Dragging the favorite outside the viewport did not expose its object reference.")) return;
                        report.dragOutReferences = true;
                        Require(true, "Favorites drag out with the original object reference");
                        window.SendEvent(new Event { type = EventType.MouseUp, button = 0, mousePosition = new Vector2(76f, 10f) });
                        window.SendEvent(new Event { type = EventType.DragExited });
                        CheckDrops();
                        Finish(null);
                        break;
                }
            }
            catch (Exception error) { Finish(error); }
        }

        private static bool CanAdd(Object target)
        {
            object[] arguments = { target, null };
            return (bool)settingsType.GetMethod("CanAddFavorite", Flags).Invoke(null, arguments);
        }
        private static bool SetDropPayload(Object target)
        {
            try
            {
                DragAndDrop.objectReferences = new[] { target };
                return DragAndDrop.objectReferences.Length == 1 && DragAndDrop.objectReferences[0] == target;
            }
            catch (Exception error) when (error is UnityException || error is InvalidOperationException || error is NotSupportedException)
            {
                report.nativeDropSkipReason = error.ToString();
                return false;
            }
        }
        private static void CheckDrops()
        {
            Require(!CanAdd(runtimeTexture), "Runtime-only objects are rejected without mutation");
            Require(CanAdd(dropCandidate), "Saved candidate has valid add eligibility");
            if (!SetDropPayload(runtimeTexture))
            {
                if (string.IsNullOrEmpty(report.nativeDropSkipReason)) report.nativeDropSkipReason = "Native objectReferences assignment was not retained.";
                return;
            }
            int count = Favorites.Count;
            DragAndDrop.visualMode = DragAndDropVisualMode.None;
            window.SendEvent(new Event { type = EventType.DragUpdated, mousePosition = new Vector2(80f, 40f) });
            Require(DragAndDrop.visualMode == DragAndDropVisualMode.Rejected && Favorites.Count == count,
                "Native invalid drop shows Rejected and preserves favorites");
            Require(SetDropPayload(dropCandidate), "Native valid drop payload can be assigned");
            DragAndDrop.visualMode = DragAndDropVisualMode.None;
            window.SendEvent(new Event { type = EventType.DragUpdated, mousePosition = new Vector2(80f, 40f) });
            Require(DragAndDrop.visualMode == DragAndDropVisualMode.Link, "Native valid drop shows Link");
            window.SendEvent(new Event { type = EventType.DragPerform, mousePosition = new Vector2(80f, 40f) });
            Require(Favorites.Count == count + 1 && (bool)Call(settings, "Contains", dropCandidate), "Native drop adds exactly its saved target");
            report.nativeDropChecks = true;
        }

        private static void Finish(Exception error)
        {
            EditorApplication.update -= Tick;
            report.passed = error == null;
            report.error = error?.ToString();
            try { CaptureDiagnostics(); if (phase >= 8) CaptureDrag("beforeCleanup"); }
            catch (Exception diagnosticsError) { report.diagnosticsError = diagnosticsError.ToString(); }
            try
            {
                CloseInspectors();
                if (window != null) window.Close();
                if (runtimeTexture != null) Object.DestroyImmediate(runtimeTexture);
                if (scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
                if (originalActive.IsValid() && originalActive.isLoaded) SceneManager.SetActiveScene(originalActive);
                Selection.activeObject = originalSelection;
                if (originalSettings != null && settings != null)
                {
                    EditorJsonUtility.FromJsonOverwrite(originalSettings, settings);
                    Call(settings, "SaveSettings");
                }
                if (!string.IsNullOrEmpty(folder) && AssetDatabase.IsValidFolder(folder)) AssetDatabase.DeleteAsset(folder);
                DragAndDrop.objectReferences = originalDragObjects ?? new Object[0];
                DragAndDrop.paths = originalDragPaths ?? new string[0];
            }
            catch (Exception cleanupError)
            {
                report.passed = false;
                report.error += "\nCleanup: " + cleanupError;
            }
            IsRunning = false;
            Directory.CreateDirectory("Logs");
            File.WriteAllText(ReportPath, JsonUtility.ToJson(report, true));
            if (report.passed) Debug.Log("InspectorDecorator native interaction probe passed.");
            else Debug.LogError("InspectorDecorator interaction probe failed at phase " + report.phase + ": " + report.error);
        }
    }
}

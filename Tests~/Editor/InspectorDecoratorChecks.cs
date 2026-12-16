using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace VRCLearn.InspectorDecorator.Editor
{
    // Run only in a disposable validation project. The sample belongs in Assets.
    public static partial class InspectorDecoratorChecks
    {
        private static readonly Type Sample = Type.GetType("InspectorSample, Assembly-CSharp");
        private const string SceneFile = "Assets/InspectorChecks.unity";
        private const string Template = "Assets/InspectorSample.prefab";
        private const string Step = "InspectorDecoratorChecks.Play";
        private static readonly string Log = Path.GetFullPath("Library/InspectorDecoratorChecks.log");
        private static EditorWindow inspector;
        private static double ready;
        private static Action stage;
        private static GameObject source;
        private static GameObject target;

        private static void Note(string value) => File.AppendAllText(Log, value + "\n");

        private static void Check(bool correct, string name)
        {
            if (!correct) throw new InvalidOperationException(name);
            Note("OK " + name);
        }

        private static void AssertDisposable()
        {
            if (!File.Exists("Assets/InspectorSample.cs") || !File.Exists("Library/AllowInspectorTests"))
                throw new InvalidOperationException("Use a disposable test project.");
        }

        private static void Set(Component component, string path, object value)
        {
            using var data = new SerializedObject(component);
            var property = data.FindProperty(path);
            if (value is float number) property.floatValue = number;
            else if (value is GameObject[] list)
            {
                property.arraySize = list.Length;
                for (int i = 0; i < list.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            }
            else property.objectReferenceValue = value as Object;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T Read<T>(Component item, string path)
        {
            using var data = new SerializedObject(item);
            var value = data.FindProperty(path);
            return (T)(typeof(T) == typeof(float) ? (object)value.floatValue : value.objectReferenceValue);
        }

        private static Component Setup()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            source = new GameObject("Explorer", Sample);
            target = new GameObject("Destination");
            var component = source.GetComponent(Sample);
            Set(component, "origin", source.transform);
            Set(component, "obstacle", source.GetComponent<BoxCollider>());
            Set(component, "speed", 8.5f);
            Set(component, "friends", new[] { target, source });
            Set(component, "model", AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/InspectorSample.cs"));
            EditorSceneManager.SaveScene(source.scene, SceneFile);
            return component;
        }

        public static void Run()
        {
            AssertDisposable();
            File.WriteAllText(Log, "");
            var sample = Setup();
            var collider = source.GetComponent<BoxCollider>();
            var selected = ComponentSnapshot.SceneIdentity(sample);
            Check(ComponentSnapshot.Resolve(selected) == sample, "Scene component resolves by identity");
            Check(ComponentActions.Editable(sample) && !ComponentActions.Removable(collider) &&
                !ComponentActions.Removable(source.transform), "Required components and Transform cannot be removed");
            Check(ComponentActions.Toggle(collider) && !collider.enabled, "Toggle enabled");
            Undo.FlushUndoRecordObjects();
            Undo.PerformUndo();
            Check(collider.enabled, "Undo toggle");
            collider.size = new Vector3(4, 5, 6);
            ComponentClipboard.Toggle(sample);
            ComponentClipboard.Toggle(collider);
            Check(ComponentClipboard.Count == 2, "Multi-select clipboard");
            Set(sample, "speed", 9f);
            Check(ComponentClipboard.PasteNew(target), "Paste new components");
            var copy = target.GetComponent(Sample);
            var box = target.GetComponent<BoxCollider>();
            Check(copy && box && target.GetComponents<BoxCollider>().Length == 1 && box.size == collider.size,
                "Reuse required component added by Unity");
            Check(Read<float>(copy, "speed") == 8.5f && Read<Transform>(copy, "origin") == target.transform &&
                Read<Collider>(copy, "obstacle") == box, "Restore captured values and remap local links");
            Check(Read<GameObject>(copy, "friends.Array.data[0]") == target &&
                Read<GameObject>(copy, "friends.Array.data[1]") == target &&
                Read<Object>(copy, "model") == Read<Object>(sample, "model"), "Nested references and assets");
            Check(!ComponentClipboard.PasteNew(target) && target.GetComponents<BoxCollider>().Length == 1,
                "Conflicting component rejected without partial changes");
            Undo.PerformUndo();
            Check(target.GetComponents<Component>().Length == 1, "Group undo for paste");
            Undo.PerformRedo();
            copy = target.GetComponent(Sample);
            Check(copy && Read<float>(copy, "speed") == 8.5f, "Group redo for paste");
            Set(copy, "speed", 34f);
            Check(ComponentClipboard.PasteValues(ComponentClipboard.Matches(copy).Single(), copy) &&
                Read<float>(copy, "speed") == 8.5f, "Paste into a matching component");
            Undo.PerformUndo();
            Check(Read<float>(copy, "speed") == 34f, "Undo overwrite");
            Check(FieldDefaults.Reset(copy, "speed") && Read<float>(copy, "speed") == 2.25f &&
                !FieldDefaults.Reset(copy, "m_Script"), "Reset only the chosen script field");
            Check(ComponentActions.Remove(copy) && !copy, "Remove component");
            Undo.PerformUndo();
            Check(target.GetComponent(Sample), "Undo component removal");
            var parent = new GameObject("Parent");
            target.transform.SetParent(parent.transform);
            source.transform.position = new Vector3(4, 4, 4);
            var transform = ComponentSnapshot.Capture(source.transform);
            Check(ComponentClipboard.PasteValues(transform, target.transform) &&
                target.transform.localPosition == source.transform.localPosition && target.transform.parent == parent.transform,
                "Transform paste preserves original parent");
            ComponentClipboard.Clear();
            var next = new GameObject("Now missing");
            Set(sample, "origin", next.transform);
            ComponentClipboard.Toggle(collider);
            ComponentClipboard.Toggle(sample);
            Object.DestroyImmediate(next);
            var empty = new GameObject("Empty");
            Check(!ComponentClipboard.PasteNew(empty) && empty.GetComponents<Component>().Length == 1, "Rollback on missing reference");
            Set(sample, "origin", source.transform);
            Set(sample, "friends", new[] { source });
            var prefab = PrefabUtility.SaveAsPrefabAsset(source, Template);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var child = instance.GetComponent(Sample);
            Set(child, "speed", 33f);
            ComponentActions.Modified(child);
            Check(FieldDefaults.Reset(child, "speed") && Read<float>(child, "speed") == 9f, "Reset a prefab override");
            Check(!ComponentActions.Editable(prefab) && !ComponentActions.Remove(prefab.GetComponent(Sample)),
                "Read-only asset protected");
            var store = InspectorBookmarks.instance;
            while (store.Count > 0) store.Remove(store[0]);
            store.Add(new Object[] { source, sample, prefab, source }, 0);
            Check(store.Count == 2, "Deduplicate bookmarks and resolve components to owners");
            Check(!BookmarkBackground.For(prefab).HasValue, "Asset bookmarks keep their original background");
            store.Move(store[0], 2);
            Check(store[1].Resolve() == source && store[0].Resolve() == prefab, "Reorder bookmarks");
            Undo.FlushUndoRecordObjects();
            Undo.IncrementCurrentGroup();
            var prefabKey = store[0].id;
            store.Remove(store[0]);
            Check(store.Count == 1, "Remove bookmark");
            Undo.FlushUndoRecordObjects();
            Undo.PerformUndo();
            Check(store.Count == 2 && store[0].id == prefabKey, "Undo bookmark removal");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            var unsaved = new GameObject("New object");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(unsaved, scene);
            const string bookmarks = "UserSettings/UnityDecorator/InspectorDecorator.Data.asset";
            string beforeTemp = File.ReadAllText(bookmarks);
            store.Add(new Object[] { unsaved, unsaved }, store.Count);
            Check(File.ReadAllText(bookmarks) == beforeTemp, "Temporary bookmark stays out of personal data on disk");
            Check(store.Count == 3 && string.IsNullOrEmpty(store[2].id), "Untitled scene bookmarks remain temporary");
            store.Move(store[2], 0);
            Check(store[0].Resolve() == unsaved && store[1].Resolve() == prefab, "Move a temporary bookmark to the front");
            store.Remove(store[0]);
            store.Add(new Object[] { prefab }, 0);
            Undo.PerformUndo();
            Check(store.Count == 3 && store[0].Resolve() == unsaved, "Undo temporary removal skips duplicate adds");
            Undo.PerformUndo();
            Check(store[2].Resolve() == unsaved && store[0].Resolve() == prefab, "Undo mixed reorder");
            Undo.PerformUndo();
            Check(store.Count == 2 && File.ReadAllText(bookmarks) == beforeTemp, "Undo temporary batch");
            Undo.PerformRedo();
            Undo.PerformRedo();
            Check(store[0].Resolve() == unsaved && File.ReadAllText(bookmarks) == beforeTemp, "Redo mixed reorder");
            EditorSceneManager.SaveScene(scene, "Assets/BookmarkChecks.unity");
            string savedKey = store[0].id;
            Check(store.Count == 3 && !string.IsNullOrEmpty(savedKey) && File.ReadAllText(bookmarks).Contains(savedKey) &&
                ComponentSnapshot.Resolve(savedKey) == unsaved, "Persist a bookmark in place on first scene save");
            Undo.PerformUndo();
            Check(store[2].id == savedKey && store[2].Resolve() == unsaved, "Undo across scene save retains the persistent ID");
            Undo.PerformRedo();
            Check(store[0].id == savedKey && store[0].Resolve() == unsaved, "Redo across scene save retains the persistent ID");
            EditorSceneManager.CloseScene(scene, true);
            Check(store.Count == 3 && !store[0].Resolve(), "Saved bookmarks remain when the scene closes");
            Undo.PerformUndo();
            Check(store.Count == 3 && store[0].id == savedKey && store[1].Resolve() == source &&
                File.ReadAllText(bookmarks).Contains(savedKey), "Undo an older move keeps the closed scene bookmark");
            Undo.PerformRedo();
            Check(store.Count == 3 && store[0].id == savedKey && store[1].Resolve() == prefab,
                "Redo an older move keeps the later bookmark in place");
            // Unity can drop Undo groups on scene close. Exercise an action recorded while it is closed.
            store.Move(store[0], store.Count);
            Check(store.Count == 3 && store[2].id == savedKey, "Reorder a bookmark while the saved scene is closed");
            Undo.PerformUndo();
            Check(store.Count == 3 && store[0].id == savedKey, "Undo reorder while the saved scene is closed");
            Undo.PerformRedo();
            Check(store.Count == 3 && store[2].id == savedKey, "Redo reorder while the saved scene is closed");
            Undo.PerformUndo();
            scene = EditorSceneManager.OpenScene("Assets/BookmarkChecks.unity", OpenSceneMode.Additive);
            Check(((GameObject)store[0].Resolve()).scene == scene, "Reopen after Undo restores the correct target");
            EditorSceneManager.CloseScene(scene, true);
            var discarded = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            var transient = new GameObject("Discarded");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(transient, discarded);
            store.Add(new Object[] { transient }, 0);
            EditorSceneManager.CloseScene(discarded, true);
            Check(store.Count == 3 && store[0].id == savedKey, "Discard only bookmarks from closed untitled scenes");
            const string settingsFile = "UserSettings/UnityDecorator/InspectorDecorator.Settings.asset";
            InspectorOptions.Current.navigation = false;
            InspectorOptions.instance.Persist();
            var custom = File.ReadAllText(settingsFile);
            InspectorOptions.instance.Restore();
            Undo.FlushUndoRecordObjects();
            var reset = File.ReadAllText(settingsFile);
            Check(InspectorOptions.Current.navigation && store.Count == 3, "Reset preferences preserves bookmarks");
            Undo.PerformUndo();
            Check(!InspectorOptions.Current.navigation && File.ReadAllText(settingsFile) == custom, "Undo preferences reset");
            Undo.PerformRedo();
            Check(InspectorOptions.Current.navigation && File.ReadAllText(settingsFile) == reset, "Redo preferences reset");
            var options = InspectorOptions.Current;
            Check(!options.deleteShortcut && options.confirmRemoval, "Removal shortcut is opt-in with confirmation");
            bool asked = false;
            bool Decline(string title, string message, string yes, string no)
            {
                asked = message.Contains(source.name) && message.Contains(ObjectNames.GetInspectorTitle(sample));
                return false;
            }
            Check(!ComponentHeader.ConfirmRemoval(sample, Decline) && !asked, "Disabled shortcut does not ask");
            options.deleteShortcut = true;
            Check(!ComponentHeader.ConfirmRemoval(sample, Decline) && asked && sample, "Cancel named component removal");
            Check(ComponentHeader.ConfirmRemoval(sample, (title, message, yes, no) => true), "Accept named component removal");
            options.deleteShortcut = false;
            Note("PASS edit checks");
        }

        public static void RunNoReload()
        {
            AssertDisposable();
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            RunPlay();
        }

        public static void RunPlay()
        {
            AssertDisposable();
            var sample = Setup();
            Set(sample, "friends", new[] { source });
            var prefab = PrefabUtility.SaveAsPrefabAsset(source, Template);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = "Instance";
            EditorSceneManager.SaveScene(source.scene, SceneFile);
            var store = InspectorBookmarks.instance;
            while (store.Count > 0) store.Remove(store[0]);
            store.Add(new Object[] { source, instance, target }, 0);
            SessionState.SetInt(Step, 1);
            Note("Play - start");
            EditorApplication.EnterPlaymode();
        }

        [InitializeOnLoadMethod]
        private static void Watch()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetInt(Step, 0) == 1)
                    Later(PlayInspector, 0.8);
                if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetInt(Step, 0) == 2)
                    Later(Verify, 1.0);
            };
        }

        private static void PlayInspector()
        {
            InspectorOptions.Current.hidePresets = InspectorOptions.Current.hideHelp = true;
            InspectorOptions.instance.Persist();
            inspector = (EditorWindow)ScriptableObject.CreateInstance(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.InspectorWindow"));
            inspector.ShowUtility();
            inspector.position = new Rect(40, 60, 464, 740);
            Selection.activeGameObject = GameObject.Find("Explorer");
            inspector.Focus();
            Later(Adjust, 1.5);
        }

        private static void Adjust()
        {
            var sample = GameObject.Find("Explorer").GetComponent(Sample);
            var destination = GameObject.Find("Destination");
            Check(InspectorBookmarks.instance[0].Resolve() == sample.gameObject &&
                InspectorBookmarks.instance[1].Resolve() == GameObject.Find("Instance"), "Resolve scene and prefab bookmarks in Play Mode");
            Set(sample, "speed", 21f);
            Set(sample, "origin", destination.transform);
            Set(GameObject.Find("Instance").GetComponent(Sample), "speed", 37f);
            ButtonFor(sample, 1);
            Check(PlayModeEdits.Contains(sample), "Click Save in the Play Mode inspector");
            Later(AfterSave);
        }

        private static void AfterSave()
        {
            var sample = GameObject.Find("Explorer").GetComponent(Sample);
            var instance = GameObject.Find("Instance").GetComponent(Sample);
            var destination = GameObject.Find("Destination");
            Capture(inspector, "PlaySave");
            inspector.Close();
            InspectorOptions.instance.Restore();
            Set(sample, "speed", 50f);
            Check(PlayModeEdits.Toggle(instance), "Save a prefab instance during Play Mode");
            Check(PlayModeEdits.Toggle(destination.transform) && PlayModeEdits.Toggle(destination.transform) &&
                !PlayModeEdits.Contains(destination.transform), "Cancel pending changes");
            var temporary = new GameObject("Transient");
            Check(!PlayModeEdits.Toggle(temporary.transform), "Reject runtime-only components");
            Set(sample, "origin", temporary.transform);
            Check(!ComponentSnapshot.Capture(sample).CanRestore, "Reject play-only references");
            SessionState.SetInt(Step, 2);
            EditorApplication.ExitPlaymode();
        }

        private static void Verify()
        {
            var sample = GameObject.Find("Explorer").GetComponent(Sample);
            var instance = GameObject.Find("Instance").GetComponent(Sample);
            Check(Read<float>(sample, "speed") == 21f && Read<Transform>(sample, "origin") ==
                GameObject.Find("Destination").transform, "Keep values at click time including scene references");
            Check(Read<float>(instance, "speed") == 37f && PrefabUtility.IsPartOfPrefabInstance(instance),
                "Keep values on prefab instance");
            Check(!PlayModeEdits.Contains(sample), "Session queue consumed");
            Note("PASS play checks");
            Exit(0);
        }

        private static bool withoutMotion;

        public static void RunInstantUI()
        {
            withoutMotion = true;
            RunUI();
        }

        public static void RunUI()
        {
            AssertDisposable();
            var sample = Setup();
            var asset = AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/InspectorSample.cs");
            InspectorOptions.instance.Restore();
            var bookmarks = InspectorBookmarks.instance;
            while (bookmarks.Count > 0) bookmarks.Remove(bookmarks[0]);
            bookmarks.Add(new Object[] { source, asset }, 0);
            inspector = (EditorWindow)ScriptableObject.CreateInstance(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.InspectorWindow"));
            inspector.ShowUtility();
            inspector.position = new Rect(40, 60, 470, 745);
            inspector.Focus();
            Selection.activeGameObject = source;
            // Wait for the first completed layout even if startup stalls during import.
            double deadline = EditorApplication.timeSinceStartup + 30;
            Later(WaitForLayout, 2.5);
            void WaitForLayout()
            {
                var bar = inspector.rootVisualElement.Q("unitydecorator-navigation");
                if ((bar == null || !(bar.worldBound.height > 0)) && EditorApplication.timeSinceStartup < deadline)
                {
                    Later(WaitForLayout, 0.1);
                    return;
                }
                Inspect();
            }
        }

        private static void Capture(EditorWindow window, string name)
        {
            var host = typeof(EditorWindow).GetField("m_Parent", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(window);
            var method = typeof(EditorWindow).Assembly.GetType("UnityEditor.GUIView")
                .GetMethod("GrabPixels", BindingFlags.Instance | BindingFlags.NonPublic);
            Rect area = window.rootVisualElement.worldBound;
            float scale = EditorGUIUtility.pixelsPerPoint;
            int width = Mathf.RoundToInt(area.width * scale);
            int height = Mathf.RoundToInt(area.height * scale);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
            var render = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            try
            {
                method.Invoke(host, new object[] { render, area });
                RenderTexture.active = render;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                if (SystemInfo.graphicsUVStartsAtTop)
                {
                    var pixels = texture.GetPixels32();
                    var line = new Color32[width];
                    for (int y = 0; y < height / 2; y++)
                    {
                        int a = y * width, b = (height - y - 1) * width;
                        Array.Copy(pixels, a, line, 0, width);
                        Array.Copy(pixels, b, pixels, a, width);
                        Array.Copy(line, 0, pixels, b, width);
                    }
                    texture.SetPixels32(pixels);
                }
                texture.Apply();
                File.WriteAllBytes("Library/" + name + ".png", texture.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(render);
                Object.DestroyImmediate(texture);
            }
        }

        private static IMGUIContainer TitleFor(Component component)
        {
            var list = inspector.rootVisualElement.Q(className: "unity-inspector-editors-list");
            for (int i = 0; i < list.childCount; i++)
            {
                var editor = InspectorSurface.EditorFor(list[i]);
                if (editor && editor.target == component) return (IMGUIContainer)list[i][0];
            }
            throw new Exception("Missing header " + component);
        }

        private static ActiveEditorTracker Tracker => (ActiveEditorTracker)inspector.GetType().GetProperty("tracker").GetValue(inspector);

        private static int Visible() => Tracker.activeEditors.Select((editor, i) =>
            editor.target is Component && Tracker.GetVisible(i) == 1 ? 1 : 0).Sum();

        private static void Mouse(EventType type, Vector2 position, EventModifiers modifiers = EventModifiers.None)
        {
            inspector.SendEvent(new Event { type = type, mousePosition = position, button = 0, modifiers = modifiers, clickCount = 1 });
        }

        private static void Key(KeyCode code, EventModifiers modifiers = EventModifiers.None)
        {
            inspector.SendEvent(new Event { type = EventType.KeyDown, keyCode = code, modifiers = modifiers });
            inspector.SendEvent(new Event { type = EventType.KeyUp, keyCode = code, modifiers = modifiers });
        }

        private static Vector2 At(IMGUIContainer row) => row.worldBound.center;

        private static void Inspect()
        {
            var root = inspector.rootVisualElement;
            var bar = root.Q("unitydecorator-navigation");
            var row = TitleFor(source.GetComponent(Sample));
            Check(bar != null && bar.worldBound.yMax <= root.Q<ScrollView>().worldBound.yMin + 1, "Navigation sits above scrolling content");
            Check(row.onGUIHandler.Target is ComponentHeader, "Native title decorated");
            Check(InspectorBookmarks.instance.Count == 2, "Scene and asset in bar");
            Capture(inspector, "Inspector");
            InspectorOptions.Current.hideScript = true;
            InspectorOptions.Current.hideHelp = true;
            InspectorOptions.Current.hidePresets = true;
            InspectorOptions.instance.Persist();
            Later(() =>
            {
                var field = row.parent.Q("PropertyField:m_Script");
                Check(field != null && field.resolvedStyle.display == DisplayStyle.None, "Hide default Script field");
                Capture(inspector, "Clean");
                var button = new Vector2(row.worldBound.xMax - root.worldBound.x - 29, At(row).y);
                Mouse(EventType.MouseMove, button);
                Mouse(EventType.MouseDown, button);
                Mouse(EventType.MouseUp, button);
                Later(() =>
                {
                    Check(ComponentClipboard.Count == 1 && ComponentClipboard.Contains(source.GetComponent(Sample)),
                        "Click copy in the native titlebar");
                    Check(root.Q("unitydecorator-clipboard") != null, "Clipboard footer appears");
                    Capture(inspector, "Clipboard");
                    InspectorOptions.instance.Restore();
                    if (withoutMotion)
                    {
                        InspectorOptions.Current.animateRemoval = false;
                        InspectorOptions.Current.animateFolds = false;
                        InspectorOptions.instance.Persist();
                    }
                    Later(() =>
                    {
                        Check(field.resolvedStyle.display != DisplayStyle.None, "Restore Script field");
                        Key(KeyCode.E, EventModifiers.Control | EventModifiers.Shift);
                        Later(IsCollapsed);
                    });
                });
            });
        }

        private static void IsCollapsed()
        {
            Check(Visible() == 0, "Collapse all");
            Capture(inspector, "Collapsed");
            Key(KeyCode.E, EventModifiers.Control | EventModifiers.Shift);
            Later(() =>
            {
                Check(Visible() == 3, "Expand all");
                var point = At(TitleFor(source.GetComponent<BoxCollider>()));
                Mouse(EventType.MouseMove, point);
                Key(KeyCode.E, EventModifiers.Shift);
                Later(() =>
                {
                    Check(Visible() == 1 && Tracker.GetVisible(2) == 1, "Expand hovered component only");
                    var hovered = At(TitleFor(source.GetComponent<BoxCollider>()));
                    Mouse(EventType.MouseMove, hovered);
                    Key(KeyCode.A);
                    Check(!source.GetComponent<BoxCollider>().enabled, "A toggles hovered component");
                    Mouse(EventType.MouseMove, At(TitleFor(source.GetComponent(Sample))));
                    Key(KeyCode.X);
                    Later(() =>
                    {
                        Check(source.GetComponent(Sample), "X is inactive by default");
                        InspectorOptions.Current.deleteShortcut = true;
                        InspectorOptions.Current.confirmRemoval = false;
                        Mouse(EventType.MouseMove, hovered);
                        Key(KeyCode.X);
                        Later(CheckGuardedRemoval);
                    });

                    void CheckGuardedRemoval()
                    {
                        Check(source.GetComponent<BoxCollider>(), "X respects required components");
                        var last = At(TitleFor(source.GetComponent(Sample)));
                        Mouse(EventType.MouseMove, last);
                        Key(KeyCode.X, EventModifiers.Shift);
                        Key(KeyCode.X, EventModifiers.Control);
                        Key(KeyCode.X, EventModifiers.Alt);
                        Later(() =>
                        {
                            Check(source.GetComponent(Sample), "Modified X never removes a component");
                            Key(KeyCode.X);
                            Later(VerifyRemoval, 1.5);
                        });

                        void VerifyRemoval()
                        {
                            Check(!source.GetComponent(Sample), "X removes hovered component");
                            Undo.PerformUndo();
                            Later(Pin);
                        }
                    }
                });
            });
        }

        private static void Pin()
        {
            Check(source.GetComponent(Sample), "Undo shortcut deletion");
            var point = At(TitleFor(source.transform));
            Mouse(EventType.MouseDown, point, EventModifiers.Alt);
            Mouse(EventType.MouseUp, point, EventModifiers.Alt);
            Later(() =>
            {
                var windows = Resources.FindObjectsOfTypeAll<ComponentInspectorWindow>();
                Check(windows.Length == 1 && Mathf.Abs(windows[0].position.xMin - inspector.position.xMax) <= 2f,
                    "Use the right side when there is no space on the left");
                windows[0].Close();
                inspector.Focus();
                inspector.position = new Rect(520, 60, 470, 745);
                Later(PinClick);
            }, 0.8);
        }

        private static void PinClick()
        {
            var point = At(TitleFor(source.transform));
            Mouse(EventType.MouseMove, point);
            Mouse(EventType.MouseDown, point, EventModifiers.Alt);
            Mouse(EventType.MouseUp, point, EventModifiers.Alt);
            Later(() =>
            {
                var windows = Resources.FindObjectsOfTypeAll<ComponentInspectorWindow>();
                Check(windows.Length == 1 && windows[0].rootVisualElement.panel != null, "Alt-click opens a component");
                Note("Pin bounds " + windows[0].position + " inspector " + inspector.position);
                Check(Mathf.Abs(windows[0].position.xMax - inspector.position.xMin) <= 2f, "Temporary window opens at the left edge");
                inspector.Focus();
                Later(() =>
                {
                    Check(!windows[0], "Alt-click window closes when the Inspector regains focus");
                    CancelPin();
                });
            }, 0.8);
        }

        private static void CancelPin()
        {
            var point = At(TitleFor(source.transform));
            Mouse(EventType.MouseDown, point, EventModifiers.Alt);
            Mouse(EventType.MouseDrag, point + Vector2.up * 36, EventModifiers.Alt);
            Key(KeyCode.Escape);
            Mouse(EventType.MouseUp, point, EventModifiers.Alt);
            Later(() =>
            {
                Check(Resources.FindObjectsOfTypeAll<ComponentInspectorWindow>().Length == 0, "Escape cancels a pending pin");
                DragCollapsed();
            });
        }

        private static void DragCollapsed()
        {
            var title = TitleFor(source.transform);
            var original = title.parent.worldBound;
            Check(original.height <= title.worldBound.height + 1f, "Drag a collapsed component");
            var point = At(title);
            var next = point + new Vector2(-130, 30);
            Mouse(EventType.MouseDown, point, EventModifiers.Alt);
            Mouse(EventType.MouseDrag, next, EventModifiers.Alt);
            Later(() =>
            {
                var windows = Resources.FindObjectsOfTypeAll<ComponentInspectorWindow>();
                Check(windows.Length == 1 && windows[0].rootVisualElement.panel != null, "Collapsed component opens while dragging");
                var bounds = windows[0].position;
                Note("Collapsed " + original + " popup " + bounds);
                Check(Mathf.Abs(bounds.width - original.width) < 2 && bounds.height > original.height,
                    "Collapsed component expands at original width");
                Mouse(EventType.MouseUp, next, EventModifiers.Alt);
                windows[0].Close();
                inspector.Focus();
                Later(() =>
                {
                    Check(title.parent.worldBound.height == original.height, "Source stays collapsed");
                    PinDrag();
                });
            }, 0.8);
        }

        private static void PinDrag()
        {
            var title = TitleFor(source.GetComponent<BoxCollider>());
            var original = title.parent.worldBound;
            Check(original.height > title.worldBound.height, "Drag an expanded component");
            var point = new Vector2(title.worldBound.xMax - 115, title.worldBound.center.y);
            var grab = point - original.position;
            var first = point + new Vector2(-65, 24);
            var next = first + new Vector2(-184, 12);
            Mouse(EventType.MouseMove, point);
            Mouse(EventType.MouseDown, point, EventModifiers.Alt);
            Mouse(EventType.MouseDrag, first, EventModifiers.Alt);
            Later(() =>
            {
                var windows = Resources.FindObjectsOfTypeAll<ComponentInspectorWindow>();
                Check(windows.Length == 1 && windows[0].rootVisualElement.panel != null, "Window visible before release");
                var window = windows[0];
                void CheckBounds(Vector2 pointer)
                {
                    var bounds = window.position;
                    Note("Source " + original + " popup " + bounds + " grab " + grab);
                    Check(Vector2.Distance(bounds.size, original.size) < 2f, "Dragged window matches the full component size");
                    Check(Vector2.Distance(bounds.position + grab, inspector.position.position + pointer) < 2f,
                        "The original title grab point stays under the pointer");
                }
                CheckBounds(first);
                Mouse(EventType.MouseDrag, next, EventModifiers.Alt);
                Later(() =>
                {
                    CheckBounds(next);
                    Mouse(EventType.MouseUp, next, EventModifiers.Alt);
                    Later(() =>
                    {
                        CheckBounds(next);
                        Pinned();
                    });
                });
            }, 0.8);
        }

        private static void Pinned()
        {
            var windows = Resources.FindObjectsOfTypeAll<ComponentInspectorWindow>();
            Check(windows.Length == 1, "Release keeps a single pinned window");
            Capture(windows[0], "Pinned");
            Selection.activeGameObject = target;
            Later(() =>
            {
                Check(windows[0], "Pinned editor survives selection change");
                windows[0].Close();
                var bar = inspector.rootVisualElement.Q("unitydecorator-navigation");
                Click(new Vector2(bar.worldBound.x + 13, bar.worldBound.center.y));
                Later(() =>
                {
                    Check(Selection.activeGameObject == source, "History back");
                    Click(new Vector2(bar.worldBound.x + 35, bar.worldBound.center.y));
                    Later(() =>
                    {
                        Check(Selection.activeGameObject == target, "History forward");
                        InspectorOptions.Current.navigation = false;
                        InspectorOptions.instance.Persist();
                        Later(() =>
                        {
                            Check(inspector.rootVisualElement.Q("unitydecorator-navigation") == null, "Remove the navigation bar");
                            InspectorOptions.instance.Restore();
                            Note("PASS UI checks");
                            Exit(0);
                        });
                    });
                });
            });

        }

        private static void Exit(int status)
        {
            if (SessionState.GetInt(Step, 0) != 0)
                EditorSettings.enterPlayModeOptionsEnabled = false;
            SessionState.EraseInt(Step);
            EditorApplication.Exit(status);
        }

        private static void Later(Action callback, double delay = 0.4)
        {
            stage = callback;
            ready = EditorApplication.timeSinceStartup + delay;
            EditorApplication.update -= Pump;
            EditorApplication.update += Pump;
        }

        private static void Pump()
        {
            if (EditorApplication.timeSinceStartup < ready) return;
            EditorApplication.update -= Pump;
            try { stage(); }
            catch (Exception error)
            {
                Note("FAIL " + error);
                Exit(1);
            }
        }
    }
}

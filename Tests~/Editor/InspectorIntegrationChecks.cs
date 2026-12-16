using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace VRCLearn.InspectorDecorator.Editor
{
    public static partial class InspectorDecoratorChecks
    {
        public static void RunIntegration()
        {
            AssertDisposable();
            var tasks = Exercise();
            Later(Next);
            void Next()
            {
                if (tasks.MoveNext()) Later(Next, (double)tasks.Current);
                else
                {
                    Note("PASS integration checks");
                    Exit(0);
                }
            }
        }

        private static void Click(Vector2 point)
        {
            Mouse(EventType.MouseMove, point);
            Mouse(EventType.MouseDown, point);
            Mouse(EventType.MouseUp, point);
        }

        private static void ButtonFor(Component item, int slot)
        {
            var header = TitleFor(item);
            Click(new Vector2(header.worldBound.xMax - 32 - 20 * slot, header.worldBound.center.y));
        }

        private static IEnumerator Exercise()
        {
            var sample = Setup();
            var box = source.GetComponent<BoxCollider>();
            InspectorOptions.instance.Restore();
            var settings = InspectorOptions.Current;
            settings.deleteShortcut = true;
            settings.confirmRemoval = false;
            settings.hidePresets = settings.hideHelp = settings.hideScript = true;
            InspectorOptions.instance.Persist();
            var bookmarks = InspectorBookmarks.instance;
            while (bookmarks.Count != 0) bookmarks.Remove(bookmarks[0]);
            bookmarks.Add(new Object[] { source, target, AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/InspectorSample.cs") }, 0);
            inspector = (EditorWindow)ScriptableObject.CreateInstance(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.InspectorWindow"));
            inspector.ShowUtility();
            inspector.position = new Rect(40, 60, 464, 740);
            Selection.activeGameObject = source;
            inspector.Focus();
            yield return 2.0;
            var root = inspector.rootVisualElement;
            for (int i = 1; i < Tracker.activeEditors.Length; i++) Tracker.SetVisible(i, 1);
            inspector.Repaint();
            yield return 0.55;
            var speed = root.Q("PropertyField:speed");
            Check(speed != null && speed.worldBound.height > 0, "Standard script field is visible");
            float initialWidth = speed.worldBound.width;
            Mouse(EventType.MouseMove, speed.worldBound.center);
            yield return 0.35;
            var reset = root.Q("unitydecorator-field-reset");
            Check(reset != null && Mathf.Approximately(speed.worldBound.width, initialWidth),
                "Field reset appears without moving the input");
            Capture(inspector, "FieldReset");
            Click(reset.worldBound.center);
            yield return 0.35;
            Check(Read<float>(sample, "speed") == 2.25f && Read<Transform>(sample, "origin") == source.transform,
                "One click resets only the hovered field");
            Undo.PerformUndo();
            yield return 0.35;
            Check(Read<float>(sample, "speed") == 8.5f, "Undo reset");
            var lockState = inspector.GetType().GetProperty("isLocked");
            lockState.SetValue(inspector, true);
            Selection.activeGameObject = target;
            yield return 0.7;
            Check(Tracker.activeEditors[0].target == source, "Locked window remains on its own target");
            var spot = At(TitleFor(box));
            Mouse(EventType.MouseMove, spot);
            Key(KeyCode.A);
            Check(!box.enabled && Selection.activeGameObject == target, "Shortcut respects inspector lock");
            Key(KeyCode.A);
            var input = new TextField();
            root.Add(input);
            input.Focus();
            yield return 0.3;
            Mouse(EventType.MouseMove, At(TitleFor(sample)));
            Key(KeyCode.X);
            Mouse(EventType.MouseMove, At(TitleFor(box)));
            Key(KeyCode.A);
            yield return 0.9;
            Check(sample && box.enabled, "Typing never toggles or removes components");
            input.Blur();
            input.RemoveFromHierarchy();
            inspector.Focus();
            yield return 0.35;
            ButtonFor(box, 0);
            ButtonFor(sample, 0);
            yield return 0.5;
            Check(ComponentClipboard.Count == 2 && ComponentClipboard.Contains(box) &&
                ComponentClipboard.Contains(sample), "Queue two components via real copy buttons");
            Capture(inspector, "MultiCopy");
            lockState.SetValue(inspector, false);
            Selection.activeGameObject = source;
            yield return 0.4;
            Selection.activeGameObject = target;
            yield return 0.65;
            var footer = root.Q("unitydecorator-clipboard");
            var add = root.Q(className: "unity-inspector-add-component-button");
            Check(footer != null && footer.worldBound.yMin >= add.worldBound.yMax - 1, "Paste row below Add Component");
            Capture(inspector, "PasteNew");
            Click(footer.Q<Button>().worldBound.center);
            yield return 0.75;
            var copy = target.GetComponent(Sample);
            Check(copy && target.GetComponent<BoxCollider>() && Read<Transform>(copy, "origin") == target.transform,
                "Paste both with a single footer click");
            Set(copy, "speed", 47f);
            yield return 0.3;
            Capture(inspector, "PasteValues");
            ButtonFor(copy, 1);
            yield return 0.7;
            Check(Read<float>(copy, "speed") == 8.5f, "Paste values from matching title button");
            Click(root.Q("unitydecorator-clipboard")[1].worldBound.center);
            yield return 0.55;
            Check(ComponentClipboard.Count == 0 && root.Q("unitydecorator-clipboard") == null, "Clear clipboard from footer");
            Selection.objects = new Object[] { source, target };
            Tracker.RebuildIfNecessary();
            yield return 0.7;
            Check(Selection.count == 2 && Tracker.activeEditors[0].targets.Length == 2,
                "Multi-selection reaches Unity's native tracker");
            var group = TitleFor(Tracker.activeEditors[1].target as Component);
            Check(!(group.onGUIHandler.Target is ComponentHeader), "Keep native multi-object editing");
            var bar = root.Q("unitydecorator-navigation");
            Check(!settings.showBookmarkNames, "Bookmarks default to icons");
            float start = bar.worldBound.xMax;
            Click(new Vector2(start - 2.5f * 22, bar.worldBound.center.y));
            Tracker.RebuildIfNecessary();
            yield return 0.55;
            Check(Selection.count == 1 && Tracker.activeEditors[0].target == source, "Bookmark selects just its target");
            settings.showBookmarkNames = true;
            InspectorOptions.instance.Persist();
            inspector.position = new Rect(40, 60, 275, 740);
            var longName = new GameObject("Bookmark extending beyond the toolbar");
            bookmarks.Add(new Object[] { longName }, bookmarks.Count);
            yield return 0.6;
            Click(new Vector2(bar.worldBound.xMax - 12, bar.worldBound.center.y));
            yield return 0.6;
            var overflow = EditorWindow.focusedWindow;
            Check(overflow && overflow.GetType().DeclaringType == typeof(InspectorNavigation),
                "Narrow bar opens the bookmark search popup");
            overflow.SendEvent(new Event { type = EventType.MouseDown, button = 2, mousePosition = new Vector2(80, 38) });
            yield return 0.2;
            Check(overflow && bookmarks.Count == 3 && bookmarks[0].Resolve() == target && source,
                "Middle click removes only the bookmark in overflow");
            Undo.PerformUndo();
            yield return 0.2;
            Check(bookmarks.Count == 4 && bookmarks[0].Resolve() == source, "Undo restores the overflow bookmark");
            overflow.Close();
            inspector.Focus();
            bookmarks.Remove(bookmarks[3]);
            Object.DestroyImmediate(longName);
            inspector.position = new Rect(40, 60, 464, 740);
            yield return 0.5;
            settings.minimal = true;
            InspectorOptions.instance.Persist();
            Mouse(EventType.MouseMove, root.worldBound.center + Vector2.up * 290);
            yield return 0.5;
            Capture(inspector, "Minimal");
            Mouse(EventType.MouseMove, At(TitleFor(sample)));
            yield return 0.45;
            Capture(inspector, "Hover");
            InspectorOptions.instance.Restore();
            Check(bookmarks.Count == 3, "Restoring settings keeps bookmarks");
            inspector.Close();
            yield return 0.4;
            var preview = ScriptableObject.CreateInstance<PreferencesPreview>();
            preview.ShowUtility();
            preview.position = new Rect(80, 80, 490, 415);
            yield return 0.6;
            Capture(preview, "General");
            preview.Page(1);
            yield return 0.35;
            Capture(preview, "Visual");
            preview.Page(2);
            yield return 0.35;
            Capture(preview, "Shortcuts");
            preview.Close();
        }

        private sealed class PreferencesPreview : EditorWindow
        {
            private SettingsProvider provider;
            public void Page(int index)
            {
                var panel = typeof(InspectorDecoratorPreferences).GetField("Panel", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
                panel.GetType().GetField("page", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(panel, index);
                Repaint();
            }

            private void OnGUI()
            {
                provider ??= InspectorDecoratorPreferences.Provider();
                provider.guiHandler("");
            }
        }
    }
}

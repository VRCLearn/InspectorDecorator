// Copyright (c) 2026 VRCLearn.
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using Bookmark = VRCLearn.InspectorDecorator.Editor.InspectorBookmarks.Bookmark;
using static VRCLearn.InspectorDecorator.Editor.SettingsLocalization;

namespace VRCLearn.InspectorDecorator.Editor
{
    // Resolve optional editor packages once per domain, without assembly references.
    internal static class BookmarkBackground
    {
        private static readonly Func<GameObject, Color?> Background;
        internal static readonly Action<Rect, Texture, string> FolderIcon;

        static BookmarkBackground()
        {
            const string hd = "VRCLearn.HierarchyDecorator.Editor";
            const string pd = "VRCLearn.ProjectDecorator.Editor";
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
            var objects = Type.GetType($"{hd}.ObjectBookmarks, {hd}");
            var folders = Type.GetType($"{pd}.FolderBookmarks, {pd}");
            Background = objects?.GetMethod("Background", flags)?.CreateDelegate(typeof(Func<GameObject, Color?>)) as Func<GameObject, Color?>;
            FolderIcon = folders?.GetMethod("DrawIcon", flags)?.CreateDelegate(typeof(Action<Rect, Texture, string>)) as Action<Rect, Texture, string>;
            Watch(hd, "HierarchyDecoratorData");
            Watch(hd, "HierarchyPreferences");
            Watch(pd, "ProjectDecoratorData");
            Watch(pd, "ProjectDecoratorSettings");

            void Watch(string assembly, string name)
            {
                var type = Type.GetType($"{assembly}.{name}, {assembly}");
                var changed = type?.GetEvent("Changed", flags);
                if (changed?.EventHandlerType == typeof(Action))
                    changed.GetAddMethod(true)?.Invoke(null, new object[] { (Action)InspectorWindows.Invalidate });
            }
        }

        internal static Color? For(Object target) =>
            target is GameObject obj && obj && !EditorUtility.IsPersistent(obj) ? Background?.Invoke(obj) : null;
    }

    [InitializeOnLoad]
    internal static class SelectionHistory
    {
        private const int Limit = 100;
        private static readonly List<Object[]> Visits = new List<Object[]>();
        private static int cursor = -1;
        private static bool navigating;

        static SelectionHistory()
        {
            Selection.selectionChanged += Record;
        }

        // Unity may defer selectionChanged until the next Inspector rebuild.
        // Capture the live selection before evaluating a navigation gesture.
        internal static void Record()
        {
            if (navigating || !InspectorOptions.Current.navigation) return;
            Object[] selection = Selection.objects;
            if (selection.Length == 0) return;
            if (cursor >= 0 && Same(Visits[cursor], selection)) return;
            Visits.RemoveRange(cursor + 1, Visits.Count - cursor - 1);
            if (Visits.Count == Limit) Visits.RemoveAt(0);
            Visits.Add(selection);
            cursor = Visits.Count - 1;
        }

        private static bool Same(Object[] a, Object[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i]) return false;
            return true;
        }

        internal static int Find(int direction)
        {
            for (int i = cursor + direction; i >= 0 && i < Visits.Count; i += direction)
                if (Array.Exists(Visits[i], o => o)) return i;
            return -1;
        }

        internal static void Step(int direction)
        {
            int next = Find(direction);
            if (next < 0) return;
            cursor = next;
            navigating = true;
            try
            {
                Selection.objects = Array.FindAll(Visits[cursor], o => o);
                Visits[cursor] = Selection.objects;
            }
            finally { navigating = false; }
        }
    }

    internal sealed class InspectorNavigation
    {
        private const float ButtonWidth = 22f;
        private const float OverflowWidth = 24f;
        private const float MaxWidth = 160f;
        internal readonly IMGUIContainer Bar;
        private readonly List<Entry> entries = new List<Entry>();
        private Bookmark pressed;
        private Vector2 down;
        private int drop = -1;
        private int pressedControl;
        private readonly GUIContent iconTooltip = new GUIContent();
        private bool reordering;
        private GUIStyle label;
        private static GUIStyle buttonStyle;

        private sealed class Entry
        {
            internal Bookmark item;
            internal Object target;
            internal Texture icon;
            internal string folder;
            internal GUIContent name;
            internal float width;
        }

        internal InspectorNavigation()
        {
            SelectionHistory.Record();
            Bar = new IMGUIContainer(Draw) { name = "unitydecorator-navigation", focusable = false };
            Bar.style.height = EditorGUIUtility.singleLineHeight + 2;
            Bar.style.flexShrink = 0;
            Bar.RegisterCallback<DragLeaveEvent>(_ => { drop = -1; Bar.MarkDirtyRepaint(); });
            Bar.RegisterCallback<MouseMoveEvent>(_ => Bar.MarkDirtyRepaint());
            Bar.RegisterCallback<MouseLeaveEvent>(_ => Bar.MarkDirtyRepaint());
        }

        private static string Location(Object target)
        {
            if (!(target is GameObject obj) || EditorUtility.IsPersistent(obj))
                return AssetDatabase.GetAssetPath(target);
            string path = obj.name;
            for (var parent = obj.transform.parent; parent; parent = parent.parent)
                path = parent.name + "/" + path;
            return obj.scene.name + "/" + path;
        }

        private bool dirty = true;
        internal void Invalidate()
        {
            dirty = true;
            Bar.MarkDirtyRepaint();
        }

        private void Refresh()
        {
            if (!dirty) return;
            dirty = false;
            label = new GUIStyle(EditorStyles.label)
            {
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip,
                padding = new RectOffset()
            };
            entries.Clear();
            var store = InspectorBookmarks.instance;
            for (int i = 0; i < store.Count; i++)
            {
                var item = store[i];
                var target = item.Resolve();
                var name = new GUIContent(target ? target.name : item.label,
                    target ? Location(target) : item.label + "\n" + Text("Object unavailable"));
                Texture icon = target ? EditorGUIUtility.GetIconForObject(target) : null;
                if (!icon && target) icon = AssetPreview.GetMiniThumbnail(target);
                entries.Add(new Entry
                {
                    item = item, target = target, name = name,
                    folder = target is DefaultAsset && target && AssetDatabase.IsValidFolder(name.tooltip)
                        ? AssetDatabase.AssetPathToGUID(name.tooltip) : null,
                    icon = icon ? icon : EditorGUIUtility.IconContent("console.warnicon.sml").image,
                    width = InspectorOptions.Current.showBookmarkNames ? Mathf.Min(MaxWidth, Mathf.Ceil(label.CalcSize(name).x) + 32f) : 22f
                });
            }
        }

        private void Draw()
        {
            var rect = Bar.contentRect;
            if (rect.width < 2 * ButtonWidth || rect.height <= 0) return;
            var e = Event.current;
            if (e.type == EventType.MouseDown) SelectionHistory.Record();
            if (e.type == EventType.Repaint)
                EditorStyles.toolbar.Draw(rect, false, false, false, false);
            Arrow(new Rect(0, 0, ButtonWidth, rect.height), -1, "tab_prev", "Back");
            Arrow(new Rect(ButtonWidth, 0, ButtonWidth, rect.height), 1, "tab_next", "Forward");
            rect.xMin += 2 * ButtonWidth;
            DrawBookmarks(rect);
            if (e.type == EventType.ContextClick && rect.Contains(e.mousePosition))
            {
                ShowMenu();
                e.Use();
            }
        }

        private static void Arrow(Rect area, int direction, string icon, string hint)
        {
            using (new EditorGUI.DisabledScope(SelectionHistory.Find(direction) < 0))
                if (Button(area, new GUIContent(EditorGUIUtility.IconContent(icon).image, Text(hint))))
                    SelectionHistory.Step(direction);
        }


        private static bool Button(Rect rect, GUIContent content)
        {
            if (Event.current.type == EventType.Repaint && rect.Contains(Event.current.mousePosition))
                Highlight(rect, false);
            buttonStyle ??= new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleCenter, padding = new RectOffset() };
            return GUI.Button(rect, content, buttonStyle);
        }

        private static void Highlight(Rect rect, bool active)
        {
            var tint = EditorGUIUtility.isProSkin ? Color.white : Color.black;
            tint.a = active ? 0.15f : 0.08f;
            GUI.DrawTexture(new Rect(rect.x + 1, rect.y + 2, rect.width - 2, rect.height - 4),
                EditorGUIUtility.whiteTexture, ScaleMode.StretchToFill, true, 0, tint, 0, 4);
        }

        private void DrawBookmarks(Rect area)
        {
            Refresh();
            int count = 0;
            float width = 0;
            foreach (Entry entry in entries)
            {
                float reserved = count + 1 < entries.Count ? OverflowWidth : 0;
                if (width + entry.width + reserved > area.width)
                    break;
                width += entry.width;
                count++;
            }

            if (count < entries.Count && area.width >= OverflowWidth)
            {
                area.xMax -= OverflowWidth;
                var more = new Rect(area.xMax, area.y, OverflowWidth, area.height);
                if (Button(more, Content("»", "More Bookmarks")))
                {
                    Vector2 anchor = GUIUtility.GUIToScreenPoint(new Vector2(more.xMax, more.yMax));
                    EditorApplication.update += Open;
                    void Open()
                    {
                        EditorApplication.update -= Open;
                        if (Bar.panel != null) Overflow.Open(this, anchor);
                    }
                }
            }

            Event evt = Event.current;
            float start = area.xMax - width;
            float x = start;
            int gap = 0;
            for (int i = 0; i < count; i++)
            {
                Entry entry = entries[i];
                var rect = new Rect(x, area.y, entry.width, area.height);
                if (evt.mousePosition.x > rect.center.x)
                    gap = i + 1;
                DrawEntry(entry, rect);
                HandleEntry(entry, rect);
                x += entry.width;
            }
            if (pressed != null)
            {
                // A pressed entry can move into overflow before the pointer is released.
                bool captured = GUIUtility.hotControl == pressedControl;
                drop = reordering && area.Contains(evt.mousePosition) ? gap : -1;
                if (!captured || evt.rawType == EventType.MouseUp || evt.type == EventType.Ignore ||
                    (evt.type == EventType.KeyDown && evt.keyCode == KeyCode.Escape))
                {
                    if (captured && evt.type == EventType.MouseUp && evt.button == 0 && drop >= 0)
                        InspectorBookmarks.instance.Move(pressed, gap);
                    if (captured) GUIUtility.hotControl = 0;
                    pressed = null;
                    reordering = false;
                    drop = -1;
                    if (captured && evt.type != EventType.Ignore && evt.type != EventType.Used)
                        evt.Use();
                }
                if (evt.rawType == EventType.MouseDrag)
                    Bar.MarkDirtyRepaint();
            }
            else
                HandleDrop(area, gap);
            if (evt.type == EventType.Repaint && drop >= 0)
            {
                float marker = start;
                for (int i = 0; i < Mathf.Min(count, drop); i++)
                    marker += entries[i].width;
                EditorGUI.DrawRect(new Rect(marker - 1, area.y + 2, 2, area.height - 4), new Color(0.3f, 0.65f, 1f));
            }
        }

        private void DrawEntry(Entry entry, Rect rect)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (BookmarkBackground.For(entry.target) is Color background)
                EditorGUI.DrawRect(rect, background);
            bool active = entry.target && entry.target == Selection.activeObject;
            if (active || rect.Contains(Event.current.mousePosition))
                Highlight(rect, active);
            var icon = new Rect(rect.x + (rect.width == 22f ? 3 : 6), rect.center.y - 8, 16, 16);
            if (entry.folder != null && BookmarkBackground.FolderIcon != null)
                BookmarkBackground.FolderIcon(icon, entry.icon, entry.folder);
            else if (entry.icon)
                GUI.DrawTexture(icon, entry.icon, ScaleMode.ScaleToFit);
            if (rect.width == 22f)
            {
                iconTooltip.tooltip = entry.name.tooltip;
                GUI.Label(rect, iconTooltip, GUIStyle.none);
                return;
            }
            rect.xMin += 26;
            rect.xMax -= 5;
            GUI.Label(rect, entry.name, label);
        }

        private void ShowEntryMenu(Entry entry)
        {
            var menu = new GenericMenu();
            if (entry.target)
                menu.AddItem(Content("Reveal Bookmark"), false, entry.item.Open);
            menu.AddItem(Content("Move to Front"), false, () => InspectorBookmarks.instance.Move(entry.item, 0));
            menu.AddItem(Content("Remove Bookmark"), false, () => InspectorBookmarks.instance.Remove(entry.item));
            menu.ShowAsContext();
        }

        private void HandleEntry(Entry entry, Rect rect)
        {
            var evt = Event.current;
            int id = GUIUtility.GetControlID(entry.item.GetHashCode(), FocusType.Passive, rect);
            bool inside = rect.Contains(evt.mousePosition);
            if (evt.type == EventType.ContextClick && inside)
            {
                ShowEntryMenu(entry);
                evt.Use();
            }
            else if (evt.type == EventType.MouseDown && inside && evt.button == 2)
            {
                InspectorBookmarks.instance.Remove(entry.item);
                evt.Use();
            }
            else if (evt.type == EventType.MouseDown && inside && evt.button == 0)
            {
                pressedControl = id;
                GUIUtility.hotControl = id;
                pressed = entry.item;
                down = evt.mousePosition;
                evt.Use();
            }
            else if (GUIUtility.hotControl == id && pressed == entry.item)
            {
                if (evt.type == EventType.MouseDrag && (evt.mousePosition - down).sqrMagnitude > 16)
                {
                    reordering = true;
                    evt.Use();
                }
                else if (!reordering && evt.type == EventType.MouseUp && evt.button == 0)
                {
                    GUIUtility.hotControl = 0;
                    pressed = null;
                    if (inside) entry.item.Open();
                    evt.Use();
                }
            }
        }

        private void HandleDrop(Rect area, int gap)
        {
            var evt = Event.current;
            if (evt.type == EventType.DragExited || evt.type == EventType.MouseLeaveWindow) drop = -1;
            if (evt.type != EventType.DragUpdated && evt.type != EventType.DragPerform) return;
            drop = -1;
            if (!area.Contains(evt.mousePosition)) return;
            var objects = DragAndDrop.objectReferences;
            bool accepted = Array.Exists(objects, obj =>
            {
                Object candidate = InspectorBookmarks.Candidate(obj);
                return candidate && !entries.Exists(entry => entry.target == candidate);
            });
            DragAndDrop.visualMode = accepted ? DragAndDropVisualMode.Link : DragAndDropVisualMode.Rejected;
            if (accepted && evt.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();
                InspectorBookmarks.instance.Add(objects, gap);
            }
            else if (accepted) drop = gap;
            Bar.MarkDirtyRepaint();
            evt.Use();
        }


        private static void ShowMenu()
        {
            var store = InspectorBookmarks.instance;
            var menu = new GenericMenu { allowDuplicateNames = true };
            var selected = Selection.objects;
            if (Array.Exists(selected, o => InspectorBookmarks.Candidate(o)))
                menu.AddItem(Content("Add Bookmark"), false, () => store.Add(selected, store.Count));
            else menu.AddDisabledItem(Content("Add Bookmark"));
            if (store.Count > 0) menu.AddSeparator("");
            for (int i = 0; i < store.Count; i++)
            {
                Bookmark item = store[i];
                var target = item.Resolve();
                string label = (target ? target.name : item.label).Replace('/', '∕');
                menu.AddItem(new GUIContent(label), target && target == Selection.activeObject, item.Open);
                menu.AddItem(new GUIContent(Text("Remove Bookmark") + "/" + label), false, () => store.Remove(item));
                menu.AddItem(new GUIContent(Text("Move to Front") + "/" + label), false, () => store.Move(item, 0));
            }
            menu.ShowAsContext();
        }

        private sealed class Overflow : EditorWindow
        {
            private InspectorNavigation owner;
            private SearchField search;
            private readonly List<Entry> visible = new List<Entry>();
            private string filter = string.Empty;
            private Vector2 scroll;

            internal static void Open(InspectorNavigation owner, Vector2 anchor)
            {
                var popup = CreateInstance<Overflow>();
                popup.hideFlags = HideFlags.DontSave;
                popup.search = new SearchField();
                popup.owner = owner;
                popup.wantsMouseMove = true;
                var size = new Vector2(280, Mathf.Min(320, 32 + owner.entries.Count * 22));
                popup.minSize = popup.maxSize = size;
                anchor.x -= size.x;
                var desktop = UnityEditorInternal.InternalEditorUtility.GetBoundsOfDesktopAtPoint(anchor);
                anchor.x = Mathf.Clamp(anchor.x, desktop.xMin, Mathf.Max(desktop.xMin, desktop.xMax - size.x));
                anchor.y = Mathf.Clamp(anchor.y, desktop.yMin, Mathf.Max(desktop.yMin, desktop.yMax - size.y));
                popup.position = new Rect(anchor, size);
                popup.ShowPopup();
                popup.Focus();
                popup.search.SetFocus();
            }

            private void OnLostFocus()
            {
                EditorApplication.delayCall += () =>
                {
                    if (this != null && focusedWindow != this)
                        Close();
                };
            }

            private void FinishSearch()
            {
                GUIUtility.keyboardControl = 0;
                EditorGUIUtility.editingTextField = false;
                Close();
            }

            private void OnGUI()
            {
                if (owner == null || (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape))
                {
                    FinishSearch();
                    return;
                }
                if (Event.current.type == EventType.MouseMove)
                    Repaint();
                Rect rect = new Rect(Vector2.zero, position.size);
                owner.Refresh();
                string next = search.OnGUI(new Rect(6, 5, rect.width - 12, 18), filter);
                if (filter != next)
                {
                    filter = next;
                    scroll = Vector2.zero;
                }
                Rect viewport = new Rect(2, 27, rect.width - 4, rect.height - 29);
                visible.Clear();
                foreach (Entry entry in owner.entries)
                    if (entry.name.text.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        entry.name.tooltip.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                        visible.Add(entry);
                if (visible.Count == 0)
                {
                    GUI.Label(viewport, Text("No matching bookmarks"), EditorStyles.centeredGreyMiniLabel);
                    return;
                }
                var content = new Rect(0, 0, viewport.width - 16, visible.Count * 22);
                Event evt = Event.current;
                bool remove = evt.type == EventType.MouseDown && evt.button == 2 && viewport.Contains(evt.mousePosition);
                scroll = GUI.BeginScrollView(viewport, scroll, content);
                for (int i = 0; i < visible.Count; i++)
                {
                    Entry entry = visible[i];
                    Rect row = new Rect(0, i * 22, content.width - 22, 22);
                    owner.DrawEntry(entry, row);
                    bool middleClick = remove && row.Contains(evt.mousePosition);
                    if (middleClick) evt.Use();
                    if (GUI.Button(row, GUIContent.none, GUIStyle.none) && entry.target != null)
                    {
                        GUI.EndScrollView();
                        FinishSearch();
                        entry.item.Open();
                        return;
                    }
                    if (middleClick || Button(new Rect(row.xMax, row.y, 22, 22), SettingsLocalization.Content("×", "Remove Bookmark")))
                    {
                        InspectorBookmarks.instance.Remove(entry.item);
                        owner.Invalidate();
                        Repaint();
                    }
                }
                GUI.EndScrollView();
            }
        }
    }
}

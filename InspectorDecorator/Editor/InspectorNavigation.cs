// Copyright (c) 2026 VRCLearn.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using Bookmark = VRCLearn.InspectorDecorator.Editor.InspectorBookmarks.Bookmark;
using static VRCLearn.InspectorDecorator.Editor.SettingsLocalization;

namespace VRCLearn.InspectorDecorator.Editor
{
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
        private const float Cell = 22;
        private const string DragKey = "VRCLearn.InspectorDecorator.Bookmark";
        internal readonly IMGUIContainer Bar;
        private Bookmark pressed;
        private Vector2 down;
        private int drop = -1;

        internal InspectorNavigation()
        {
            SelectionHistory.Record();
            Bar = new IMGUIContainer(Draw) { name = "unitydecorator-navigation", focusable = false };
            Bar.style.height = 23;
            Bar.style.flexShrink = 0;
        }

        private void Draw()
        {
            var rect = new Rect(0, 0, Bar.contentRect.width, 23);
            if (rect.width < 1) return;
            var store = InspectorBookmarks.instance;
            if (Event.current.type == EventType.MouseDown) SelectionHistory.Record();
            GUI.Box(rect, GUIContent.none, EditorStyles.toolbar);
            Arrow(2, -1, "tab_prev", "Back");
            Arrow(24, 1, "tab_next", "Forward");

            int capacity = Mathf.Max(1, (int)((rect.width - 54) / Cell));
            bool overflow = store.Count > capacity;
            int count = overflow ? capacity - 1 : store.Count;
            float start = rect.xMax - 5 - (count + (overflow ? 1 : 0)) * Cell;
            if (store.Count == 0)
                GUI.Label(new Rect(51, 1, Mathf.Max(0, rect.width - 55), 20), Text("Drag here to bookmark"), EditorStyles.centeredGreyMiniLabel);

            for (int i = 0; i < count; i++)
                DrawItem(new Rect(start + i * Cell, 0, Cell, 22), store[i]);
            if (overflow)
            {
                var more = new Rect(start + count * Cell, 0, Cell, 22);
                if (GUI.Button(more, Content("…", "More Bookmarks"), EditorStyles.toolbarButton))
                    ShowMenu(count);
            }

            Event e = Event.current;
            if (e.type == EventType.ContextClick && rect.Contains(e.mousePosition))
            {
                ShowMenu(0);
                e.Use();
            }
            if (e.rawType == EventType.MouseUp) pressed = null;
            if (e.type == EventType.DragExited || e.type == EventType.MouseLeaveWindow)
            {
                drop = -1;
                Bar.MarkDirtyRepaint();
            }
            if ((e.type == EventType.DragUpdated || e.type == EventType.DragPerform) && rect.Contains(e.mousePosition))
            {
                var moving = DragAndDrop.GetGenericData(DragKey) as Bookmark;
                var objects = DragAndDrop.objectReferences;
                if (moving == null && !Array.Exists(objects, o => InspectorBookmarks.Candidate(o))) return;
                drop = Mathf.Clamp(Mathf.RoundToInt((e.mousePosition.x - start) / Cell), 0, count);
                DragAndDrop.visualMode = moving == null ? DragAndDropVisualMode.Copy : DragAndDropVisualMode.Move;
                if (e.type == EventType.DragPerform)
                {
                    DragAndDrop.AcceptDrag();
                    if (moving != null) store.Move(moving, drop);
                    else store.Add(objects, drop);
                    drop = -1;
                }
                Bar.MarkDirtyRepaint();
                e.Use();
            }
            if (drop >= 0)
                EditorGUI.DrawRect(new Rect(start + drop * Cell - 1, 3, 2, 17), UnityDecoratorHome.Inspector);
        }

        private static void Arrow(float x, int direction, string icon, string hint)
        {
            using (new EditorGUI.DisabledScope(SelectionHistory.Find(direction) < 0))
            {
                var area = new Rect(x, 0, Cell, 22);
                if (GUI.Button(area, new GUIContent(EditorGUIUtility.IconContent(icon).image, Text(hint)), EditorStyles.toolbarButton))
                    SelectionHistory.Step(direction);
            }
        }

        private void DrawItem(Rect area, Bookmark item)
        {
            Object target = item.Resolve();
            var e = Event.current;
            bool inside = area.Contains(e.mousePosition);
            if (target && target == Selection.activeObject)
                EditorGUI.DrawRect(new Rect(area.x + 2, area.yMax - 2, Cell - 4, 2), UnityDecoratorHome.Inspector);
            if (inside) EditorGUI.DrawRect(area, new Color(1, 1, 1, 0.09f));

            Texture icon = target ? EditorGUIUtility.GetIconForObject(target) : null;
            if (!icon && target) icon = AssetPreview.GetMiniThumbnail(target);
            if (!icon) icon = EditorGUIUtility.IconContent("console.warnicon.sml").image;
            string label = target ? target.name : item.label + " · " + Text("Object unavailable");
            GUI.Label(new Rect(area.x + 3, area.y + 3, 16, 16), new GUIContent(icon, label), GUIStyle.none);
            if (e.type == EventType.MouseDown && inside && e.button == 0)
            {
                pressed = item;
                down = e.mousePosition;
                e.Use();
            }
            if (e.type == EventType.MouseDrag && pressed == item && (down - e.mousePosition).sqrMagnitude >= 16)
            {
                DragAndDrop.PrepareStartDrag();
                DragAndDrop.objectReferences = target ? new[] { target } : Array.Empty<Object>();
                DragAndDrop.SetGenericData(DragKey, item);
                DragAndDrop.StartDrag(label);
                pressed = null;
                e.Use();
            }
            if (e.type == EventType.MouseUp && inside && pressed == item && e.button == 0)
            {
                pressed = null;
                item.Open();
                e.Use();
            }
            if (e.type == EventType.ContextClick && inside)
            {
                var menu = new GenericMenu();
                menu.AddItem(Content("Remove Bookmark"), false, () => InspectorBookmarks.instance.Remove(item));
                menu.ShowAsContext();
                e.Use();
            }
        }

        private static void ShowMenu(int first)
        {
            var store = InspectorBookmarks.instance;
            var menu = new GenericMenu { allowDuplicateNames = true };
            var selected = Selection.objects;
            if (Array.Exists(selected, o => InspectorBookmarks.Candidate(o)))
                menu.AddItem(Content("Add Bookmark"), false, () => store.Add(selected, store.Count));
            else menu.AddDisabledItem(Content("Add Bookmark"));
            if (first < store.Count) menu.AddSeparator("");
            for (int i = first; i < store.Count; i++)
            {
                Bookmark item = store[i];
                var target = item.Resolve();
                string label = (target ? target.name : item.label).Replace('/', '∕');
                menu.AddItem(new GUIContent(label), target && target == Selection.activeObject, item.Open);
                menu.AddItem(new GUIContent(Text("Remove Bookmark") + "/" + label), false, () => store.Remove(item));
                if (first > 0)
                    menu.AddItem(new GUIContent(Text("Move to Front") + "/" + label), false, () => store.Move(item, 0));
            }
            menu.ShowAsContext();
        }
    }
}

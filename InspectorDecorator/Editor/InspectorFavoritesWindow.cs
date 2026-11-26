// Adapted from HierarchyDecorator scene chooser. Copyright (c) 2020 - 2024 Damian Slocombe.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InspectorDecorator.Editor
{
    internal sealed class InspectorFavoritesWindow : EditorWindow
    {
        [SerializeField] private string search = string.Empty;
        private SearchField searchField;
        private readonly List<int> filtered = new List<int>();
        private Vector2 scroll;
        private string notice;
        private int selectedIndex = -1;
        private bool focusSearch = true;
        private const float RowHeight = 18f;

        [MenuItem("Tools/InspectorDecorator/Favorites", false, 0)]
        internal static void Open()
        {
            var window = GetWindow<InspectorFavoritesWindow>(SettingsLocalization.Text("Inspector Favorites"));
            window.minSize = new Vector2(280f, 120f);
            window.Show();
        }
        private void OnEnable()
        {
            wantsMouseMove = true;
            InspectorDecoratorSettings.Changed += Repaint;
            SettingsLocalization.LanguageChanged += OnLanguageChanged;
        }
        private void OnDisable()
        {
            InspectorDecoratorSettings.Changed -= Repaint;
            SettingsLocalization.LanguageChanged -= OnLanguageChanged;
        }
        private void OnLanguageChanged()
        {
            titleContent = new GUIContent(SettingsLocalization.Text("Inspector Favorites"));
            Repaint();
        }

        private void OnGUI()
        {
            if (searchField == null) searchField = new SearchField();
            var settings = InspectorDecoratorSettings.instance;
            if (focusSearch) { searchField.SetFocus(); focusSearch = false; }
            Rect searchRect = new Rect(6f, 6f, position.width - 38f, 20f);
            string nextSearch = searchField.OnGUI(searchRect, search);
            if (nextSearch != search) { search = nextSearch; scroll = Vector2.zero; selectedIndex = -1; }
            if (InspectorDecoratorStyle.IconButton(new Rect(position.width - 26f, 6f, 20f, 20f), InspectorDecoratorStyle.Add, "Add Selection"))
                AddTargets(Selection.objects);
            float top = 31f;
            if (!string.IsNullOrEmpty(notice))
            {
                GUI.Label(new Rect(6f, top, position.width - 12f, 20f), notice, EditorStyles.miniLabel);
                top += 20f;
            }
            Rect viewport = new Rect(2f, top, position.width - 4f, position.height - top - 2f);
            var entries = settings.Favorites;
            filtered.Clear();
            for (int index = 0; index < entries.Count; index++)
            {
                var entry = entries[index];
                Object target = entry.Resolve();
                string title = GetTitle(entry, target);
                if (string.IsNullOrEmpty(search) || (title + " " + entry.typeName + " " + entry.CurrentLocation).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0) filtered.Add(index);
            }
            if (filtered.Count == 0)
            {
                Rect empty = new Rect(viewport.x + 6f, viewport.y + 8f, viewport.width - 12f, 20f);
                GUI.Label(empty, SettingsLocalization.Text(entries.Count == 0 ? "No favorites yet" : "No matching favorites"), EditorStyles.centeredGreyMiniLabel);
                if (entries.Count == 0)
                    GUI.Label(new Rect(empty.x, empty.yMax + 4f, empty.width, 32f), SettingsLocalization.Text("Drag objects, components or assets here"), EditorStyles.centeredGreyMiniLabel);
            }
            else
            {
                HandleKeyboard();
                bool needsScroll = filtered.Count * RowHeight > viewport.height;
                Rect content = new Rect(0, 0, viewport.width - (needsScroll ? 15f : 0f), filtered.Count * RowHeight);
                bool mouseInViewport = viewport.Contains(Event.current.mousePosition);
                scroll = GUI.BeginScrollView(viewport, scroll, content);
                try
                {
                    int first = Mathf.Max(0, Mathf.FloorToInt(scroll.y / RowHeight));
                    int last = Mathf.Min(filtered.Count, Mathf.CeilToInt((scroll.y + viewport.height) / RowHeight));
                    for (int row = first; row < last; row++) DrawRow(new Rect(0, row * RowHeight, content.width, RowHeight), filtered[row], row, mouseInViewport);
                }
                finally { GUI.EndScrollView(); }
            }
            HandleDrop(viewport);
            if (Event.current.type == EventType.MouseMove) Repaint();
        }

        private static string GetTitle(FavoriteEntry entry, Object target)
        {
            if (target == null) return entry.displayName;
            return target is Component component ? component.gameObject.name + " / " + ObjectNames.GetInspectorTitle(component) : target.name;
        }
        private void DrawRow(Rect rect, int index, int row, bool mouseInViewport)
        {
            var settings = InspectorDecoratorSettings.instance;
            FavoriteEntry entry = settings.Favorites[index];
            Object target = entry.Resolve();
            Event evt = Event.current;
            bool hovered = mouseInViewport && rect.Contains(evt.mousePosition);
            bool selected = row == selectedIndex;
            if (evt.type == EventType.Repaint && (hovered || selected))
                EditorGUI.DrawRect(rect, EditorGUIUtility.isProSkin ? new Color(0.17f, 0.36f, 0.53f) : new Color(0.24f, 0.49f, 0.78f, 0.45f));
            Rect starRect = new Rect(rect.xMax - RowHeight - 2f, rect.y, RowHeight + 2f, rect.height);
            if (GUI.Button(starRect, new GUIContent("★", SettingsLocalization.Text("Remove Bookmark")), InspectorDecoratorStyle.Star))
            {
                string identity = entry.globalId;
                Defer(() => RemoveById(identity));
            }
            Rect labelRect = rect;
            labelRect.xMax = starRect.x;
            if (hovered || selected)
            {
                Rect inspectRect = new Rect(labelRect.xMax - RowHeight, rect.y, RowHeight, RowHeight);
                labelRect.xMax = inspectRect.x;
                Texture icon = EditorGUIUtility.FindTexture("UnityEditor.InspectorWindow");
                if (icon == null) icon = EditorGUIUtility.FindTexture("ViewToolOrbit");
                using (new EditorGUI.DisabledScope(target == null))
                    if (InspectorDecoratorStyle.IconButton(inspectRect, icon, "Inspect"))
                        FocusedInspectorWindow.Open(target, FocusedInspectorWindow.GetAnchor(inspectRect));
            }
            string tooltip = entry.CurrentLocation + (target == null ? " — " + SettingsLocalization.Text("Target missing or scene not loaded") : string.Empty);
            var content = new GUIContent(GetTitle(entry, target), target != null ? EditorGUIUtility.ObjectContent(target, target.GetType()).image : null, tooltip);
            Color color = GUI.color;
            if (target == null) GUI.color = color * new Color(1f, 1f, 1f, 0.5f);
            GUI.Label(labelRect, content, InspectorDecoratorStyle.Row);
            GUI.color = color;
            if (hovered && evt.type == EventType.MouseDown && evt.button == 0 && labelRect.Contains(evt.mousePosition))
            {
                selectedIndex = row;
                evt.Use();
                if (target != null)
                {
                    if (evt.clickCount == 2 || evt.alt) FocusedInspectorWindow.Open(target, FocusedInspectorWindow.GetAnchor(labelRect));
                    else { Selection.activeObject = target; EditorGUIUtility.PingObject(target); }
                }
            }
            if (hovered && evt.type == EventType.ContextClick)
            {
                selectedIndex = row;
                ShowContextMenu(entry, index, target, FocusedInspectorWindow.GetAnchor(rect));
                evt.Use();
            }
        }
        private void ShowContextMenu(FavoriteEntry entry, int index, Object target, Vector2 anchor)
        {
            var menu = new GenericMenu();
            if (target != null) menu.AddItem(SettingsLocalization.Content("Inspect"), false, () => FocusedInspectorWindow.Open(target, anchor));
            else menu.AddDisabledItem(SettingsLocalization.Content("Inspect"));
            menu.AddSeparator(string.Empty);
            string identity = entry.globalId;
            if (index > 0 && string.IsNullOrEmpty(search)) menu.AddItem(SettingsLocalization.Content("Move Up"), false, () => MoveById(identity, -1));
            else menu.AddDisabledItem(SettingsLocalization.Content("Move Up"));
            if (index + 1 < InspectorDecoratorSettings.instance.Favorites.Count && string.IsNullOrEmpty(search)) menu.AddItem(SettingsLocalization.Content("Move Down"), false, () => MoveById(identity, 1));
            else menu.AddDisabledItem(SettingsLocalization.Content("Move Down"));
            menu.AddSeparator(string.Empty);
            menu.AddItem(SettingsLocalization.Content("Remove Bookmark"), false, () => RemoveById(identity));
            menu.ShowAsContext();
        }
        private static int FindById(string identity)
        {
            var entries = InspectorDecoratorSettings.instance.Favorites;
            for (int i = 0; i < entries.Count; i++) if (entries[i].globalId == identity) return i;
            return -1;
        }
        private static void RemoveById(string identity) { InspectorDecoratorSettings.instance.RemoveFavorite(FindById(identity)); }
        private static void MoveById(string identity, int offset) { InspectorDecoratorSettings.instance.MoveFavorite(FindById(identity), offset); }
        private void HandleKeyboard()
        {
            Event evt = Event.current;
            if (evt.type != EventType.KeyDown || filtered.Count == 0) return;
            if (evt.keyCode == KeyCode.UpArrow || evt.keyCode == KeyCode.DownArrow)
            {
                selectedIndex = Mathf.Clamp(selectedIndex + (evt.keyCode == KeyCode.DownArrow ? 1 : -1), 0, filtered.Count - 1);
                evt.Use(); Repaint();
            }
            if ((evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter) && selectedIndex >= 0 && selectedIndex < filtered.Count)
            {
                Object target = InspectorDecoratorSettings.instance.Favorites[filtered[selectedIndex]].Resolve();
                if (target != null) FocusedInspectorWindow.Open(target);
                evt.Use();
            }
        }
        private void Defer(Action action) { EditorApplication.delayCall += () => { action(); if (this != null) Repaint(); }; }
        private void HandleDrop(Rect rect)
        {
            Event evt = Event.current;
            if (!rect.Contains(evt.mousePosition) || (evt.type != EventType.DragUpdated && evt.type != EventType.DragPerform)) return;
            DragAndDrop.visualMode = DragAndDrop.objectReferences.Length > 0 ? DragAndDropVisualMode.Copy : DragAndDropVisualMode.Rejected;
            if (evt.type == EventType.DragPerform)
            {
                Object[] targets = DragAndDrop.objectReferences;
                DragAndDrop.AcceptDrag();
                AddTargets(targets);
            }
            evt.Use();
        }
        private void AddTargets(Object[] targets)
        {
            int added = 0;
            var reasons = new HashSet<string>();
            foreach (Object target in targets)
            {
                if (InspectorDecoratorSettings.instance.TryAddFavorite(target, out string reason)) added++;
                else if (!string.IsNullOrEmpty(reason)) reasons.Add(SettingsLocalization.Text(reason));
            }
            notice = added + " " + SettingsLocalization.Text("Favorite(s) added");
            foreach (string reason in reasons) notice += " " + reason;
            Repaint();
        }
    }
}

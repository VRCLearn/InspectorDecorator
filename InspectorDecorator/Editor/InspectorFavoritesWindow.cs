using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InspectorDecorator.Editor
{
    internal sealed class InspectorFavoritesWindow : EditorWindow
    {
        [SerializeField] private string search = string.Empty;
        private Vector2 scroll;
        private string notice;
        [MenuItem("Tools/InspectorDecorator/Favorites", false, 0)]
        internal static void Open()
        {
            var window = GetWindow<InspectorFavoritesWindow>("Inspector Favorites");
            window.minSize = new Vector2(340, 160);
            window.Show();
        }
        private void OnEnable() { InspectorDecoratorSettings.Changed += Repaint; }
        private void OnDisable() { InspectorDecoratorSettings.Changed -= Repaint; }

        private void OnGUI()
        {
            var settings = InspectorDecoratorSettings.instance;
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                search = GUILayout.TextField(search, EditorStyles.toolbarSearchField);
                if (GUILayout.Button(new GUIContent("+ Selection", "Add selected objects or assets to favorites"), EditorStyles.toolbarButton, GUILayout.Width(86)))
                    AddTargets(Selection.objects);
            }
            var dropArea = GUILayoutUtility.GetRect(0, 32, GUILayout.ExpandWidth(true));
            GUI.Box(dropArea, "Drag objects, components or assets here", EditorStyles.helpBox);
            HandleDrop(dropArea);
            if (!string.IsNullOrEmpty(notice)) EditorGUILayout.HelpBox(notice, MessageType.Info);
            using (var view = new EditorGUILayout.ScrollViewScope(scroll))
            {
                scroll = view.scrollPosition;
                var entries = settings.Favorites;
                if (entries.Count == 0)
                    EditorGUILayout.HelpBox("Favorite an object with the Inspector star, right-click a component shortcut, or drag an item above.", MessageType.Info);
                int matching = 0;
                for (int index = 0; index < entries.Count; index++)
                {
                    var entry = entries[index];
                    Object target = entry.Resolve();
                    string title = target != null ? (target is Component c ? c.gameObject.name + " / " + ObjectNames.NicifyVariableName(c.GetType().Name) : target.name) : entry.displayName;
                    string location = entry.CurrentLocation;
                    if (!string.IsNullOrEmpty(search) && (title + " " + entry.typeName + " " + location).IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    matching++;
                    int entryIndex = index;
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            GUIContent label = target != null ? new GUIContent(title, EditorGUIUtility.ObjectContent(target, target.GetType()).image, location) : new GUIContent(title, "Target missing or scene not loaded. The favorite is kept.");
                            using (new EditorGUI.DisabledScope(target == null))
                            {
                                if (GUILayout.Button(label, EditorStyles.label, GUILayout.Height(22)))
                                { Selection.activeObject = target; EditorGUIUtility.PingObject(target); }
                                if (GUILayout.Button(new GUIContent("Inspect", "Open a fixed inspector"), EditorStyles.miniButton, GUILayout.Width(58)))
                                    FocusedInspectorWindow.Open(target);
                            }
                            using (new EditorGUI.DisabledScope(index == 0 || !string.IsNullOrEmpty(search)))
                                if (GUILayout.Button(new GUIContent("↑", "Move up (clear search to reorder)"), EditorStyles.miniButton, GUILayout.Width(22)))
                                    Defer(() => settings.MoveFavorite(entryIndex, -1));
                            using (new EditorGUI.DisabledScope(index == entries.Count - 1 || !string.IsNullOrEmpty(search)))
                                if (GUILayout.Button(new GUIContent("↓", "Move down (clear search to reorder)"), EditorStyles.miniButton, GUILayout.Width(22)))
                                    Defer(() => settings.MoveFavorite(entryIndex, 1));
                            if (GUILayout.Button(new GUIContent("×", "Remove favorite"), EditorStyles.miniButton, GUILayout.Width(22)))
                                Defer(() => settings.RemoveFavorite(entryIndex));
                        }
                        GUILayout.Label((target == null ? "Unavailable — " : string.Empty) + location, EditorStyles.miniLabel);
                    }
                }
                if (entries.Count > 0 && matching == 0) GUILayout.Label("No matching favorites.", EditorStyles.centeredGreyMiniLabel);
            }
        }

        private void Defer(Action action)
        {
            EditorApplication.delayCall += () => { action(); if (this != null) Repaint(); };
        }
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
                else if (!string.IsNullOrEmpty(reason)) reasons.Add(reason);
            }
            notice = added + " favorite(s) added.";
            foreach (string reason in reasons) notice += " " + reason;
            Repaint();
        }
    }
}

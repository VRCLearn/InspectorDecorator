using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InspectorDecorator.Editor
{
    [InitializeOnLoad]
    internal static class InspectorDecoratorHeader
    {
        internal static bool DrawingFocusedHeader;
        static InspectorDecoratorHeader()
        {
            UnityEditor.Editor.finishedDefaultHeaderGUI += DrawHeader;
        }

        private static void DrawHeader(UnityEditor.Editor editor)
        {
            var settings = InspectorDecoratorSettings.instance;
            if (!settings.showHeader || DrawingFocusedHeader || editor == null || editor.targets.Length != 1 || !(editor.target is GameObject owner)) return;
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(new GUIContent(settings.Contains(owner) ? "★" : "☆", "Add or remove this object from favorites"), EditorStyles.miniButton, GUILayout.Width(26)))
                    settings.ToggleFavorite(owner);
                if (GUILayout.Button(new GUIContent("Favorites", "Open InspectorDecorator favorites"), EditorStyles.miniButton))
                    InspectorFavoritesWindow.Open();
                if (GUILayout.Button(new GUIContent("Inspect", "Open a fixed inspector for this object"), EditorStyles.miniButton))
                    FocusedInspectorWindow.Open(owner);
            }
            if (!settings.showComponentShortcuts) return;
            Component[] components = owner.GetComponents<Component>();
            float width = Mathf.Max(120f, EditorGUIUtility.currentViewWidth - 38f);
            int perRow = Mathf.Max(1, Mathf.FloorToInt(width / 25f));
            for (int index = 0; index < components.Length; index += perRow)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    for (int slot = index; slot < Mathf.Min(index + perRow, components.Length); slot++)
                    {
                        Component component = components[slot];
                        if (component == null)
                        {
                            GUILayout.Label(new GUIContent("!", "Missing script"), GUILayout.Width(23), GUILayout.Height(21));
                            continue;
                        }
                        GUIContent icon = new GUIContent(EditorGUIUtility.ObjectContent(component, component.GetType()));
                        icon.text = string.Empty;
                        icon.tooltip = ObjectNames.GetInspectorTitle(component) + " — click to inspect; right-click for favorites";
                        Rect rect = GUILayoutUtility.GetRect(23, 21, GUILayout.Width(23), GUILayout.Height(21));
                        if (GUI.Button(rect, icon, EditorStyles.miniButton)) FocusedInspectorWindow.Open(component);
                        if (Event.current.type == EventType.ContextClick && rect.Contains(Event.current.mousePosition))
                        {
                            var menu = new GenericMenu();
                            Object target = component;
                            menu.AddItem(new GUIContent("Inspect"), false, () => FocusedInspectorWindow.Open(target));
                            menu.AddItem(new GUIContent("Favorite"), settings.Contains(target), () => settings.ToggleFavorite(target));
                            menu.ShowAsContext();
                            Event.current.Use();
                        }
                    }
                    GUILayout.FlexibleSpace();
                }
            }
        }
    }
}

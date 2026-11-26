using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InspectorDecorator.Editor
{
    [InitializeOnLoad]
    internal static class InspectorDecoratorHeader
    {
        static InspectorDecoratorHeader() { UnityEditor.Editor.finishedDefaultHeaderGUI += DrawHeader; }

        private static void DrawHeader(UnityEditor.Editor editor)
        {
            var settings = InspectorDecoratorSettings.instance;
            if (!settings.showHeader || editor == null || editor.targets.Length != 1 || !(editor.target is GameObject owner)) return;
            Component[] components = settings.showComponentShortcuts ? owner.GetComponents<Component>() : new Component[0];
            Rect row = GUILayoutUtility.GetRect(0f, 20f, GUILayout.ExpandWidth(true));
            row.xMin += 4f;
            row.xMax -= 4f;
            float actionWidth = settings.showFavoritesButton ? 60f : 40f;
            Rect starRect = new Rect(row.xMax - actionWidth, row.y, 20f, 20f);
            bool favorite = settings.Contains(owner);
            InspectorDecoratorStyle.Hover(starRect);
            if (GUI.Button(starRect, new GUIContent(favorite ? "★" : "☆", SettingsLocalization.Text(favorite ? "Remove Bookmark" : "Bookmark Object")), InspectorDecoratorStyle.Star))
                settings.ToggleFavorite(owner);
            float inspectX = starRect.xMax;
            if (settings.showFavoritesButton)
            {
                var favoritesRect = new Rect(inspectX, row.y, 20f, 20f);
                if (InspectorDecoratorStyle.IconButton(favoritesRect, InspectorDecoratorStyle.Favorite, "Open Favorites")) InspectorFavoritesWindow.Open();
                inspectX += 20f;
            }
            Texture inspectIcon = EditorGUIUtility.FindTexture("UnityEditor.InspectorWindow");
            if (inspectIcon == null) inspectIcon = EditorGUIUtility.FindTexture("ViewToolOrbit");
            Rect inspectRect = new Rect(inspectX, row.y, 20f, 20f);
            if (InspectorDecoratorStyle.IconButton(inspectRect, inspectIcon, "Inspect Object"))
                FocusedInspectorWindow.Open(owner, FocusedInspectorWindow.GetAnchor(inspectRect));
            int perRow = Mathf.Max(1, Mathf.FloorToInt((row.width - actionWidth) / 18f));
            for (int index = 0; index < components.Length; index++)
            {
                if (index > 0 && index % perRow == 0)
                {
                    row = GUILayoutUtility.GetRect(0f, 20f, GUILayout.ExpandWidth(true));
                    row.xMin += 4f;
                }
                Rect rect = new Rect(row.x + (index % perRow) * 18f, row.y + 2f, 16f, 16f);
                Component component = components[index];
                if (component == null)
                {
                    GUI.Label(rect, SettingsLocalization.Icon("console.warnicon", "Missing Script"), InspectorDecoratorStyle.ComponentIcon);
                    continue;
                }
                InspectorDecoratorStyle.Hover(rect);
                var icon = new GUIContent(EditorGUIUtility.ObjectContent(component, component.GetType()));
                icon.text = string.Empty;
                icon.tooltip = ObjectNames.GetInspectorTitle(component) + " — " + SettingsLocalization.Text("Inspect Component") + " — " + SettingsLocalization.Text("Right-click for favorites");
                Color color = GUI.color;
                if (settings.dimDisabledComponents && EditorUtility.GetObjectEnabled(component) == 0) GUI.color = color * new Color(1f, 1f, 1f, 0.4f);
                GUI.Label(rect, icon, InspectorDecoratorStyle.ComponentIcon);
                GUI.color = color;
                Event evt = Event.current;
                if (evt.type == EventType.MouseDown && evt.button == 0 && rect.Contains(evt.mousePosition))
                {
                    evt.Use();
                    FocusedInspectorWindow.Open(component, FocusedInspectorWindow.GetAnchor(rect));
                }
                if (evt.type == EventType.ContextClick && rect.Contains(evt.mousePosition))
                {
                    var menu = new GenericMenu();
                    Object target = component;
                    Vector2 anchor = FocusedInspectorWindow.GetAnchor(rect);
                    menu.AddItem(SettingsLocalization.Content("Inspect"), false, () => FocusedInspectorWindow.Open(target, anchor));
                    menu.AddItem(SettingsLocalization.Content("Bookmark Object"), settings.Contains(target), () => settings.ToggleFavorite(target));
                    menu.ShowAsContext();
                    evt.Use();
                }
            }
        }
    }
}

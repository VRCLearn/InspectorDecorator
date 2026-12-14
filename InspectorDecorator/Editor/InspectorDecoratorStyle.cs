// Base GUI styles adapted from HierarchyDecorator (MIT).
// Copyright (c) 2020 - 2024 Damian Slocombe.
// InspectorDecorator additions copyright (c) 2026 VRCLearn.
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace InspectorDecorator.Editor
{
    internal static class InspectorDecoratorStyle
    {
        private static GUIStyle title, padding, section, tabs, boxHeader, row, star, componentIcon, notice;
        private static Texture2D pin, add, favorite;
        internal static GUIStyle ComponentIcon => componentIcon ?? (componentIcon = new GUIStyle(EditorStyles.label) { padding = new RectOffset(), margin = new RectOffset(), fixedHeight = 16f, fixedWidth = 16f, imagePosition = ImagePosition.ImageOnly });
        internal static GUIStyle Title => title ?? (title = new GUIStyle(EditorStyles.boldLabel) { fontSize = 18, fixedHeight = 21 });
        internal static GUIStyle Padding => padding ?? (padding = new GUIStyle(EditorStyles.inspectorFullWidthMargins) { padding = new RectOffset(4, 4, 4, 4) });
        internal static GUIStyle Section => section ?? (section = new GUIStyle(EditorStyles.helpBox) { stretchHeight = true, fixedHeight = 0, margin = new RectOffset(), padding = new RectOffset(8, 8, 8, 8), alignment = TextAnchor.MiddleLeft });
        internal static GUIStyle Tabs => tabs ?? (tabs = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleCenter, margin = new RectOffset(), fontSize = 12 });
        internal static GUIStyle BoxHeader => boxHeader ?? (boxHeader = new GUIStyle(GUI.skin.box) { stretchHeight = true, stretchWidth = true, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fontSize = 12, margin = new RectOffset(), padding = new RectOffset(), normal = { textColor = EditorStyles.label.normal.textColor } });
        internal static GUIStyle Row => row ?? (row = new GUIStyle(EditorStyles.label) { padding = new RectOffset(4, 4, 0, 0), alignment = TextAnchor.MiddleLeft });
        internal static GUIStyle Notice => notice ?? (notice = new GUIStyle(EditorStyles.miniLabel) { wordWrap = true });
        internal static GUIStyle Star => star ?? (star = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleCenter });
        internal static Texture2D Pin => pin != null ? pin : (pin = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath("1ad314cf9f764cb396e85dcb95ed9524")));
        internal static Texture2D Add => add != null ? add : (add = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath("a2c47d8de0804387b2c5fa11c590fd88")));
        internal static Texture2D Favorite => favorite != null ? favorite : (favorite = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath("382cd8d3ccaf43fd9eb631c19d3f7f21")));

        internal static void Hover(Rect rect)
        {
            if (Event.current.type == EventType.Repaint && rect.Contains(Event.current.mousePosition))
                EditorGUI.DrawRect(rect, EditorGUIUtility.isProSkin ? new Color(1, 1, 1, 0.09f) : new Color(0, 0, 0, 0.09f));
        }

        internal static bool IconButton(Rect rect, Texture image, string tooltip)
        {
            Hover(rect);
            bool clicked = GUI.Button(rect, new GUIContent(string.Empty, SettingsLocalization.Text(tooltip)), GUIStyle.none);
            if (image != null && Event.current.type == EventType.Repaint)
            {
                Color tint = EditorStyles.label.normal.textColor;
                GUI.DrawTexture(new Rect(rect.center.x - 8, rect.center.y - 8, 16, 16), image, ScaleMode.ScaleToFit, true, 0, tint, 0, 0);
            }
            return clicked;
        }

        internal static Rect FitPopupToDesktop(Vector2 anchor, Vector2 size)
        {
            Rect desktop = InternalEditorUtility.GetBoundsOfDesktopAtPoint(anchor);
            float x = Mathf.Clamp(anchor.x, desktop.xMin, Mathf.Max(desktop.xMin, desktop.xMax - size.x));
            float y = Mathf.Clamp(anchor.y, desktop.yMin, Mathf.Max(desktop.yMin, desktop.yMax - size.y));
            return new Rect(new Vector2(x, y), size);
        }
    }
}

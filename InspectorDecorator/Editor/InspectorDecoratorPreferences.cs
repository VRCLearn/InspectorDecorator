// Settings title and tab layout adapted from HierarchyDecorator (MIT).
// Copyright (c) 2020 - 2024 Damian Slocombe.
// InspectorDecorator additions copyright (c) 2026 VRCLearn.
using UnityEditor;
using UnityEngine;

namespace InspectorDecorator.Editor
{
    internal static class InspectorDecoratorPreferences
    {
        private const string Path = "UnityDecorator/InspectorDecorator";
        private static readonly string[] pages = { "General", "Visual" };
        private static readonly Color accent = UnityDecoratorHome.Inspector;
        private static GUIStyle tab;
        private static int selectedTabIndex;

        [MenuItem("Tools/UnityDecorator/InspectorDecorator/Settings", false, 19)]
        private static void OpenSettings() => SettingsService.OpenUserPreferences(Path);

        [SettingsProvider]
        private static SettingsProvider CreateProvider()
        {
            return new SettingsProvider(Path, SettingsScope.User)
            {
                label = "InspectorDecorator",
                guiHandler = _ => DrawSettings(),
                keywords = new[] { "Inspector", "Components", "Favorites", "Shortcuts" }
            };
        }

        private static void DrawSettings()
        {
            var settings = InspectorDecoratorSettings.instance;
            UnityDecoratorHome.PackageHeader("InspectorDecorator", accent, RestoreDefaults,
                "https://github.com/VRCLearn/InspectorDecorator/");
            tab ??= new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip };
            Rect strip = Row(28);
            EditorGUI.DrawRect(strip, new Color(0, 0, 0, EditorGUIUtility.isProSkin ? 0.17f : 0.07f));
            float width = strip.width / pages.Length;
            for (int i = 0; i < pages.Length; i++)
            {
                var cell = new Rect(strip.x + width * i, strip.y, width, strip.height);
                if (selectedTabIndex == i)
                {
                    var fill = accent;
                    fill.a = 0.13f;
                    EditorGUI.DrawRect(cell, fill);
                    EditorGUI.DrawRect(new Rect(cell.x, cell.yMax - 2, width, 2), accent);
                }
                else if (cell.Contains(Event.current.mousePosition))
                    EditorGUI.DrawRect(cell, new Color(1, 1, 1, 0.06f));
                EditorGUIUtility.AddCursorRect(cell, MouseCursor.Link);
                if (GUI.Button(cell, SettingsLocalization.Content(pages[i]), tab) && selectedTabIndex != i)
                {
                    GUI.FocusControl(null);
                    selectedTabIndex = i;
                    GUIUtility.ExitGUI();
                }
            }

            EditorGUI.BeginChangeCheck();
            if (selectedTabIndex == 0)
            {
                Section("Inspector Toolbar");
                Toggle("Show Header Shortcuts", ref settings.showHeader);
                using (new EditorGUI.DisabledScope(!settings.showHeader))
                    Toggle("Show Favorites Button", ref settings.showFavoritesButton);
                Section("Component Icons");
                Toggle("Show Component Icons", ref settings.showComponentShortcuts);
                Toggle("Click To Toggle Component", ref settings.clickToToggleComponent, "Will clicking the icon toggle the component");
                Section("Favorites");
                if (GUI.Button(Row(21), SettingsLocalization.Content("Open Favorites"), EditorStyles.miniButton))
                    InspectorFavoritesWindow.Open();
                Tip("Personal favorites are saved in UserSettings/UnityDecorator/InspectorDecorator.Data.asset.");
            }
            else
            {
                Section("Icons");
                Toggle("Dim Disabled Components", ref settings.dimDisabledComponents);
            }
            if (EditorGUI.EndChangeCheck()) settings.SaveSettings();
        }

        private static Rect Row(float height) => UnityDecoratorHome.Row(height);

        private static void Section(string label)
        {
            Rect r = Row(32);
            r.y += 5;
            GUI.Label(r, SettingsLocalization.Content(label), EditorStyles.boldLabel);
            EditorGUI.DrawRect(new Rect(r.x, r.yMax - 5, r.width, 1), new Color(0.5f, 0.5f, 0.5f, 0.24f));
        }

        private static void Toggle(string label, ref bool value, string tooltip = null)
        {
            Rect r = Row(22);
            var text = SettingsLocalization.Content(label, tooltip);
            var check = new Rect(r.xMax - 16, r.y + 2, 16, 18);
            GUI.Label(new Rect(r.x, r.y + 2, Mathf.Max(0, r.width - 20), 18), text);
            value = EditorGUI.Toggle(check, value);
            if (GUI.enabled && Event.current.type == EventType.MouseDown && Event.current.button == 0 &&
                r.Contains(Event.current.mousePosition) && !check.Contains(Event.current.mousePosition))
            {
                value = !value;
                GUI.changed = true;
                Event.current.Use();
            }
        }

        private static void Tip(string message)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Space(10);
                GUILayout.Label(SettingsLocalization.Text(message), EditorStyles.wordWrappedMiniLabel);
                GUILayout.Space(10);
            }
        }

        [MenuItem("Tools/UnityDecorator/InspectorDecorator/Restore Default Settings…", false, 22)]
        private static void RestoreDefaults()
        {
            if (!EditorUtility.DisplayDialog(SettingsLocalization.Text("Restore Default Settings"), SettingsLocalization.Text("Restore the default Inspector settings? Favorites will be kept."), SettingsLocalization.Text("Restore"), SettingsLocalization.Text("Cancel"))) return;
            var settings = InspectorDecoratorSettings.instance;
            settings.RestoreDisplayDefaults();
            selectedTabIndex = 0;
        }
    }
}

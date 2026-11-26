using UnityEditor;
using UnityEngine;

namespace InspectorDecorator.Editor
{
    internal static class InspectorDecoratorPreferences
    {
        [MenuItem("Tools/InspectorDecorator/Settings", false, 100)]
        private static void OpenSettings() { SettingsService.OpenUserPreferences("Preferences/InspectorDecorator"); }
        [SettingsProvider]
        private static SettingsProvider CreateProvider()
        {
            return new SettingsProvider("Preferences/InspectorDecorator", SettingsScope.User)
            {
                label = "InspectorDecorator",
                guiHandler = _ => DrawSettings(),
                keywords = new[] { "Inspector", "Components", "Favorites", "Shortcuts" }
            };
        }
        private static void DrawSettings()
        {
            var settings = InspectorDecoratorSettings.instance;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("InspectorDecorator", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            settings.showHeader = EditorGUILayout.Toggle("Show header shortcuts", settings.showHeader);
            using (new EditorGUI.DisabledScope(!settings.showHeader))
                settings.showComponentShortcuts = EditorGUILayout.Toggle("Show component icons", settings.showComponentShortcuts);
            if (EditorGUI.EndChangeCheck()) settings.SaveSettings();
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("Favorites and preferences are personal to this Unity project and stored in UserSettings/InspectorDecorator.asset.", MessageType.Info);
            if (GUILayout.Button("Open Favorites", GUILayout.Width(150))) InspectorFavoritesWindow.Open();
            if (GUILayout.Button("Restore Default Settings…", GUILayout.Width(190)) && EditorUtility.DisplayDialog("Restore Default Settings", "Restore InspectorDecorator display settings? Favorites will be kept.", "Restore", "Cancel"))
            {
                settings.showHeader = true;
                settings.showComponentShortcuts = true;
                settings.SaveSettings();
            }
        }
    }
}

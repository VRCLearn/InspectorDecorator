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
        private static int selectedTabIndex;

        [MenuItem("Tools/InspectorDecorator/Settings", false, 100)]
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
            bool restore;
            using (new EditorGUILayout.VerticalScope(InspectorDecoratorStyle.Padding))
            {
                using (new EditorGUILayout.VerticalScope(InspectorDecoratorStyle.Section, GUILayout.MinHeight(32f)))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        Rect marker = GUILayoutUtility.GetRect(4, 21, GUILayout.ExpandWidth(false));
                        EditorGUI.DrawRect(new Rect(marker.x, marker.y + 2, 4, 18), UnityDecoratorHome.Inspector);
                        GUILayout.Space(5);
                        EditorGUILayout.LabelField(SettingsLocalization.Text("Inspector Settings"), InspectorDecoratorStyle.Title);
                        GUILayout.FlexibleSpace();
                        if (GUILayout.Button(SettingsLocalization.Text("GitHub Repository"), EditorStyles.miniButtonLeft))
                            Application.OpenURL("https://github.com/VRCLearn/InspectorDecorator/");
                        restore = GUILayout.Button(SettingsLocalization.Text("Restore Default Settings"), EditorStyles.miniButtonRight);
                    }
                    GUILayout.Space(9f);
                    var tabs = new[]
                    {
                        new GUIContent(SettingsLocalization.Text("General"), EditorGUIUtility.IconContent("d_CustomTool").image),
                        new GUIContent(SettingsLocalization.Text("Visual"), EditorGUIUtility.IconContent("d_InputField Icon").image)
                    };
                    Rect strip = EditorGUILayout.GetControlRect(false, 32);
                    float width = strip.width / tabs.Length;
                    Rect active = new Rect(strip.x + selectedTabIndex * width, strip.y, width, strip.height);
                    EditorGUI.DrawRect(strip, new Color(0, 0, 0, EditorGUIUtility.isProSkin ? 0.17f : 0.07f));
                    Color fill = UnityDecoratorHome.Inspector;
                    fill.a = EditorGUIUtility.isProSkin ? 0.13f : 0.24f;
                    EditorGUI.DrawRect(active, fill);
                    EditorGUI.DrawRect(new Rect(active.x, active.yMax - 2, width, 2), UnityDecoratorHome.Inspector);
                    EditorGUIUtility.AddCursorRect(strip, MouseCursor.Link);
                    selectedTabIndex = GUI.SelectionGrid(strip, selectedTabIndex, tabs, tabs.Length, InspectorDecoratorStyle.Tabs);
                }
                EditorGUI.BeginChangeCheck();
                using (new EditorGUILayout.VerticalScope(InspectorDecoratorStyle.Section, GUILayout.MinHeight(32f)))
                {
                    if (selectedTabIndex == 0)
                    {
                        EditorGUILayout.LabelField(SettingsLocalization.Text("Inspector Toolbar"), InspectorDecoratorStyle.BoxHeader, GUILayout.Height(EditorGUIUtility.singleLineHeight));
                        settings.showHeader = EditorGUILayout.Toggle(SettingsLocalization.Content("Show Header Shortcuts"), settings.showHeader);
                        using (new EditorGUI.DisabledScope(!settings.showHeader))
                            settings.showFavoritesButton = EditorGUILayout.Toggle(SettingsLocalization.Content("Show Favorites Button"), settings.showFavoritesButton);
                        GUILayout.Space(9f);
                        EditorGUILayout.LabelField(SettingsLocalization.Text("Component Icons"), InspectorDecoratorStyle.BoxHeader, GUILayout.Height(EditorGUIUtility.singleLineHeight));
                        settings.showComponentShortcuts = EditorGUILayout.Toggle(SettingsLocalization.Content("Show Component Icons"), settings.showComponentShortcuts);
                        settings.clickToToggleComponent = EditorGUILayout.Toggle(SettingsLocalization.Content("Click To Toggle Component", "Will clicking the icon toggle the component"), settings.clickToToggleComponent);
                        GUILayout.Space(9f);
                        EditorGUILayout.LabelField(SettingsLocalization.Text("Favorites"), InspectorDecoratorStyle.BoxHeader, GUILayout.Height(EditorGUIUtility.singleLineHeight));
                        if (GUILayout.Button(SettingsLocalization.Text("Open Favorites"), EditorStyles.miniButton)) InspectorFavoritesWindow.Open();
                        EditorGUILayout.LabelField(SettingsLocalization.Text("Personal favorites are saved in UserSettings/UnityDecorator/InspectorDecorator.Data.asset."), InspectorDecoratorStyle.Notice);
                    }
                    else
                    {
                        EditorGUILayout.LabelField(SettingsLocalization.Text("Icons"), InspectorDecoratorStyle.BoxHeader, GUILayout.Height(EditorGUIUtility.singleLineHeight));
                        settings.dimDisabledComponents = EditorGUILayout.Toggle(SettingsLocalization.Content("Dim Disabled Components"), settings.dimDisabledComponents);
                    }
                }
                if (EditorGUI.EndChangeCheck()) settings.SaveSettings();
            }
            if (restore)
            {
                RestoreDefaults();
                GUIUtility.ExitGUI();
            }
        }

        [MenuItem("Tools/InspectorDecorator/Restore Default Settings…", false, 110)]
        private static void RestoreDefaults()
        {
            if (!EditorUtility.DisplayDialog(SettingsLocalization.Text("Restore Default Settings"), SettingsLocalization.Text("Restore the default Inspector settings? Favorites will be kept."), SettingsLocalization.Text("Restore"), SettingsLocalization.Text("Cancel"))) return;
            var settings = InspectorDecoratorSettings.instance;
            settings.RestoreDisplayDefaults();
            selectedTabIndex = 0;
        }
    }
}

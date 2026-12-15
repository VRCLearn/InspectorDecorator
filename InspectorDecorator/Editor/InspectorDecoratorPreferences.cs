// Copyright (c) 2026 VRCLearn.
using UnityEditor;
using UnityEngine;
using static VRCLearn.InspectorDecorator.Editor.SettingsLocalization;

namespace VRCLearn.InspectorDecorator.Editor
{
    internal static class InspectorDecoratorPreferences
    {
        private const string Name = "InspectorDecorator";
        private const string Path = "UnityDecorator/" + Name;
        private static readonly DecoratorPanel Panel = new DecoratorPanel(Name,
            UnityDecoratorHome.Inspector, "General", "Visual", "Shortcuts");

        [MenuItem("Tools/UnityDecorator/" + Name + "/Settings", false, 19)]
        private static void Open() => SettingsService.OpenUserPreferences(Path);

        [SettingsProvider]
        internal static SettingsProvider Provider() => new SettingsProvider(Path, SettingsScope.User)
        {
            keywords = new[] { Name, "UnityDecorator", "Inspector", "Bookmarks", "Components", "Shortcuts", "Play Mode" },
            guiHandler = _ => Draw()
        };

        private static void Draw()
        {
            var s = InspectorOptions.Current;
            int page = Panel.Begin(Restore);
            EditorGUI.BeginChangeCheck();
            switch (page)
            {
                case 0:
                    Panel.Section("Navigation");
                    Panel.Toggle("Show Navigation Bar", ref s.navigation);
                    using (new EditorGUI.DisabledScope(!s.navigation))
                        Panel.Toggle("Show Bookmark Names", ref s.showBookmarkNames);
                    Panel.Tip("Drag GameObjects or assets onto the bar. Drag to reorder, right-click to remove.");
                    Panel.Section("Components");
                    Panel.Toggle("Enable Icon Packs", ref s.useComponentIconOverrides);
                    Panel.Toggle("Alt-click to Open, Alt-drag to Pin", ref s.componentWindows);
                    using (new EditorGUI.DisabledScope(!s.componentWindows))
                    {
                        Panel.Toggle("Allow Multiple Windows per Component", ref s.allowMultipleWindows);
                        using (new EditorGUI.DisabledScope(!s.allowMultipleWindows))
                            s.windowsPerComponent = Mathf.Max(2, EditorGUI.DelayedIntField(Panel.Input("Windows per Component"), s.windowsPerComponent));
                    }
                    Panel.Toggle("Copy Multiple Components", ref s.clipboard);
                    Panel.Toggle("Save Changes in Play Mode", ref s.saveInPlayMode);
                    Panel.Tip("Click Save on a component to keep its current values when Play Mode ends. Click again to cancel.");
                    Panel.Toggle("Reset Script Fields", ref s.fieldReset);
                    Panel.Tip("Hover a field to reset it or use its context menu. Prefab overrides revert to the prefab value.");
                    break;
                case 1:
                    Panel.Section("Component Headers");
                    Panel.Toggle("Minimal Mode", ref s.minimal);
                    Panel.Tip("Show component actions on hover. Keep the context menu available.");
                    Panel.Toggle("Hide Help", ref s.hideHelp);
                    Panel.Toggle("Hide Presets", ref s.hidePresets);
                    Panel.Toggle("Hide Script Field", ref s.hideScript);
                    Panel.Tip("Click the script icon to locate the script. Double-click to open it.");
                    Panel.Section("Animations");
                    Panel.Toggle("Expand and Collapse", ref s.animateFolds);
                    Panel.Toggle("Remove Component", ref s.animateRemoval);
                    break;
                case 2:
                    Panel.Section("Inspector Shortcuts");
                    Panel.Tip("Focus the Inspector and hover a component header. Shortcuts pause while typing.");
                    Panel.Toggle("Collapse or Expand All", ref s.collapseAll,
                        Application.platform == RuntimePlatform.OSXEditor ? "Cmd + Shift + E" : "Ctrl + Shift + E");
                    Panel.Toggle("Expand Only This Component", ref s.isolate, "Shift + E");
                    Panel.Toggle("Toggle Component", ref s.toggle, "A");
                    Panel.Toggle("Remove Component", ref s.delete, "X");
                    break;
            }
            if (EditorGUI.EndChangeCheck()) InspectorOptions.instance.Persist();
        }

        private static void Restore()
        {
            if (EditorUtility.DisplayDialog(Text("Restore Default Settings"),
                    Text("Reset InspectorDecorator preferences? Bookmarks and language will be kept."),
                    Text("Restore"), Text("Cancel")))
                InspectorOptions.instance.Restore();
        }
    }
}

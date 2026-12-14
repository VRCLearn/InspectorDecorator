using System;
using UnityEditor;
using UnityEngine;

namespace InspectorDecorator.Editor
{
    [FilePath("UserSettings/UnityDecorator/InspectorDecorator.Settings.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class InspectorDecoratorSettings : ScriptableSingleton<InspectorDecoratorSettings>
    {
        [SerializeField] internal bool showHeader = true;
        [SerializeField] internal bool showComponentShortcuts = true;
        [SerializeField] internal bool clickToToggleComponent = true;
        [SerializeField] internal bool showFavoritesButton = true;
        [SerializeField] internal bool dimDisabledComponents = true;
        internal static event Action Changed;

        internal void SaveSettings()
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(GetFilePath()));
            Save(true);
            Changed?.Invoke();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        internal void RestoreDisplayDefaults()
        {
            showHeader = true;
            showComponentShortcuts = true;
            clickToToggleComponent = true;
            showFavoritesButton = true;
            dimDisabledComponents = true;
            SaveSettings();
        }
    }
}

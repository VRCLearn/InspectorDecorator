// Copyright (c) 2026 VRCLearn.
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace VRCLearn.InspectorDecorator.Editor
{
    [FilePath("UserSettings/UnityDecorator/InspectorDecorator.Settings.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class InspectorOptions : ScriptableSingleton<InspectorOptions>
    {
        [Serializable]
        internal sealed class Options
        {
            public bool navigation = true;
            public bool showBookmarkNames;
            public bool componentWindows = true;
            public bool useComponentIconOverrides = true;
            public bool allowMultipleWindows = true;
            public int windowsPerComponent = 3;
            public bool clipboard = true;
            public bool saveInPlayMode = true;
            public bool fieldReset = true;
            public bool collapseAll = true;
            public bool isolate = true;
            public bool toggle = true;
            public bool deleteShortcut;
            public bool confirmRemoval = true;
            public bool animateFolds = true;
            public bool animateRemoval = true;
            public bool minimal;
            public bool hideHelp;
            public bool hidePresets;
            public bool hideScript;
        }

        [SerializeField] private Options options = new Options();
        internal static Options Current => instance.options;
        internal static event Action Changed;

        [NonSerialized] private string snapshot;

        private void OnEnable()
        {
            snapshot = EditorJsonUtility.ToJson(this);
            Undo.undoRedoPerformed += RefreshAfterUndo;
        }

        private void OnDisable() => Undo.undoRedoPerformed -= RefreshAfterUndo;

        private void RefreshAfterUndo()
        {
            if (snapshot != EditorJsonUtility.ToJson(this)) Persist();
        }

        internal void Persist()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(GetFilePath()));
            Save(true);
            snapshot = EditorJsonUtility.ToJson(this);
            Changed?.Invoke();
        }

        internal void Restore()
        {
            Undo.IncrementCurrentGroup();
            Undo.RecordObject(this, SettingsLocalization.Text("Restore Default Settings"));
            options = new Options();
            Persist();
        }
    }
}

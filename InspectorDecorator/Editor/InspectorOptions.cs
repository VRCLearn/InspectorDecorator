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
            public bool delete = true;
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

        internal void Persist()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(GetFilePath()));
            Save(true);
            Changed?.Invoke();
        }

        internal void Restore()
        {
            options = new Options();
            Persist();
        }
    }
}

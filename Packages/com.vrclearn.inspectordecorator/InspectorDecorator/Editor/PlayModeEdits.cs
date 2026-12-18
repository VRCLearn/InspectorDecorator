// Copyright (c) 2026 VRCLearn.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static VRCLearn.InspectorDecorator.Editor.SettingsLocalization;
using Object = UnityEngine.Object;

namespace VRCLearn.InspectorDecorator.Editor
{
    [InitializeOnLoad]
    internal static class PlayModeEdits
    {
        private const string Key = "com.vrclearn.inspectordecorator.playEdits";
        private const string ExistingKey = Key + ".existing";

        [Serializable]
        private sealed class Pending
        {
            public List<ComponentSnapshot> entries = new List<ComponentSnapshot>();
        }

        internal static event Action Changed;
        private static HashSet<int> existing;
        private static Pending pending;
        private static Pending Queue
        {
            get
            {
                if (pending != null) return pending;
                string json = SessionState.GetString(Key, "");
                pending = string.IsNullOrEmpty(json) ? new Pending() : JsonUtility.FromJson<Pending>(json);
                return pending;
            }
        }

        static PlayModeEdits() => EditorApplication.playModeStateChanged += Transition;

        // Unity flattens prefab instance identifiers during play. Instance IDs
        // survive this single round trip, including a domain reload. Never persist
        // them outside SessionState or accept IDs created after entering play.
        private static void RememberSceneObjects()
        {
            var ids = new List<int>();
            var roots = new List<GameObject>();
            var components = new List<Component>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded || EditorSceneManager.IsPreviewScene(scene)) continue;
                scene.GetRootGameObjects(roots);
                foreach (var root in roots)
                {
                    root.GetComponentsInChildren(true, components);
                    foreach (var c in components)
                    {
                        if (!c || (c.hideFlags & HideFlags.DontSaveInEditor) != 0) continue;
                        ids.Add(c.GetInstanceID());
                        if (c is Transform) ids.Add(c.gameObject.GetInstanceID());
                    }
                }
            }
            SessionState.SetIntArray(ExistingKey, ids.ToArray());
        }

        internal static bool Existed(Object item)
        {
            if (!item || !EditorApplication.isPlaying) return false;
            existing ??= new HashSet<int>(SessionState.GetIntArray(ExistingKey, Array.Empty<int>()));
            return existing.Contains(item.GetInstanceID());
        }

        internal static bool Contains(Component item) => item && Queue.entries.Exists(x => x.instanceId == item.GetInstanceID());

        internal static bool Toggle(Component target)
        {
            if (!InspectorOptions.Current.saveInPlayMode || !Existed(target) || !ComponentActions.Editable(target))
                return false;
            if (Queue.entries.RemoveAll(x => x.instanceId == target.GetInstanceID()) == 0)
            {
                var snapshot = ComponentSnapshot.Capture(target);
                if (!snapshot.CanRestore) return false;
                Queue.entries.Add(snapshot);
            }
            SessionState.SetString(Key, JsonUtility.ToJson(Queue));
            Changed?.Invoke();
            return true;
        }

        private static void Transition(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                SessionState.EraseString(Key);
                SessionState.EraseIntArray(ExistingKey);
                existing = null;
                pending = null;
                if (InspectorOptions.Current.saveInPlayMode) RememberSceneObjects();
            }
            if (state != PlayModeStateChange.EnteredEditMode) return;

            // Always rehydrate to discard live references, even without a domain reload.
            pending = null;
            var saved = Queue.entries;
            SessionState.EraseString(Key);
            SessionState.EraseIntArray(ExistingKey);
            existing = null;
            pending = null;
            if (saved.Count == 0) return;
            // Inspector repaint can be suspended while the Editor is in the
            // background. Apply on the next editor update even in that case.
            EditorApplication.update += Restore;
            void Restore()
            {
                EditorApplication.update -= Restore;
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                foreach (var snapshot in saved)
                {
                    var target = EditorUtility.InstanceIDToObject(snapshot.instanceId) as Component;
                    if (!target || target.gameObject.scene.path != snapshot.scenePath ||
                        !ComponentClipboard.Transaction(Text("Keep Play Mode Values"), () => snapshot.Apply(target)))
                        Debug.LogWarning(Text("Could not restore component or scene reference") + ": " + snapshot.label);
                }
            }
        }
    }
}

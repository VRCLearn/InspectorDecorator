// Copyright (c) 2026 VRCLearn.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using static VRCLearn.InspectorDecorator.Editor.SettingsLocalization;

namespace VRCLearn.InspectorDecorator.Editor
{
    [FilePath("UserSettings/UnityDecorator/InspectorDecorator.Data.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class InspectorBookmarks : ScriptableSingleton<InspectorBookmarks>
    {
        private const string PlayKey = "com.vrclearn.inspectordecorator.playBookmark.";

        [Serializable]
        internal sealed class Bookmark
        {
            public string id;
            public string label;
            [SerializeField] internal GameObject pending;
            [NonSerialized] internal Object live;
            internal bool IsTemporary => string.IsNullOrEmpty(id);
            [NonSerialized] private bool missing;

            internal Object Resolve()
            {
                if (IsTemporary) return pending;
                if (live) return live;
                if (missing) return null;
                if (EditorApplication.isPlaying && GlobalObjectId.TryParse(id, out var key) && key.identifierType == 2)
                    live = EditorUtility.InstanceIDToObject(SessionState.GetInt(PlayKey + id, 0));
                else live = ComponentSnapshot.Resolve(id);
                missing = !live;
                return live;
            }

            internal void Retry() => missing = false;

            internal void Open()
            {
                Object target = Resolve();
                if (target)
                {
                    Selection.objects = new[] { target };
                    EditorGUIUtility.PingObject(target);
                }
                else if (GlobalObjectId.TryParse(id, out var key))
                {
                    string path = AssetDatabase.GUIDToAssetPath(key.assetGUID.ToString());
                    if (!string.IsNullOrEmpty(path)) EditorGUIUtility.PingObject(AssetDatabase.LoadMainAssetAtPath(path));
                }
            }
        }

        [SerializeField] private List<Bookmark> saved = new List<Bookmark>();
        [NonSerialized] private string snapshot;
        internal int Count => saved.Count;
        internal Bookmark this[int index] => saved[index];
        internal static event Action Changed;

        private void OnEnable() => snapshot = EditorJsonUtility.ToJson(this);

        [InitializeOnLoadMethod]
        private static void Watch()
        {
            EditorApplication.projectChanged += Refresh;
            EditorApplication.playModeStateChanged += SwitchMode;
            EditorApplication.hierarchyChanged += Refresh;
            EditorSceneManager.sceneClosed += _ => Refresh();
            EditorSceneManager.sceneOpened += (_, __) => Refresh();
            EditorSceneManager.sceneSaved += scene =>
            {
                if (instance.UpdateTemporary(scene)) instance.Store();
            };
            Undo.undoRedoPerformed += () =>
            {
                if (instance.snapshot == EditorJsonUtility.ToJson(instance)) return;
                foreach (var bookmark in instance.saved)
                {
                    bookmark.live = null;
                    bookmark.Retry();
                }
                instance.UpdateTemporary();
                instance.Store();
            };
        }

        private static void SwitchMode(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode) return;
            foreach (var entry in instance.saved)
            {
                if (!GlobalObjectId.TryParse(entry.id, out var id) || id.identifierType != 2) continue;
                string key = PlayKey + entry.id;
                if (state == PlayModeStateChange.ExitingEditMode)
                {
                    var obj = entry.Resolve();
                    SessionState.SetInt(key, obj ? obj.GetInstanceID() : 0);
                }
                else
                {
                    if (state == PlayModeStateChange.EnteredEditMode) SessionState.EraseInt(key);
                    entry.live = null;
                    entry.Retry();
                }
            }
            Changed?.Invoke();
        }

        private static void Refresh()
        {
            foreach (var item in instance.saved) item.Retry();
            if (!EditorApplication.isPlayingOrWillChangePlaymode && instance.PruneTemporary())
                instance.Store();
            else Changed?.Invoke();
        }

        private bool PruneTemporary() => saved.RemoveAll(item => item.IsTemporary && !item.pending) != 0;

        private bool UpdateTemporary(Scene? scene = null)
        {
            bool changed = PruneTemporary();
            for (int i = saved.Count - 1; i >= 0; --i)
            {
                var item = saved[i];
                if (!item.IsTemporary || (scene.HasValue && item.pending.scene != scene.Value)) continue;
                string key = ComponentSnapshot.SceneIdentity(item.pending);
                if (string.IsNullOrEmpty(key)) continue;
                if (saved.Exists(other => other.id == key))
                    saved.RemoveAt(i);
                else
                {
                    item.id = key;
                    item.live = item.pending;
                    item.label = item.pending.name;
                    item.pending = null;
                }
                changed = true;
            }
            return changed;
        }

        private void Store()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(GetFilePath()));
            // Undo needs the complete toolbar order. Only stable identities belong on disk.
            var ordered = saved;
            try
            {
                if (ordered.Exists(item => item.IsTemporary))
                    saved = ordered.FindAll(item => !item.IsTemporary);
                Save(true);
            }
            finally
            {
                saved = ordered;
            }
            snapshot = EditorJsonUtility.ToJson(this);
            Changed?.Invoke();
        }

        internal static Object Candidate(Object value)
        {
            if (!value) return null;
            if (value is Component component) value = component.gameObject;
            if (EditorUtility.IsPersistent(value)) return AssetDatabase.Contains(value) ? value : null;
            if (value is GameObject go && go.scene.IsValid() && go.scene.isLoaded &&
                !EditorApplication.isPlayingOrWillChangePlaymode && !EditorSceneManager.IsPreviewScene(go.scene) &&
                PrefabStageUtility.GetPrefabStage(go) == null && (go.hideFlags & HideFlags.DontSaveInEditor) == 0)
                return go;
            return null;
        }

        private void RecordBookmarkChange(string action)
        {
            Undo.IncrementCurrentGroup();
            Undo.RegisterCompleteObjectUndo(this, Text(action));
        }

        internal void Add(Object[] objects, int gap)
        {
            int index = Mathf.Clamp(gap, 0, saved.Count);
            int start = index;
            foreach (Object obj in objects)
            {
                Object value = Candidate(obj);
                if (!value) continue;
                string key = EditorUtility.IsPersistent(value)
                    ? GlobalObjectId.GetGlobalObjectIdSlow(value).ToString() : ComponentSnapshot.SceneIdentity(value);
                bool temporary = string.IsNullOrEmpty(key);
                if (saved.Exists(b => temporary ? b.pending == value : b.id == key)) continue;
                if (index == start) RecordBookmarkChange("Add Bookmark");
                saved.Insert(index++, new Bookmark
                {
                    id = key, label = value.name, live = value,
                    pending = temporary ? value as GameObject : null
                });
            }
            if (index != start) Store();
        }

        internal void Move(Bookmark item, int gap)
        {
            int was = saved.IndexOf(item);
            if (was < 0 || gap < 0 || gap > saved.Count || was == gap || was + 1 == gap) return;
            RecordBookmarkChange("Move Bookmark");
            saved.RemoveAt(was);
            saved.Insert(gap > was ? gap - 1 : gap, item);
            Store();
        }

        internal void Remove(Bookmark item)
        {
            if (!saved.Contains(item)) return;
            RecordBookmarkChange("Remove Bookmark");
            saved.Remove(item);
            Store();
        }
    }
}

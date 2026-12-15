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
            [NonSerialized] internal Object live;
            [NonSerialized] private bool missing;

            internal Object Resolve()
            {
                if (live) return live;
                if (missing) return null;
                if (string.IsNullOrEmpty(id)) return null;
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
        [NonSerialized] private readonly List<Bookmark> temporary = new List<Bookmark>();
        [NonSerialized] private string snapshot;
        internal int Count => saved.Count + temporary.Count;
        internal Bookmark this[int index] => index < saved.Count ? saved[index] : temporary[index - saved.Count];
        internal static event Action Changed;

        private void OnEnable() => snapshot = EditorJsonUtility.ToJson(this);

        [InitializeOnLoadMethod]
        private static void Watch()
        {
            EditorApplication.projectChanged += Refresh;
            EditorApplication.playModeStateChanged += SwitchMode;
            EditorApplication.hierarchyChanged += Refresh;
            EditorSceneManager.sceneSaved += Promote;
            Undo.undoRedoPerformed += () =>
            {
                if (instance.snapshot == EditorJsonUtility.ToJson(instance)) return;
                foreach (var bookmark in instance.saved)
                {
                    bookmark.live = null;
                    bookmark.Retry();
                }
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
            instance.temporary.RemoveAll(b => !b.live);
            Changed?.Invoke();
        }

        private static void Promote(Scene scene)
        {
            var store = instance;
            bool changed = false;
            for (int i = 0; i < store.temporary.Count;)
            {
                var item = store.temporary[i];
                if (item.live is GameObject go && go && go.scene == scene &&
                    ComponentSnapshot.SceneIdentity(go) is string key)
                {
                    item.id = key;
                    store.temporary.RemoveAt(i);
                    if (!store.saved.Exists(other => other.id == key))
                        store.saved.Add(item);
                    changed = true;
                }
                else i++;
            }
            if (changed) store.Store();
        }

        private void Store()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(GetFilePath()));
            Save(true);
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

        internal void Add(Object[] objects, int gap)
        {
            bool dirty = false;
            int index = Mathf.Clamp(gap, 0, saved.Count);
            foreach (Object obj in objects)
            {
                Object value = Candidate(obj);
                if (!value || temporary.Exists(b => b.live == value)) continue;
                string key = EditorUtility.IsPersistent(value)
                    ? GlobalObjectId.GetGlobalObjectIdSlow(value).ToString() : ComponentSnapshot.SceneIdentity(value);
                if (string.IsNullOrEmpty(key))
                {
                    temporary.Add(new Bookmark { label = value.name, live = value });
                    continue;
                }
                if (saved.Exists(b => b.id == key || b.live == value)) continue;
                if (!dirty) Undo.RecordObject(this, Text("Add Bookmark"));
                saved.Insert(index++, new Bookmark { id = key, label = value.name, live = value });
                dirty = true;
            }
            if (dirty) Store();
            else Changed?.Invoke();
        }

        internal void Move(Bookmark item, int gap)
        {
            bool transient = temporary.Contains(item);
            var list = transient ? temporary : saved;
            int was = list.IndexOf(item);
            int next = Mathf.Clamp(gap - (transient ? saved.Count : 0), 0, list.Count);
            if (was < 0 || was == next || was + 1 == next) return;
            if (!transient) Undo.RecordObject(this, Text("Move Bookmark"));
            list.RemoveAt(was);
            list.Insert(next > was ? next - 1 : next, item);
            if (!transient) Store();
            else Changed?.Invoke();
        }

        internal void Remove(Bookmark item)
        {
            if (temporary.Remove(item)) Changed?.Invoke();
            else if (saved.Contains(item))
            {
                Undo.RecordObject(this, Text("Remove Bookmark"));
                saved.Remove(item);
                Store();
            }
        }
    }
}

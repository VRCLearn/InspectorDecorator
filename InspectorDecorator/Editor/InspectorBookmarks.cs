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
        internal int Count => saved.Count;
        internal Bookmark this[int index] => saved[index];
        internal static event Action Changed;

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

        private bool UpdateTemporary(Scene scene)
        {
            bool changed = PruneTemporary();
            for (int i = saved.Count - 1; i >= 0; --i)
            {
                var item = saved[i];
                if (!item.IsTemporary || item.pending.scene != scene) continue;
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

        // Closing an additive scene can discard its Undo groups while leaving older ones intact.
        // Give Unity the affected bookmarks and their neighbours, never a snapshot of the toolbar.
        private sealed class BookmarkUndo : ScriptableSingleton<BookmarkUndo>
        {
            [Serializable]
            private sealed class Edit
            {
                public Bookmark[] items;
                public Bookmark left, right;
                public bool remove, move;
            }

            [SerializeField] private string edit;
            [NonSerialized] private string applied;

            private void OnEnable()
            {
                applied = edit;
                Undo.undoRedoPerformed += Replay;
            }

            private void OnDisable() => Undo.undoRedoPerformed -= Replay;

            // A negative position denotes absence. The destination gap precedes removal of a moved item.
            internal static void Record(List<Bookmark> list, Bookmark[] items, int from, int gap)
            {
                Edit At(int position, int skip)
                {
                    int next = position + skip;
                    return new Edit
                    {
                        items = items, remove = position < 0, move = from >= 0 && gap >= 0,
                        left = position > 0 ? list[position - 1] : null,
                        right = position >= 0 && next < list.Count ? list[next] : null
                    };
                }

                var step = instance;
                string label = from < 0 ? "Add Bookmark" : gap < 0 ? "Remove Bookmark" : "Move Bookmark";
                Undo.IncrementCurrentGroup();
                // Only this serialized edit participates in native Undo. The live list may have newer entries.
                step.edit = JsonUtility.ToJson(At(from, items.Length));
                Undo.RecordObject(step, SettingsLocalization.Text(label));
                step.edit = JsonUtility.ToJson(At(gap, 0));
                Undo.FlushUndoRecordObjects();
                step.applied = step.edit;
            }

            private void Replay()
            {
                if (edit == applied) return;
                applied = edit;
                var change = JsonUtility.FromJson<Edit>(edit);
                if (change?.items == null) return;
                var store = InspectorBookmarks.instance;
                var list = store.saved;
                void Resolve(Bookmark item)
                {
                    if (item != null && item.IsTemporary && item.pending && ComponentSnapshot.SceneIdentity(item.pending) is string id)
                    {
                        item.id = id;
                        item.live = item.pending;
                        item.pending = null;
                    }
                }
                Resolve(change.left);
                Resolve(change.right);
                int Find(Bookmark entry)
                {
                    // JsonUtility may expand an absent neighbour into an empty inline object.
                    if (entry == null || (entry.IsTemporary && !entry.pending)) return -1;
                    return list.FindIndex(item => entry.IsTemporary ? item.pending == entry.pending : item.id == entry.id);
                }
                var insert = new List<Bookmark>();
                foreach (var entry in change.items)
                {
                    Resolve(entry);
                    if (entry.IsTemporary && !entry.pending) continue;
                    int index = Find(entry);
                    if (change.remove)
                    {
                        if (index >= 0) list.RemoveAt(index);
                    }
                    else if (change.move)
                    {
                        if (index < 0) continue;
                        insert.Add(list[index]);
                        list.RemoveAt(index);
                    }
                    else if (index < 0) insert.Add(entry);
                }
                if (insert.Count != 0)
                {
                    int next = Find(change.right);
                    int previous = Find(change.left);
                    list.InsertRange(next >= 0 ? next : previous >= 0 ? previous + 1 : list.Count, insert);
                }
                store.Store();
            }
        }

        internal void Add(Object[] objects, int gap)
        {
            int index = Mathf.Clamp(gap, 0, saved.Count);
            var added = new List<Bookmark>();
            foreach (Object obj in objects)
            {
                Object value = Candidate(obj);
                if (!value) continue;
                string key = EditorUtility.IsPersistent(value)
                    ? GlobalObjectId.GetGlobalObjectIdSlow(value).ToString() : ComponentSnapshot.SceneIdentity(value);
                bool temporary = string.IsNullOrEmpty(key);
                bool Same(Bookmark b) => temporary ? b.pending == value : b.id == key;
                if (saved.Exists(Same) || added.Exists(Same)) continue;
                added.Add(new Bookmark
                {
                    id = key, label = value.name, live = value,
                    pending = temporary ? value as GameObject : null
                });
            }
            if (added.Count == 0) return;
            BookmarkUndo.Record(saved, added.ToArray(), -1, index);
            saved.InsertRange(index, added);
            Store();
        }

        internal void Move(Bookmark item, int gap)
        {
            int was = saved.IndexOf(item);
            if (was < 0 || gap < 0 || gap > saved.Count || was == gap || was + 1 == gap) return;
            BookmarkUndo.Record(saved, new[] { item }, was, gap);
            saved.RemoveAt(was);
            saved.Insert(gap > was ? gap - 1 : gap, item);
            Store();
        }

        internal void Remove(Bookmark item)
        {
            int index = saved.IndexOf(item);
            if (index < 0) return;
            BookmarkUndo.Record(saved, new[] { item }, index, -1);
            saved.RemoveAt(index);
            Store();
        }
    }
}

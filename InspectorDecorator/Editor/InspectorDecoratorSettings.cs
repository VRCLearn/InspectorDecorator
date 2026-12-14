using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace InspectorDecorator.Editor
{
    [Serializable]
    internal sealed class FavoriteEntry
    {
        public string globalId;
        public string assetGuid;
        public string displayName;
        public string typeName;
        public string location;
        [NonSerialized] private Object cachedTarget;
        [NonSerialized] private bool resolved;

        internal Object Resolve()
        {
            if (!resolved)
            {
                resolved = true;
                cachedTarget = GlobalObjectId.TryParse(globalId, out var id)
                    ? GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id) : null;
            }
            return cachedTarget;
        }

        internal void Invalidate() { resolved = false; cachedTarget = null; }
        internal string CurrentLocation
        {
            get
            {
                string path = AssetDatabase.GUIDToAssetPath(assetGuid);
                return string.IsNullOrEmpty(path) ? location : path;
            }
        }
    }

    [FilePath("UserSettings/InspectorDecorator.asset", FilePathAttribute.Location.ProjectFolder)]
    internal sealed class InspectorDecoratorSettings : ScriptableSingleton<InspectorDecoratorSettings>
    {
        [SerializeField] internal bool showHeader = true;
        [SerializeField] internal bool showComponentShortcuts = true;
        [SerializeField] internal bool clickToToggleComponent = true;
        [SerializeField] internal bool showFavoritesButton = true;
        [SerializeField] internal bool dimDisabledComponents = true;
        [SerializeField] private List<FavoriteEntry> favorites = new List<FavoriteEntry>();
        internal static event Action Changed;
        internal IReadOnlyList<FavoriteEntry> Favorites => favorites;

        private void OnEnable()
        {
            EditorApplication.hierarchyChanged -= Invalidate;
            EditorApplication.hierarchyChanged += Invalidate;
            EditorApplication.projectChanged -= Invalidate;
            EditorApplication.projectChanged += Invalidate;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorSceneManager.sceneOpened -= OnSceneOpened;
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorSceneManager.sceneClosed -= OnSceneClosed;
            EditorSceneManager.sceneClosed += OnSceneClosed;
        }

        private void OnDisable()
        {
            EditorApplication.hierarchyChanged -= Invalidate;
            EditorApplication.projectChanged -= Invalidate;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorSceneManager.sceneOpened -= OnSceneOpened;
            EditorSceneManager.sceneClosed -= OnSceneClosed;
        }

        private void OnPlayModeChanged(PlayModeStateChange state) { Invalidate(); }
        private void OnSceneOpened(Scene scene, OpenSceneMode mode) { Invalidate(); }
        private void OnSceneClosed(Scene scene) { Invalidate(); }
        private void Invalidate()
        {
            foreach (var entry in favorites) entry.Invalidate();
            Changed?.Invoke();
        }

        internal void SaveSettings()
        {
            Save(true);
            Changed?.Invoke();
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
        }

        internal static bool TryDescribe(Object target, out FavoriteEntry entry, out string reason)
        {
            entry = null;
            reason = string.Empty;
            if (target == null) { reason = "Choose an object or component first."; return false; }
            string path;
            if (EditorUtility.IsPersistent(target))
                path = AssetDatabase.GetAssetPath(target);
            else
            {
                GameObject owner = target as GameObject;
                if (target is Component component) owner = component.gameObject;
                if (owner == null) { reason = "This object cannot be saved as a favorite."; return false; }
                if (!owner.scene.IsValid() || string.IsNullOrEmpty(owner.scene.path))
                {
                    reason = "Save the scene before adding its objects or components to favorites.";
                    return false;
                }
                path = owner.scene.path;
            }
            var id = GlobalObjectId.GetGlobalObjectIdSlow(target);
            string guid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid) || id.identifierType == 0 || id.targetObjectId == 0)
            {
                reason = "Save the object and its scene or asset before adding it to favorites.";
                return false;
            }
            entry = new FavoriteEntry
            {
                globalId = id.ToString(), assetGuid = guid,
                displayName = target is Component c ? c.gameObject.name + " / " + ObjectNames.NicifyVariableName(c.GetType().Name) : target.name,
                typeName = target.GetType().Name, location = path
            };
            return true;
        }

        internal bool Contains(Object target)
        {
            if (!TryDescribe(target, out var entry, out _)) return false;
            return favorites.Exists(favorite => favorite.globalId == entry.globalId);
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

        internal static bool CanAddFavorite(Object target, out string reason)
        {
            return TryDescribe(target, out _, out reason) && CanAddDescribedTarget(target, out reason);
        }

        private static bool CanAddDescribedTarget(Object target, out string reason)
        {
            reason = string.Empty;
            if (EditorUtility.IsPersistent(target)) return true;
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                reason = "Add scene favorites in Edit Mode, after saving the scene.";
                return false;
            }
            GameObject owner = target as GameObject;
            if (target is Component component) owner = component.gameObject;
            if (owner != null && owner.scene.isDirty)
            {
                reason = "Save scene changes before adding new favorites so their identity can be restored.";
                return false;
            }
            return true;
        }

        internal bool TryAddFavorite(Object target, out string reason)
        {
            if (!TryDescribe(target, out var entry, out reason)) return false;
            if (favorites.Exists(favorite => favorite.globalId == entry.globalId)) return false;
            if (!CanAddDescribedTarget(target, out reason)) return false;
            favorites.Add(entry);
            SaveSettings();
            return true;
        }

        internal void ToggleFavorite(Object target)
        {
            if (!TryDescribe(target, out var entry, out string reason))
            {
                EditorUtility.DisplayDialog("InspectorDecorator", reason, "OK");
                return;
            }
            int index = favorites.FindIndex(favorite => favorite.globalId == entry.globalId);
            if (index >= 0) RemoveFavorite(index);
            else if (!TryAddFavorite(target, out reason) && !string.IsNullOrEmpty(reason))
                EditorUtility.DisplayDialog("InspectorDecorator", reason, "OK");
        }

        internal void RemoveFavorite(int index)
        {
            if (index < 0 || index >= favorites.Count) return;
            favorites.RemoveAt(index);
            SaveSettings();
        }

        internal void MoveFavorite(int index, int offset)
        {
            int destination = index + offset;
            if (index < 0 || index >= favorites.Count || destination < 0 || destination >= favorites.Count) return;
            FavoriteEntry entry = favorites[index];
            favorites.RemoveAt(index);
            favorites.Insert(destination, entry);
            SaveSettings();
        }
    }
}

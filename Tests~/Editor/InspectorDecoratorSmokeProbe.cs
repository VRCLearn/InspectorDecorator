using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace InspectorDecoratorValidation
{
    // Opt-in probe: run only in an isolated disposable Unity project.
    public static class SmokeProbe
    {
        private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy;
        private static object Invoke(object instance, string method, params object[] args)
        {
            try { return instance.GetType().GetMethod(method, Flags).Invoke(instance, args); }
            catch (TargetInvocationException error) { throw error.InnerException ?? error; }
        }
        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("InspectorDecorator: " + message);
        }
        private static string Id(object entry) { return (string)entry.GetType().GetField("globalId", Flags).GetValue(entry); }

        private static bool CanAdd(Type settingsType, Object target, out string reason)
        {
            object[] arguments = { target, null };
            bool allowed = (bool)settingsType.GetMethod("CanAddFavorite", Flags).Invoke(null, arguments);
            reason = (string)arguments[1];
            return allowed;
        }

        public static void Run()
        {
            Assembly assembly = AppDomain.CurrentDomain.GetAssemblies().Single(item => item.GetName().Name == "VRCLearn.InspectorDecorator.Editor");
            Type settingsType = assembly.GetType("InspectorDecorator.Editor.InspectorDecoratorData", true);
            object settings = settingsType.GetProperty("instance", Flags).GetValue(null);
            string originalSettings = EditorJsonUtility.ToJson((Object)settings);
            Scene originalActive = SceneManager.GetActiveScene();
            Object originalSelection = Selection.activeObject;
            string folder = "Assets/InspectorDecoratorSmoke-" + Guid.NewGuid().ToString("N");
            string scenePath = folder + "/Favorites.unity";
            Scene fixtureScene = default;
            EditorWindow fixedWindow = null;
            GameObject alternate = null;
            int nativeErrors = 0;
            Application.LogCallback captureErrors = (message, stack, type) => { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) nativeErrors++; };
            Application.logMessageReceived += captureErrors;
            try
            {
                AssetDatabase.CreateFolder("Assets", folder.Substring("Assets/".Length));
                var serialized = new SerializedObject((Object)settings);
                serialized.FindProperty("favorites").ClearArray();
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Invoke(settings, "SaveSettings");
                var favorites = (IList)settingsType.GetProperty("Favorites", Flags).GetValue(settings);

                fixtureScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(fixtureScene);
                var owner = new GameObject("Inspector Favorite");
                Check(!CanAdd(settingsType, owner, out string eligibilityReason), "Unsaved scene must fail the non-mutating add eligibility check.");
                Check(!string.IsNullOrEmpty(eligibilityReason), "Eligibility rejection must explain why.");
                object[] addArguments = { owner, null };
                Check(!(bool)Invoke(settings, "TryAddFavorite", addArguments), "Unsaved-scene favorite must be rejected.");
                Check(!string.IsNullOrEmpty((string)addArguments[1]), "Rejected favorites must explain why.");
                Check(EditorSceneManager.SaveScene(fixtureScene, scenePath), "Could not save fixture scene.");
                Check(CanAdd(settingsType, owner, out _) && CanAdd(settingsType, owner.transform, out _), "Saved scene objects and components must have add eligibility.");
                Check(favorites.Count == 0 && !fixtureScene.isDirty, "Eligibility checks mutated favorites or dirtied the saved scene.");
                Check((bool)Invoke(settings, "TryAddFavorite", new object[] { owner, null }), "Saved scene object was rejected.");
                Check((bool)Invoke(settings, "TryAddFavorite", new object[] { owner.transform, null }), "Saved component was rejected.");
                Check(!fixtureScene.isDirty, "Adding favorites dirtied the fixture scene.");
                Check(!(bool)Invoke(settings, "TryAddFavorite", new object[] { owner, null }), "Duplicate favorite was added.");
                Check((bool)Invoke(settings, "Contains", owner), "Existing favorite was not found.");

                var fresh = new GameObject("Unsaved New Object");
                EditorSceneManager.MarkSceneDirty(fixtureScene);
                Check(fixtureScene.isDirty, "Dirty-scene rejection requires a dirty fixture scene.");
                Check(!CanAdd(settingsType, fresh, out _) && !CanAdd(settingsType, fresh.transform, out _), "Dirty-scene objects and components must fail add eligibility.");
                Check(!(bool)Invoke(settings, "TryAddFavorite", new object[] { fresh, null }), "New object in a dirty saved scene must be rejected.");
                Check(!(bool)Invoke(settings, "TryAddFavorite", new object[] { fresh.transform, null }), "New component in a dirty saved scene must be rejected.");
                Check((bool)Invoke(settings, "Contains", owner), "Dirty scene hid an existing favorite.");
                Object.DestroyImmediate(fresh);
                EditorSceneManager.SaveScene(fixtureScene);

                string prefabPath = folder + "/Favorite.prefab";
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(owner, prefabPath);
                Check(prefab != null, "Could not save prefab fixture.");
                Check(CanAdd(settingsType, prefab, out _) && CanAdd(settingsType, prefab.transform, out _), "Saved prefab assets and components must have add eligibility.");
                var runtimeOnly = new Texture2D(1, 1);
                try
                {
                    Check(!CanAdd(settingsType, runtimeOnly, out eligibilityReason), "Runtime-only objects must fail add eligibility.");
                    Check(!string.IsNullOrEmpty(eligibilityReason), "Runtime-only rejection must explain why.");
                }
                finally { Object.DestroyImmediate(runtimeOnly); }
                Check((bool)Invoke(settings, "TryAddFavorite", new object[] { prefab, null }), "Prefab asset was rejected.");
                Check((bool)Invoke(settings, "TryAddFavorite", new object[] { prefab.transform, null }), "Prefab component was rejected.");
                Check(favorites.Count == 4, "Expected independent object, component, prefab and prefab-component favorites.");
                string[] originalFavoriteIds = favorites.Cast<object>().Select(Id).ToArray();
                string[] displaySettings = { "showHeader", "showComponentShortcuts", "showFavoritesButton", "dimDisabledComponents", "clickToToggleComponent" };
                Type displayType = assembly.GetType("InspectorDecorator.Editor.InspectorDecoratorSettings", true);
                var display = (Object)displayType.GetProperty("instance", Flags).GetValue(null);
                string beforeDisplay = EditorJsonUtility.ToJson(display);
                try
                {
                    foreach (string name in displaySettings) displayType.GetField(name, Flags).SetValue(display, false);
                    Invoke(display, "RestoreDisplayDefaults");
                    Check(displaySettings.All(name => (bool)displayType.GetField(name, Flags).GetValue(display)), "Restoring display defaults must enable all five options, including click-to-toggle.");
                }
                finally
                {
                    EditorJsonUtility.FromJsonOverwrite(beforeDisplay, display);
                    Invoke(display, "SaveSettings");
                }
                var restoredFavorites = (IList)settingsType.GetProperty("Favorites", Flags).GetValue(settings);
                Check(restoredFavorites.Cast<object>().Select(Id).SequenceEqual(originalFavoriteIds), "Restoring display defaults changed favorite identities or order.");
                string objectId = Id(favorites[0]);
                string componentId = Id(favorites[1]);
                Invoke(settings, "MoveFavorite", 0, 1);
                Check(Id(favorites[0]) == componentId && Id(favorites[1]) == objectId, "Reordering changed identity or failed.");
                string persisted = File.ReadAllText("UserSettings/UnityDecorator/InspectorDecorator.Data.asset");
                Check(persisted.Contains(objectId) && persisted.Contains(componentId), "Favorites were not saved to project-local UserSettings.");
                string movedPath = folder + "/Moved.prefab";
                Check(string.IsNullOrEmpty(AssetDatabase.MoveAsset(prefabPath, movedPath)), "Could not move prefab fixture.");
                Check((string)favorites[2].GetType().GetProperty("CurrentLocation", Flags).GetValue(favorites[2]) == movedPath, "Asset GUID did not survive a move.");

                Type windowType = assembly.GetType("InspectorDecorator.Editor.FocusedInspectorWindow", true);
                fixedWindow = (EditorWindow)ScriptableObject.CreateInstance(windowType);
                Invoke(fixedWindow, "SetTarget", owner.transform);
                alternate = new GameObject("Different Selection");
                Selection.activeObject = alternate;
                Check((Object)windowType.GetProperty("InspectedObject", Flags).GetValue(fixedWindow) == owner.transform, "Fixed inspector followed the main selection.");
                Object.DestroyImmediate(alternate);
                alternate = null;
                EditorSceneManager.SaveScene(fixtureScene);
                // Keep the fixed inspector alive while its scene is unloaded and reopened.

                object savedEntry = favorites[1];
                Check((Object)Invoke(savedEntry, "Resolve") == owner, "Saved object identity did not resolve.");
                EditorSceneManager.CloseScene(fixtureScene, true);
                fixtureScene = default;
                Check((Object)Invoke(savedEntry, "Resolve") == null, "Unloaded scene favorite should be unavailable.");
                Check(favorites.Count == 4, "Unloading a scene removed favorites.");
                fixtureScene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
                Check((Object)Invoke(savedEntry, "Resolve") != null, "Reopening the scene did not restore the favorite.");
                Object resolved = (Object)Invoke(savedEntry, "Resolve");
                Object.DestroyImmediate(resolved);
                Check((Object)Invoke(savedEntry, "Resolve") == null, "Deleted target did not become unavailable.");
                Check(favorites.Count == 4, "Deleting a target removed its bookmark automatically.");
                Invoke(settings, "RemoveFavorite", 1);
                Check(favorites.Count == 3, "Unavailable favorite could not be removed.");
                Check(nativeErrors == 0, "Native scene lifecycle errors occurred while the fixed inspector stayed open.");
                Debug.Log("InspectorDecorator smoke probe passed: identity, unsaved rejection, deduplication, order, persistence, GUID moves, fixed target and unavailable favorites.");
            }
            finally
            {
                Application.logMessageReceived -= captureErrors;
                if (fixedWindow != null) Object.DestroyImmediate(fixedWindow);
                if (alternate != null) Object.DestroyImmediate(alternate);
                if (fixtureScene.IsValid() && fixtureScene.isLoaded) EditorSceneManager.CloseScene(fixtureScene, true);
                if (originalActive.IsValid() && originalActive.isLoaded) SceneManager.SetActiveScene(originalActive);
                Selection.activeObject = originalSelection;
                EditorJsonUtility.FromJsonOverwrite(originalSettings, (Object)settings);
                Invoke(settings, "SaveSettings");
                AssetDatabase.DeleteAsset(folder);
            }
        }
    }
}

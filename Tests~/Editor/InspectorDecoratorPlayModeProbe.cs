// Copyright (c) 2026 VRCLearn.
using System;
using System.Collections;
using System.Collections.Generic;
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
    // Opt-in only. Copy into Assets/Editor of a marked disposable project.
    [InitializeOnLoad]
    public static class PlayModeProbe
    {
        private const string StateKey = "com.vrclearn.inspectordecorator.playmode-probe.state";
        private const string FinishedKey = "com.vrclearn.inspectordecorator.playmode-probe.finished";
        private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.FlattenHierarchy;
        private static readonly string DomainToken = Guid.NewGuid().ToString("N");
        private static double nextPoll;

        [Serializable] private sealed class SavedScene
        {
            public string path;
            public bool isLoaded, isActive;
        }
        [Serializable] private sealed class State
        {
            public string projectRoot, runId, stage, settingsJson, settingsBackup;
            public string fixturePath, fixtureGuid, scenePath, sceneGuid, ownerName, assetGuid;
            public string editDomain, playDomain, originalActiveSelection;
            public string[] originalSelection;
            public SavedScene[] originalScenes;
            public bool emptyUntitled, originalFileExisted;
            public bool enteredPlayMode, exitedPlayMode, enterDomainReloaded, exitDomainReloaded;
            public bool enteredSignal, exitedSignal;
            public bool settingsJsonRestored, settingsFileRestored, sceneSetupRestored, fixtureRemoved;
            public int originalFavoriteCount;
            public long deadline;
            public List<string> checks = new List<string>();
            public List<string> errors = new List<string>();
        }
        [Serializable] private sealed class Report
        {
            public string unityVersion, completedAt, runId;
            public bool passed, enteredPlayMode, exitedPlayMode, enterDomainReloaded, exitDomainReloaded;
            public bool settingsJsonRestored, settingsFileRestored, sceneSetupRestored, fixtureRemoved;
            public string[] checks, errors;
        }

        static PlayModeProbe()
        {
            if (!string.IsNullOrEmpty(SessionState.GetString(StateKey, string.Empty))) Subscribe();
        }

        public static void Run()
        {
            State active = ReadState();
            if (active != null)
            {
                ValidateScope(active.projectRoot);
                Subscribe();
                return;
            }
            if (SessionState.GetBool(FinishedKey, false)) return;
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            ValidateScope(projectRoot);
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Start the disposable PlayMode probe in Edit Mode.");
            if (EditorSettings.enterPlayModeOptionsEnabled &&
                (EditorSettings.enterPlayModeOptions & (EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload)) != 0)
                throw new InvalidOperationException("The probe requires normal domain and scene reload; it does not change EditorSettings.");

            SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
            bool emptyUntitled = setup.Length == 1 && string.IsNullOrEmpty(setup[0].path) &&
                SceneManager.GetActiveScene().rootCount == 0 && !SceneManager.GetActiveScene().isDirty;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isDirty || (!emptyUntitled && string.IsNullOrEmpty(scene.path)))
                    throw new InvalidOperationException("The disposable project's original scenes must be saved and clean, or one clean empty Untitled scene.");
            }
            string runId = Guid.NewGuid().ToString("N");
            string output = Path.Combine(projectRoot, "Logs/InspectorPlayMode", runId);
            Directory.CreateDirectory(output);
            string settingsFile = Path.Combine(projectRoot, "UserSettings/UnityDecorator/InspectorDecorator.Data.asset");
            var state = new State
            {
                projectRoot = projectRoot, runId = runId, stage = "Setup", editDomain = DomainToken,
                fixturePath = "Assets/__InspectorDecoratorPlayMode_" + runId,
                ownerName = "Saved Inspector Favorite " + runId,
                settingsBackup = Path.Combine(output, "InspectorDecorator.before.asset"),
                originalFileExisted = File.Exists(settingsFile), emptyUntitled = emptyUntitled,
                originalScenes = setup.Select(scene => new SavedScene {path = scene.path, isLoaded = scene.isLoaded, isActive = scene.isActive}).ToArray(),
                originalSelection = Selection.objects.Select(Identity).ToArray(),
                originalActiveSelection = Identity(Selection.activeObject), deadline = Deadline()
            };
            if (state.originalFileExisted) File.Copy(settingsFile, state.settingsBackup, true);
            Object settings = Settings();
            state.settingsJson = EditorJsonUtility.ToJson(settings);
            state.originalFavoriteCount = FavoriteCount(settings);
            WriteState(state);
            Subscribe();
        }

        private static void ValidateScope(string expectedRoot)
        {
            string current = Path.GetFullPath(Path.Combine(Application.dataPath, "..")).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (!string.Equals(current, expectedRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar), StringComparison.OrdinalIgnoreCase) ||
                string.Equals(Path.GetFileName(current), "Test-Avatar", StringComparison.OrdinalIgnoreCase) ||
                !File.Exists(Path.Combine(current, "ProjectSettings/InspectorDecoratorValidation.enabled")))
                throw new InvalidOperationException("Run only in a marked disposable project; Test-Avatar is excluded.");
        }

        private static long Deadline() => DateTime.UtcNow.AddSeconds(120).Ticks;
        private static Type SettingsType() => Type.GetType("InspectorDecorator.Editor.InspectorDecoratorData, VRCLearn.InspectorDecorator.Editor", true);
        private static Object Settings() => (Object)SettingsType().GetProperty("instance", Flags).GetValue(null);
        private static int FavoriteCount(Object settings) => ((ICollection)SettingsType().GetProperty("Favorites", Flags).GetValue(settings)).Count;
        private static object Invoke(Object settings, string method, params object[] args)
        {
            try { return SettingsType().GetMethod(method, Flags).Invoke(settings, args); }
            catch (TargetInvocationException error) { throw error.InnerException ?? error; }
        }
        private static string Identity(Object target) => target == null ? string.Empty : GlobalObjectId.GetGlobalObjectIdSlow(target).ToString();
        private static Object Resolve(string value) => GlobalObjectId.TryParse(value, out var id) ? GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id) : null;

        private static void Subscribe()
        {
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Application.logMessageReceived -= OnLog;
            Application.logMessageReceived += OnLog;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }
        private static State ReadState()
        {
            string json = SessionState.GetString(StateKey, string.Empty);
            return string.IsNullOrEmpty(json) ? null : JsonUtility.FromJson<State>(json);
        }
        private static void WriteState(State state)
        {
            State previous = ReadState();
            if (previous != null && previous.runId == state.runId)
                foreach (string error in previous.errors)
                    if (!state.errors.Contains(error)) state.errors.Add(error);
            string json = JsonUtility.ToJson(state, true);
            SessionState.SetString(StateKey, json);
            string checkpoint = Path.Combine(state.projectRoot, "Logs/InspectorPlayMode", state.runId, "state.json");
            Directory.CreateDirectory(Path.GetDirectoryName(checkpoint));
            File.WriteAllText(checkpoint, json);
        }
        private static void Check(State state, bool passed, string message)
        {
            if (!passed) throw new InvalidOperationException(message);
            state.checks.Add(message);
        }

        private static void Tick()
        {
            if (EditorApplication.timeSinceStartup < nextPoll || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            nextPoll = EditorApplication.timeSinceStartup + 0.1;
            State state = ReadState();
            if (state == null) return;
            try { ValidateScope(state.projectRoot); }
            catch
            {
                // Never operate on or close a different project after a project switch.
                EditorApplication.update -= Tick;
                Application.logMessageReceived -= OnLog;
                EditorApplication.playModeStateChanged -= OnPlayModeChanged;
                SessionState.EraseString(StateKey);
                return;
            }
            try
            {
                if (DateTime.UtcNow.Ticks > state.deadline) throw new TimeoutException("PlayMode probe timed out in stage " + state.stage);
                if (state.stage == "Setup")
                {
                    state.fixtureGuid = AssetDatabase.CreateFolder("Assets", Path.GetFileName(state.fixturePath));
                    state.scenePath = state.fixturePath + "/Favorite.unity";
                    WriteState(state);
                    Scene fixture = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    var owner = new GameObject(state.ownerName);
                    Check(state, EditorSceneManager.SaveScene(fixture, state.scenePath), "Saved the dedicated fixture scene before bookmarking.");
                    state.sceneGuid = AssetDatabase.AssetPathToGUID(state.scenePath);
                    var asset = new Texture2D(2, 2) {name = "Inspector Asset Favorite " + state.runId};
                    string assetPath = state.fixturePath + "/Favorite.asset";
                    AssetDatabase.CreateAsset(asset, assetPath);
                    state.assetGuid = AssetDatabase.AssetPathToGUID(assetPath);
                    Object settings = Settings();
                    Check(state, (bool)Invoke(settings, "TryAddFavorite", new object[] {owner, null}), "Saved scene GO can be bookmarked in Edit Mode.");
                    Check(state, (bool)Invoke(settings, "TryAddFavorite", new object[] {asset, null}), "Persistent asset can be bookmarked in Edit Mode.");
                    Check(state, (bool)Invoke(settings, "Contains", owner) && (bool)Invoke(settings, "Contains", asset), "Both dedicated favorites exist before entering PlayMode.");
                    Check(state, !fixture.isDirty, "Bookmarking did not modify the saved fixture scene.");
                    state.stage = "Entering";
                    state.deadline = Deadline();
                    WriteState(state);
                    EditorApplication.isPlaying = true;
                    return;
                }
                if (state.stage == "Entering")
                {
                    if (!EditorApplication.isPlaying || !state.enteredSignal) return;
                    GameObject owner = GameObject.Find(state.ownerName);
                    if (owner == null) return;
                    state.enteredPlayMode = true;
                    state.enterDomainReloaded = DomainToken != state.editDomain;
                    Check(state, state.enterDomainReloaded, "SessionState resumed after the real Enter PlayMode domain reload.");
                    state.playDomain = DomainToken;
                    Object settings = Settings();
                    Object asset = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(state.assetGuid));
                    Check(state, owner != null && owner.scene.path == state.scenePath, "Found the actual PlayMode clone of the saved scene GO.");
                    Check(state, (bool)Invoke(settings, "Contains", owner), "Existing saved-scene GO favorite remains checked in PlayMode.");
                    Invoke(settings, "ToggleFavorite", owner);
                    Check(state, !(bool)Invoke(settings, "Contains", owner), "Toggling an existing scene favorite removes it during PlayMode without an add dialog.");
                    int count = FavoriteCount(settings);
                    var runtime = new GameObject("Runtime Only " + state.runId);
                    object[] canAdd = {runtime, null};
                    Check(state, !(bool)Invoke(null, "CanAddFavorite", canAdd) && !string.IsNullOrEmpty((string)canAdd[1]), "A runtime GO is rejected by CanAddFavorite with a reason.");
                    object[] tryAdd = {runtime, null};
                    Check(state, !(bool)Invoke(settings, "TryAddFavorite", tryAdd), "A runtime GO is rejected by TryAddFavorite.");
                    Check(state, FavoriteCount(settings) == count, "Runtime rejection did not add a favorite.");
                    Object.Destroy(runtime);
                    Check(state, asset != null && (bool)Invoke(settings, "Contains", asset), "Persistent asset favorite remains available during PlayMode.");
                    Invoke(settings, "ToggleFavorite", asset);
                    Check(state, !(bool)Invoke(settings, "Contains", asset), "Persistent asset favorite can be removed during PlayMode.");
                    Check(state, (bool)Invoke(null, "CanAddFavorite", new object[] {asset, null}), "Persistent assets remain eligible for bookmarking during PlayMode.");
                    Check(state, (bool)Invoke(settings, "TryAddFavorite", new object[] {asset, null}) && (bool)Invoke(settings, "Contains", asset), "Persistent asset favorite can be added again during PlayMode.");
                    state.stage = "Exiting";
                    state.deadline = Deadline();
                    WriteState(state);
                    EditorApplication.isPlaying = false;
                    return;
                }
                if (state.stage == "Exiting")
                {
                    if (EditorApplication.isPlayingOrWillChangePlaymode || !state.exitedSignal) return;
                    GameObject owner = GameObject.Find(state.ownerName);
                    if (owner == null) return;
                    state.exitedPlayMode = true;
                    state.exitDomainReloaded = DomainToken != state.playDomain;
                    // Exiting is proved by the real editor event. A second domain
                    // reload is recorded, but is not an additional API precondition.
                    Check(state, state.exitedSignal && !EditorApplication.isPlaying, "Observed real EnteredEditMode and retained the original session state after exiting PlayMode.");
                    Object settings = Settings();
                    Object asset = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(state.assetGuid));
                    Check(state, owner != null && !(bool)Invoke(settings, "Contains", owner), "The scene favorite removal survives the return to Edit Mode.");
                    Check(state, asset != null && (bool)Invoke(settings, "Contains", asset), "The asset favorite survives the return to Edit Mode.");
                    Check(state, !owner.scene.isDirty, "PlayMode checks did not modify the saved Edit Mode scene.");
                    Finish(state);
                    return;
                }
                if (state.stage == "CleanupAfterExit" && !EditorApplication.isPlayingOrWillChangePlaymode) Finish(state);
            }
            catch (Exception error)
            {
                state.errors.Add(error.ToString());
                state.stage = "CleanupAfterExit";
                state.deadline = Deadline();
                WriteState(state);
                if (EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.isPlaying = false;
                else Finish(state);
            }
        }

        private static void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            State state = ReadState();
            if (state == null || state.errors.Count >= 20) return;
            state.errors.Add(message + "\n" + stack);
            WriteState(state);
        }
        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            State state = ReadState();
            if (state == null) return;
            if (change == PlayModeStateChange.EnteredPlayMode) state.enteredSignal = true;
            else if (change == PlayModeStateChange.EnteredEditMode) state.exitedSignal = true;
            else return;
            WriteState(state);
        }

        private static void Finish(State state)
        {
            EditorApplication.update -= Tick;
            try { ValidateScope(state.projectRoot); }
            catch
            {
                Application.logMessageReceived -= OnLog;
                EditorApplication.playModeStateChanged -= OnPlayModeChanged;
                SessionState.EraseString(StateKey);
                return;
            }
            Attempt(state, "Scene restoration", () =>
            {
                if (state.emptyUntitled) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                else EditorSceneManager.RestoreSceneManagerSetup(state.originalScenes.Select(scene => new SceneSetup {path = scene.path, isLoaded = scene.isLoaded, isActive = scene.isActive}).ToArray());
                SceneSetup[] restored = EditorSceneManager.GetSceneManagerSetup();
                state.sceneSetupRestored = state.emptyUntitled
                    ? restored.Length == 1 && string.IsNullOrEmpty(restored[0].path) && SceneManager.GetActiveScene().rootCount == 0
                    : restored.Length == state.originalScenes.Length && restored.Select((scene, i) => scene.path == state.originalScenes[i].path && scene.isLoaded == state.originalScenes[i].isLoaded && scene.isActive == state.originalScenes[i].isActive).All(value => value);
                Check(state, state.sceneSetupRestored, "Restored the original saved scene setup.");
            });
            Attempt(state, "Settings JSON restoration", () =>
            {
                Object settings = Settings();
                EditorJsonUtility.FromJsonOverwrite(state.settingsJson, settings);
                Invoke(settings, "SaveSettings");
                state.settingsJsonRestored = EditorJsonUtility.ToJson(settings) == state.settingsJson;
                Check(state, state.settingsJsonRestored && FavoriteCount(settings) == state.originalFavoriteCount, "Restored the original settings JSON and favorite count.");
            });
            Attempt(state, "Personal file restoration", () =>
            {
                string settingsFile = Path.Combine(state.projectRoot, "UserSettings/UnityDecorator/InspectorDecorator.Data.asset");
                if (state.originalFileExisted)
                {
                    byte[] bytes = File.ReadAllBytes(state.settingsBackup);
                    File.WriteAllBytes(settingsFile, bytes);
                    state.settingsFileRestored = File.ReadAllBytes(settingsFile).SequenceEqual(bytes);
                }
                else
                {
                    if (File.Exists(settingsFile)) File.Delete(settingsFile);
                    state.settingsFileRestored = !File.Exists(settingsFile);
                }
                EditorUtility.ClearDirty(Settings());
                Check(state, state.settingsFileRestored, "Restored the personal settings file byte-for-byte, including original absence.");
            });
            Attempt(state, "Fixture cleanup", () =>
            {
                if (!string.IsNullOrEmpty(state.fixtureGuid))
                {
                    string currentPath = AssetDatabase.GUIDToAssetPath(state.fixtureGuid);
                    Check(state, currentPath == state.fixturePath && currentPath == "Assets/__InspectorDecoratorPlayMode_" + state.runId, "Fixture cleanup resolves only the dedicated asset GUID and exact unique path.");
                    Check(state, !SceneManager.GetSceneByPath(state.scenePath).isLoaded, "Fixture scene is unloaded before deleting its dedicated assets.");
                    state.fixtureRemoved = AssetDatabase.DeleteAsset(currentPath);
                    Check(state, state.fixtureRemoved, "Removed only the dedicated fixture asset directory.");
                }
                else state.fixtureRemoved = !AssetDatabase.IsValidFolder(state.fixturePath);
            });
            Attempt(state, "Selection restoration", () =>
            {
                Object[] selection = state.originalSelection.Select(Resolve).Where(target => target != null).ToArray();
                Object active = Resolve(state.originalActiveSelection);
                Selection.objects = active == null ? selection : new[] {active}.Concat(selection.Where(target => target != active)).ToArray();
            });
            State captured = ReadState();
            if (captured != null)
                foreach (string error in captured.errors)
                    if (!state.errors.Contains(error)) state.errors.Add(error);
            Application.logMessageReceived -= OnLog;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            bool passed = state.errors.Count == 0 && state.enteredPlayMode && state.exitedPlayMode && state.enterDomainReloaded && state.sceneSetupRestored && state.settingsJsonRestored && state.settingsFileRestored && state.fixtureRemoved;
            var report = new Report
            {
                unityVersion = Application.unityVersion, completedAt = DateTimeOffset.Now.ToString("o"), runId = state.runId, passed = passed,
                enteredPlayMode = state.enteredPlayMode, exitedPlayMode = state.exitedPlayMode, enterDomainReloaded = state.enterDomainReloaded, exitDomainReloaded = state.exitDomainReloaded,
                sceneSetupRestored = state.sceneSetupRestored, settingsJsonRestored = state.settingsJsonRestored, settingsFileRestored = state.settingsFileRestored, fixtureRemoved = state.fixtureRemoved,
                checks = state.checks.ToArray(), errors = state.errors.ToArray()
            };
            string output = Path.Combine(state.projectRoot, "Logs/InspectorPlayMode/final.json");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            File.WriteAllText(output, JsonUtility.ToJson(report, true));
            WriteState(state);
            SessionState.EraseString(StateKey);
            SessionState.SetBool(FinishedKey, true);
            EditorApplication.Exit(passed ? 0 : 1);
        }
        private static void Attempt(State state, string step, Action action)
        {
            try { action(); }
            catch (Exception error) { state.errors.Add(step + ": " + error); }
        }
    }
}

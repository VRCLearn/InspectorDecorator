using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace InspectorDecorator.Editor
{
    internal sealed class FocusedInspectorWindow : EditorWindow
    {
        [SerializeField] private Object inspectedObject;
        [SerializeField] private string globalId;
        private readonly List<UnityEditor.Editor> editors = new List<UnityEditor.Editor>();
        private ScrollView body;
        private int structureHash;
        private bool showingTarget;
        private bool refreshQueued;
        private bool forceRebuild;
        private bool active;
        internal Object InspectedObject => inspectedObject;

        internal static FocusedInspectorWindow Open(Object target)
        {
            if (target == null) return null;
            foreach (var existing in Resources.FindObjectsOfTypeAll<FocusedInspectorWindow>())
            {
                if (existing.inspectedObject != target) continue;
                existing.Show(); existing.Focus(); return existing;
            }
            var window = CreateInstance<FocusedInspectorWindow>();
            window.minSize = new Vector2(300, 180);
            window.SetTarget(target);
            window.Show();
            return window;
        }

        [MenuItem("Tools/InspectorDecorator/Inspect Selection", false, 10)]
        private static void InspectSelection() { Open(Selection.activeObject); }
        [MenuItem("Tools/InspectorDecorator/Inspect Selection", true)]
        private static bool ValidateInspectSelection() { return Selection.activeObject != null; }

        private void OnEnable()
        {
            active = true;
            InspectorDecoratorSettings.Changed += OnFavoritesChanged;
            Undo.undoRedoPerformed += OnUndoRedo;
            EditorApplication.hierarchyChanged += OnHierarchyChanged;
            EditorApplication.projectChanged += OnHierarchyChanged;
            EditorSceneManager.sceneOpened += OnSceneOpened;
            EditorSceneManager.sceneClosed += OnSceneClosed;
            QueueRefresh(true);
        }

        private void OnDisable()
        {
            active = false;
            EditorApplication.delayCall -= RefreshAfterSceneEvents;
            refreshQueued = false;
            forceRebuild = false;
            InspectorDecoratorSettings.Changed -= OnFavoritesChanged;
            Undo.undoRedoPerformed -= OnUndoRedo;
            EditorApplication.hierarchyChanged -= OnHierarchyChanged;
            EditorApplication.projectChanged -= OnHierarchyChanged;
            EditorSceneManager.sceneOpened -= OnSceneOpened;
            EditorSceneManager.sceneClosed -= OnSceneClosed;
            DisposeEditors();
        }

        internal void SetTarget(Object target)
        {
            inspectedObject = target;
            globalId = InspectorDecoratorSettings.TryDescribe(target, out var entry, out _) ? entry.globalId : string.Empty;
            titleContent = new GUIContent(target != null ? target.name : "Fixed Inspector", EditorGUIUtility.ObjectContent(target, target != null ? target.GetType() : typeof(Object)).image);
            Rebuild();
        }

        public void CreateGUI()
        {
            rootVisualElement.Clear();
            var toolbar = new IMGUIContainer(DrawToolbar);
            toolbar.style.height = 24;
            toolbar.style.flexShrink = 0;
            rootVisualElement.Add(toolbar);
            body = new ScrollView();
            body.style.flexGrow = 1;
            body.style.paddingLeft = body.style.paddingRight = 5;
            body.style.paddingTop = body.style.paddingBottom = 5;
            rootVisualElement.Add(body);
            Rebuild();
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label(new GUIContent("Fixed", "This inspector keeps its target when the main selection changes."), EditorStyles.miniLabel, GUILayout.Width(36));
                using (new EditorGUI.DisabledScope(inspectedObject == null))
                {
                    if (GUILayout.Button(new GUIContent(InspectorDecoratorSettings.instance.Contains(inspectedObject) ? "★" : "☆", "Toggle favorite"), EditorStyles.toolbarButton, GUILayout.Width(25)))
                        InspectorDecoratorSettings.instance.ToggleFavorite(inspectedObject);
                    if (GUILayout.Button("Locate", EditorStyles.toolbarButton, GUILayout.Width(48)))
                    {
                        Selection.activeObject = inspectedObject;
                        EditorGUIUtility.PingObject(inspectedObject);
                    }
                }
                GUILayout.FlexibleSpace();
                if (GUILayout.Button(new GUIContent("Use Selection", "Explicitly replace this inspector's target"), EditorStyles.toolbarButton, GUILayout.Width(86)) && Selection.activeObject != null)
                {
                    Object target = Selection.activeObject;
                    EditorApplication.delayCall += () => { if (this != null && target != null) SetTarget(target); };
                }
            }
        }

        private void Rebuild()
        {
            if (body == null) return;
            body.Clear();
            DisposeEditors();
            showingTarget = inspectedObject != null;
            structureHash = GetStructureHash();
            if (!showingTarget)
            {
                var unavailable = new Label("The target is unavailable. Reopen its scene or choose Use Selection.");
                unavailable.style.whiteSpace = WhiteSpace.Normal;
                unavailable.style.marginTop = 8;
                body.Add(unavailable);
                return;
            }
            if (inspectedObject is GameObject owner)
            {
                var gameObjectEditor = UnityEditor.Editor.CreateEditor(owner);
                if (gameObjectEditor != null)
                {
                    editors.Add(gameObjectEditor);
                    body.Add(new IMGUIContainer(() =>
                    {
                        if (gameObjectEditor == null || gameObjectEditor.target == null) return;
                        InspectorDecoratorHeader.DrawingFocusedHeader = true;
                        try { gameObjectEditor.DrawHeader(); }
                        finally { InspectorDecoratorHeader.DrawingFocusedHeader = false; }
                    }));
                }
                foreach (Component component in owner.GetComponents<Component>())
                {
                    if (component != null) AddInspector(component);
                    else body.Add(new HelpBox("Missing script", HelpBoxMessageType.Warning));
                }
            }
            else AddInspector(inspectedObject);
        }

        private void AddInspector(Object target)
        {
            var editor = UnityEditor.Editor.CreateEditor(target);
            if (editor == null) return;
            editors.Add(editor);
            var content = new InspectorElement(editor);
            bool expanded = true;
            body.Add(new IMGUIContainer(() =>
            {
                if (target == null) return;
                expanded = EditorGUILayout.InspectorTitlebar(expanded, target);
                content.style.display = expanded ? DisplayStyle.Flex : DisplayStyle.None;
            }));
            body.Add(content);
        }

        private int GetStructureHash()
        {
            if (!(inspectedObject is GameObject owner)) return inspectedObject != null ? inspectedObject.GetInstanceID() : 0;
            unchecked
            {
                int hash = owner.GetInstanceID();
                foreach (Component component in owner.GetComponents<Component>()) hash = hash * 31 + (component != null ? component.GetInstanceID() : 0);
                return hash;
            }
        }

        private void OnHierarchyChanged() { QueueRefresh(false); }
        private void OnSceneOpened(Scene scene, OpenSceneMode mode) { QueueRefresh(false); }
        private void OnSceneClosed(Scene scene) { QueueRefresh(false); }
        private void OnUndoRedo() { QueueRefresh(true); }
        private void OnFavoritesChanged() { Repaint(); }

        private void QueueRefresh(bool rebuild)
        {
            forceRebuild |= rebuild;
            if (!active || refreshQueued) return;
            refreshQueued = true;
            EditorApplication.delayCall += RefreshAfterSceneEvents;
        }

        private void RefreshAfterSceneEvents()
        {
            refreshQueued = false;
            if (!active || this == null) return;
            bool rebuild = forceRebuild;
            forceRebuild = false;
            // Scene callbacks can run during native object teardown. Resolve only
            // after the Editor has finished that operation, and coalesce its events.
            if (inspectedObject == null && !string.IsNullOrEmpty(globalId) && GlobalObjectId.TryParse(globalId, out var id))
                inspectedObject = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id);
            if (rebuild || showingTarget != (inspectedObject != null) || structureHash != GetStructureHash()) Rebuild();
        }

        private void OnInspectorUpdate()
        {
            if (showingTarget != (inspectedObject != null)) QueueRefresh(false);
            foreach (var editor in editors) if (editor != null && editor.RequiresConstantRepaint()) { Repaint(); break; }
        }
        private void DisposeEditors()
        {
            foreach (var editor in editors) if (editor != null) DestroyImmediate(editor);
            editors.Clear();
        }
    }
}

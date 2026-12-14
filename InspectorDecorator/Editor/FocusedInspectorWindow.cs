// Copyright (c) 2026 VRCLearn.
using System.Reflection;
using UnityEditor;
using UnityEngine;
#if UNITY_2022_1_OR_NEWER
using UnityEditor.UIElements;
using UnityEngine.UIElements;
#endif

namespace InspectorDecorator.Editor
{
    internal sealed class FocusedInspectorWindow : EditorWindow
    {
        private const float Width = 420f;
        private const float HeaderHeight = 24f;
        private const float MinHeight = 56f;
        private const float MaxHeight = 480f;
        private const float HeaderActionSize = 20f;
        private const float HeaderActionInset = 4f;
#if UNITY_2022_1_OR_NEWER
        private const float FrameWidth = 1f;
        private const float BodyPadding = 5f;
        private static FocusedInspectorWindow pendingWindow;
#endif
        private static FocusedInspectorWindow transientWindow;
        private static GUIStyle closeButtonStyle;
        private static GUIContent closeButtonContent;
        private static bool closeButtonDarkSkin;
        private static Texture2D pinArtwork;
        private static readonly GUIContent PinContent = SettingsLocalization.Content(string.Empty, "Pin");
        private static readonly GUIContent UnpinContent = SettingsLocalization.Content(string.Empty, "Unpin");
        private static readonly FieldInfo WindowHost = typeof(EditorWindow).GetField("m_Parent", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly PropertyInfo HostContainer = WindowHost?.FieldType.GetProperty("window", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        private static readonly PropertyInfo ContainerPosition = HostContainer?.PropertyType.GetProperty("position");
#if UNITY_EDITOR_WIN
        private static readonly MethodInfo SendCaptionEvent = HostContainer?.PropertyType.GetMethod("SendCaptionEvent", new[] { typeof(bool) });
#endif

        [SerializeField] private Object inspectedObject;
        [SerializeField] private string globalId;
        private readonly System.Collections.Generic.List<UnityEditor.Editor> childEditors = new System.Collections.Generic.List<UnityEditor.Editor>();
        private readonly System.Collections.Generic.Dictionary<int, bool> componentExpanded = new System.Collections.Generic.Dictionary<int, bool>();
        private ScrollView body;
        private int structureHash;
        private bool showingTarget;
        private bool refreshQueued;
        private bool forceRebuild;
        private bool active;
        internal Object InspectedObject => inspectedObject;
        [SerializeField] private bool pinned;
        [SerializeField] private Rect popupBounds;
        private UnityEditor.Editor inspector;
        private GUIContent headerTitle;
        private Texture titleIcon;
        private Vector2 pointerStart;
        private Vector2 windowStart;
        private bool boundsQueued;
#if UNITY_2022_1_OR_NEWER
        private VisualElement fields;
        private VisualElement measuringArea;
        private Vector2 openingAnchor;
        private bool openingQueued;
#endif
#if !UNITY_2022_1_OR_NEWER
        private Vector2 scroll;
#endif

        internal static Vector2 GetAnchor(Rect icon)
        {
            Vector2 anchor = GUIUtility.GUIToScreenPoint(new Vector2(icon.xMax, icon.yMin));
            EditorWindow hierarchy = focusedWindow;
            if (hierarchy != null && (hierarchy.GetType().Name == "SceneHierarchyWindow" || hierarchy.GetType().Name == "InspectorWindow"))
                anchor.x = hierarchy.position.xMax;
            anchor.x += 6f;
            return anchor;
        }

        internal static FocusedInspectorWindow Open(Object target)
        {
            EditorWindow source = focusedWindow;
            Vector2 anchor = source != null ? new Vector2(source.position.xMax + 6f, source.position.y) : new Vector2(100f, 100f);
            return Open(target, anchor);
        }

        internal static FocusedInspectorWindow Open(Object target, Vector2 anchor)
        {
            if (target == null) return null;
            EditorWindow source = focusedWindow;
            var window = CreateInstance<FocusedInspectorWindow>();
            window.minSize = new Vector2(Width, MinHeight);
            window.maxSize = new Vector2(Width, MaxHeight);
            window.SetTarget(target);
            if (pendingWindow != null) DestroyImmediate(pendingWindow);
            pendingWindow = window;
            EditorApplication.delayCall += () =>
            {
                if (window == null || pendingWindow != window || target == null) return;
                window.MeasureBeforeShowing(source, anchor);
            };
            return window;
        }

        [MenuItem("Tools/UnityDecorator/InspectorDecorator/Inspect Selection", false, 21)]
        private static void InspectSelection() { Open(Selection.activeObject); }
        [MenuItem("Tools/UnityDecorator/InspectorDecorator/Inspect Selection", true)]
        private static bool ValidateInspectSelection() { return Selection.activeObject != null; }

        internal void SetTarget(Object target)
        {
            inspectedObject = target;
            globalId = InspectorDecoratorData.TryDescribe(target, out var entry, out _) ? entry.globalId : string.Empty;
            headerTitle = null;
            titleIcon = null;
            titleContent = new GUIContent(target != null ? ObjectNames.GetInspectorTitle(target) : "InspectorDecorator");
            if (body != null) RebuildFields();
        }

        private void ShowAt(Vector2 anchor, float height)
        {
            if (transientWindow != null)
                transientWindow.Close();

            popupBounds = InspectorDecoratorStyle.FitPopupToDesktop(anchor, new Vector2(Width, height));
            position = popupBounds;
            transientWindow = this;
            ShowPopup();
        }

#if UNITY_2022_1_OR_NEWER
        private void MeasureBeforeShowing(EditorWindow source, Vector2 anchor)
        {
            openingAnchor = anchor;
            if (source == null || source is FocusedInspectorWindow || source.rootVisualElement.panel == null)
            {
                var hierarchyType = typeof(EditorWindow).Assembly.GetType("UnityEditor.SceneHierarchyWindow");
                if (hierarchyType != null)
                {
                    foreach (EditorWindow hierarchy in Resources.FindObjectsOfTypeAll(hierarchyType))
                    {
                        if (hierarchy.rootVisualElement.panel == null)
                            continue;
                        source = hierarchy;
                        break;
                    }
                }
            }

            if (source == null || source is FocusedInspectorWindow || source.rootVisualElement.panel == null)
            {
                pendingWindow = null;
                ShowAt(anchor, 300f);
                return;
            }

            fields = CreateInspectorFields();
            measuringArea = new VisualElement { pickingMode = PickingMode.Ignore };
            measuringArea.style.position = Position.Absolute;
            measuringArea.style.left = -Width;
            measuringArea.style.width = Width - 2f * (FrameWidth + BodyPadding);
            measuringArea.style.opacity = 0f;
            measuringArea.RegisterCallback<DetachFromPanelEvent>(OnMeasuringAreaDetached);
            fields.RegisterCallback<GeometryChangedEvent>(OnOpeningLayout);
            measuringArea.Add(fields);
            source.rootVisualElement.Add(measuringArea);
            source.Repaint();
        }

        private void OnOpeningLayout(GeometryChangedEvent evt)
        {
            if (openingQueued || !IsMeasured(evt.newRect))
                return;

            openingQueued = true;
            EditorApplication.delayCall += ShowMeasured;
        }

        private void ShowMeasured()
        {
            if (pendingWindow != this || inspectedObject == null)
                return;

            float height = GetPopupHeight(fields.layout.height);
            fields.UnregisterCallback<GeometryChangedEvent>(OnOpeningLayout);
            measuringArea.UnregisterCallback<DetachFromPanelEvent>(OnMeasuringAreaDetached);
            fields.RemoveFromHierarchy();
            measuringArea.RemoveFromHierarchy();
            measuringArea = null;
            pendingWindow = null;
            ShowAt(openingAnchor, height);
        }

        private void OnMeasuringAreaDetached(DetachFromPanelEvent evt)
        {
            if (evt.target == measuringArea)
                EditorApplication.delayCall += DiscardMeasurement;
        }

        private void DiscardMeasurement()
        {
            if (pendingWindow == this)
                DestroyImmediate(this);
        }

        private VisualElement CreateInspectorFields()
        {
            if (inspectedObject == null)
            {
                var unavailable = new Label(SettingsLocalization.Text("The target is unavailable. Reopen its scene."));
                unavailable.style.whiteSpace = WhiteSpace.Normal;
                return unavailable;
            }
            if (inspectedObject is GameObject owner)
            {
                var group = new VisualElement();
                group.style.flexShrink = 0f;
                foreach (Component child in owner.GetComponents<Component>())
                {
                    if (child == null)
                    {
                        group.Add(new HelpBox(SettingsLocalization.Text("Missing Script"), HelpBoxMessageType.Warning));
                        continue;
                    }
                    var editor = UnityEditor.Editor.CreateEditor(child);
                    if (editor == null) continue;
                    childEditors.Add(editor);
                    var content = new InspectorElement(editor);
                    int componentId = child.GetInstanceID();
                    bool expanded = !componentExpanded.TryGetValue(componentId, out bool previousExpanded) || previousExpanded;
                    content.style.display = expanded ? DisplayStyle.Flex : DisplayStyle.None;
                    group.Add(new IMGUIContainer(() =>
                    {
                        if (child == null) return;
                        bool nextExpanded = EditorGUILayout.InspectorTitlebar(expanded, child);
                        if (nextExpanded == expanded) return;
                        expanded = nextExpanded;
                        componentExpanded[componentId] = expanded;
                        content.style.display = expanded ? DisplayStyle.Flex : DisplayStyle.None;
                    }));
                    group.Add(content);
                }
                return group;
            }
            UnityEditor.Editor.CreateCachedEditor(inspectedObject, null, ref inspector);
            var element = new InspectorElement(inspector);
            element.style.flexShrink = 0f;
            return element;
        }

        private void CreateGUI()
        {
            rootVisualElement.Clear();
            var frame = rootVisualElement.style;
            bool dark = EditorGUIUtility.isProSkin;
            Color background = dark ? new Color32(56, 56, 56, 255) : new Color32(200, 200, 200, 255);
            frame.backgroundColor = background;
            frame.borderTopWidth = frame.borderBottomWidth = frame.borderLeftWidth = frame.borderRightWidth = FrameWidth;
            Color border = dark ? new Color32(34, 34, 34, 255) : new Color32(138, 138, 138, 255);
            frame.borderTopColor = frame.borderBottomColor = frame.borderLeftColor = frame.borderRightColor = border;
            var header = new IMGUIContainer(DrawHeader);
            header.style.height = HeaderHeight;
            header.style.flexShrink = 0f;
            Color headerBackground = dark ? new Color32(48, 48, 48, 255) : new Color32(214, 214, 214, 255);
            header.style.backgroundColor = headerBackground;
            rootVisualElement.Add(header);
            body = new ScrollView();
            body.style.flexGrow = 1f;
            body.style.minHeight = 0f;
            body.style.marginTop = body.style.marginBottom = body.style.marginLeft = body.style.marginRight = BodyPadding;
            if (fields == null) fields = CreateInspectorFields();
            AttachFields();
            AddScrollEdge(body, background);
            rootVisualElement.Add(body);
            showingTarget = inspectedObject != null;
            structureHash = GetStructureHash();
        }

        private void AttachFields()
        {
            fields.RegisterCallback<GeometryChangedEvent>(OnFieldsLayout);
            body.Add(fields);
        }

        private void OnFieldsLayout(GeometryChangedEvent evt)
        {
            if (!IsMeasured(evt.newRect)) return;
            float height = GetPopupHeight(evt.newRect.height);
            if (height == popupBounds.height) return;
            Vector2 origin = pinned ? GetWindowOrigin() : popupBounds.position;
            QueueBounds(InspectorDecoratorStyle.FitPopupToDesktop(origin, new Vector2(Width, height)));
        }

        private void RebuildFields()
        {
            if (body == null) return;
            if (fields != null)
            {
                fields.UnregisterCallback<GeometryChangedEvent>(OnFieldsLayout);
                fields.RemoveFromHierarchy();
            }
            DisposeEditors();
            fields = CreateInspectorFields();
            AttachFields();
            showingTarget = inspectedObject != null;
            structureHash = GetStructureHash();
            headerTitle = null;
            titleIcon = null;
        }

        private static void AddScrollEdge(ScrollView body, Color background)
        {
            var edge = new VisualElement { pickingMode = PickingMode.Ignore, visible = false };
            edge.style.position = Position.Absolute;
            edge.style.left = edge.style.right = edge.style.bottom = 0f;
            edge.style.height = 18f;
            edge.generateVisualContent += context =>
            {
                float width = edge.contentRect.width;
                float height = edge.contentRect.height;
                Color clear = new Color(background.r, background.g, background.b, 0f);
                var mesh = context.Allocate(4, 6);
                mesh.SetNextVertex(new Vertex { position = new Vector3(0f, 0f, Vertex.nearZ), tint = clear });
                mesh.SetNextVertex(new Vertex { position = new Vector3(width, 0f, Vertex.nearZ), tint = clear });
                mesh.SetNextVertex(new Vertex { position = new Vector3(width, height, Vertex.nearZ), tint = background });
                mesh.SetNextVertex(new Vertex { position = new Vector3(0f, height, Vertex.nearZ), tint = background });
                mesh.SetNextIndex(0);
                mesh.SetNextIndex(1);
                mesh.SetNextIndex(2);
                mesh.SetNextIndex(2);
                mesh.SetNextIndex(3);
                mesh.SetNextIndex(0);
            };

            var viewport = body.contentViewport;
            viewport.Add(edge);
            void UpdateEdge()
            {
                edge.visible = body.contentContainer.layout.height - viewport.layout.height - body.scrollOffset.y > 1f;
            }

            viewport.RegisterCallback<GeometryChangedEvent>(_ => UpdateEdge());
            body.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => UpdateEdge());
            body.verticalScroller.valueChanged += _ => UpdateEdge();
        }

        private static bool IsMeasured(Rect bounds)
        {
            return bounds.width > 0f && bounds.height >= 0f && !float.IsInfinity(bounds.height);
        }

        private static float GetPopupHeight(float contentHeight)
        {
            return Mathf.Clamp(Mathf.Ceil(HeaderHeight + contentHeight + 2f * (FrameWidth + BodyPadding)), MinHeight, MaxHeight);
        }
#else
        private void OnGUI()
        {
            if (inspectedObject == null)
                return;

            DrawHeader();
            GUILayout.Space(HeaderHeight);
            UnityEditor.Editor.CreateCachedEditor(inspectedObject, null, ref inspector);
            using (var view = new EditorGUILayout.ScrollViewScope(scroll))
            {
                scroll = view.scrollPosition;
                inspector.OnInspectorGUI();
            }
        }
#endif

        private void DrawHeader()
        {
            if (headerTitle == null)
            {
                headerTitle = new GUIContent(inspectedObject != null ? ObjectNames.GetInspectorTitle(inspectedObject) : SettingsLocalization.Text("Unavailable"));
                titleIcon = inspectedObject != null ? EditorGUIUtility.ObjectContent(inspectedObject, inspectedObject.GetType()).image : null;
            }

            var header = new Rect(0f, 0f, popupBounds.width, HeaderHeight);
#if UNITY_2022_1_OR_NEWER
            header.width -= 2f * FrameWidth;
#else
            GUI.Box(header, GUIContent.none, EditorStyles.toolbar);
#endif
            var closeArea = new Rect(header.xMax - HeaderActionInset - HeaderActionSize,
                header.center.y - HeaderActionSize * 0.5f, HeaderActionSize, HeaderActionSize);
            if (DrawCloseButton(closeArea))
            {
                Close();
                GUIUtility.ExitGUI();
            }

            var pinArea = new Rect(closeArea.xMin - HeaderActionSize, closeArea.y, HeaderActionSize, HeaderActionSize);
            DrawHeaderActionHover(pinArea);
            PinContent.tooltip = SettingsLocalization.Text("Pin");
            UnpinContent.tooltip = SettingsLocalization.Text("Unpin");
            if (GUI.Button(pinArea, pinned ? UnpinContent : PinContent, GUIStyle.none))
                SetPinned(!pinned);
            if (Event.current.type == EventType.Repaint)
                DrawPin(pinArea.center, pinned);

            int enabled = GetTargetEnabledState(inspectedObject);
            float titleX = 7f;
            if (enabled != -1)
            {
                using (new EditorGUI.DisabledScope((inspectedObject.hideFlags & HideFlags.NotEditable) != 0))
                {
                    bool active = EditorGUI.Toggle(new Rect(7f, 4f, 16f, 16f), enabled != 0);
                    if (active != (enabled != 0)) SetObjectEnabled(active);
                }
                titleX = 26f;
            }

            var dragArea = new Rect(titleX, 0f, pinArea.xMin - titleX, HeaderHeight);
            var titleArea = dragArea;
            if (titleIcon != null)
            {
                GUI.DrawTexture(new Rect(titleX, (HeaderHeight - 16f) * 0.5f, 16f, 16f), titleIcon, ScaleMode.ScaleToFit);
                titleArea.xMin += 20f;
            }
            EditorGUI.LabelField(titleArea, headerTitle, EditorStyles.boldLabel);
            HandleDrag(dragArea);
        }

        private static bool DrawCloseButton(Rect rect)
        {
            bool dark = EditorGUIUtility.isProSkin;
            if (closeButtonContent == null || closeButtonDarkSkin != dark)
            {
                closeButtonDarkSkin = dark;
                var icon = EditorGUIUtility.FindTexture(dark ? "d_winbtn_win_close" : "winbtn_win_close");
                closeButtonContent = icon != null ? new GUIContent(icon, SettingsLocalization.Text("Close")) : new GUIContent("×", SettingsLocalization.Text("Close"));
                closeButtonStyle = new GUIStyle(EditorStyles.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    padding = new RectOffset(),
                };
            }

            closeButtonContent.tooltip = SettingsLocalization.Text("Close");
            DrawHeaderActionHover(rect);
            return GUI.Button(rect, closeButtonContent, closeButtonStyle);
        }

        private static void DrawHeaderActionHover(Rect rect)
        {
            if (Event.current.type == EventType.Repaint && rect.Contains(Event.current.mousePosition))
            {
                Color hover = EditorGUIUtility.isProSkin ? new Color(1f, 1f, 1f, 0.09f) : new Color(0f, 0f, 0f, 0.09f);
                EditorGUI.DrawRect(rect, hover);
            }
        }

        private static void DrawPin(Vector2 center, bool pinned)
        {
            if (pinArtwork == null)
                pinArtwork = InspectorDecoratorStyle.Pin;
            if (pinArtwork == null)
                return;

            Color color = EditorStyles.label.normal.textColor;
            if (!pinned)
                color.a *= 0.55f;
            var rect = new Rect(center.x - 8f, center.y - 8f, 16f, 16f);
            GUI.DrawTexture(rect, pinArtwork, ScaleMode.ScaleToFit, true, 0f, color, 0f, 0f);
        }

        private void SetPinned(bool value)
        {
            if (pinned == value)
                return;

            pinned = value;
            if (pinned)
            {
                if (transientWindow == this)
                    transientWindow = null;
            }
            else
            {
                popupBounds.position = GetWindowOrigin();
                if (transientWindow != null && transientWindow != this)
                    transientWindow.Close();
                transientWindow = this;
            }
            Repaint();
        }

        private void HandleDrag(Rect rect)
        {
            int control = GUIUtility.GetControlID(FocusType.Passive, rect);
            Event evt = Event.current;
            EditorGUIUtility.AddCursorRect(rect, MouseCursor.MoveArrow);
            switch (evt.GetTypeForControl(control))
            {
                case EventType.MouseDown when evt.button == 0 && rect.Contains(evt.mousePosition):
                    pointerStart = GUIUtility.GUIToScreenPoint(evt.mousePosition);
                    windowStart = GetWindowOrigin();
                    GUIUtility.hotControl = control;
                    evt.Use();
                    break;
                case EventType.MouseDrag when GUIUtility.hotControl == control:
                    Vector2 displacement = GUIUtility.GUIToScreenPoint(evt.mousePosition) - pointerStart;
                    if (pinned || displacement.sqrMagnitude >= 9f)
                    {
                        SetPinned(true);
                        evt.Use();
#if UNITY_EDITOR_WIN
                        if (!Application.isBatchMode && SendCaptionEvent != null && GetContainer() is object container)
                        {
                            GUIUtility.hotControl = 0;
                            SendCaptionEvent.Invoke(container, new object[] { true });
                            return;
                        }
#endif
                        QueueBounds(InspectorDecoratorStyle.FitPopupToDesktop(windowStart + displacement, popupBounds.size));
                        break;
                    }
                    evt.Use();
                    break;
                case EventType.MouseUp when GUIUtility.hotControl == control && evt.button == 0:
                    GUIUtility.hotControl = 0;
                    evt.Use();
                    break;
            }
        }

        private object GetContainer()
        {
            object host = WindowHost?.GetValue(this);
            return host != null ? HostContainer?.GetValue(host) : null;
        }

        private Vector2 GetWindowOrigin()
        {
            object container = GetContainer();
            return container != null && ContainerPosition?.GetValue(container) is Rect bounds
                ? bounds.position : popupBounds.position;
        }

        private void QueueBounds(Rect bounds)
        {
            if (bounds == popupBounds)
                return;

            popupBounds = bounds;
            if (boundsQueued)
                return;

            boundsQueued = true;
            EditorApplication.delayCall += ApplyBounds;
        }

        private void ApplyBounds()
        {
            boundsQueued = false;
            if (this != null)
                position = popupBounds;
        }

        private void OnLostFocus()
        {
            if (transientWindow == this)
            {
                EditorApplication.update -= CheckFocus;
                EditorApplication.update += CheckFocus;
            }
        }

        private void CheckFocus()
        {
            EditorWindow focused = focusedWindow;
            // Unity's own pickers temporarily take focus from the inspectedObject inspector.
            if (!pinned && focused != null && IsInspectorPicker(focused))
                return;

            EditorApplication.update -= CheckFocus;
            if (transientWindow == this && focused != this)
                Close();
        }

        private static bool IsInspectorPicker(EditorWindow window)
        {
            switch (window.GetType().Name)
            {
                case "ObjectSelector":
                case "ColorPicker":
                case "GradientPicker":
                case "CurveEditorWindow":
                case "AdvancedDropdownWindow":
                case "SearchPickerWindow":
                    return true;
                default:
                    return false;
            }
        }

        internal static int GetTargetEnabledState(Object target)
        {
            if (target == null) return -1;
            return target is GameObject owner ? (owner.activeSelf ? 1 : 0) : EditorUtility.GetObjectEnabled(target);
        }

        internal static void SetTargetEnabled(Object target, bool value)
        {
            int state = GetTargetEnabledState(target);
            if (state == -1 || (target.hideFlags & HideFlags.NotEditable) != 0 || (state != 0) == value) return;
            Undo.RecordObject(target, value ? "Enable Component" : "Disable Component");
            if (target is GameObject owner) owner.SetActive(value);
            else EditorUtility.SetObjectEnabled(target, value);
            if (PrefabUtility.IsPartOfPrefabInstance(target))
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
        }

        private void SetObjectEnabled(bool value) { SetTargetEnabled(inspectedObject, value); }

        private void OnEnable()
        {
            active = true;
            InspectorDecoratorData.Changed += OnFavoritesChanged;
            SettingsLocalization.LanguageChanged += OnLanguageChanged;
            Undo.undoRedoPerformed += OnUndoRedo;
            EditorApplication.hierarchyChanged += OnHierarchyChanged;
            EditorApplication.projectChanged += OnHierarchyChanged;
            UnityEditor.SceneManagement.EditorSceneManager.sceneOpened += OnSceneOpened;
            UnityEditor.SceneManagement.EditorSceneManager.sceneClosed += OnSceneClosed;
            QueueRefresh(true);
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
        private void OnSceneOpened(UnityEngine.SceneManagement.Scene scene, UnityEditor.SceneManagement.OpenSceneMode mode) { QueueRefresh(false); }
        private void OnSceneClosed(UnityEngine.SceneManagement.Scene scene) { QueueRefresh(false); }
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
            if (rebuild || showingTarget != (inspectedObject != null) || structureHash != GetStructureHash()) RebuildFields();
        }

        private void OnInspectorUpdate()
        {
            if (showingTarget != (inspectedObject != null)) QueueRefresh(false);
            if (inspector != null && inspector.RequiresConstantRepaint()) Repaint();
            foreach (var editor in childEditors) if (editor != null && editor.RequiresConstantRepaint()) { Repaint(); break; }
        }
        private void OnLanguageChanged() { headerTitle = null; QueueRefresh(true); Repaint(); }
        private void DisposeEditors()
        {
            if (inspector != null) DestroyImmediate(inspector);
            inspector = null;
            foreach (var child in childEditors) if (child != null) DestroyImmediate(child);
            childEditors.Clear();
        }

        private void OnDisable()
        {
            active = false;
            EditorApplication.delayCall -= RefreshAfterSceneEvents;
            refreshQueued = false;
            forceRebuild = false;
            InspectorDecoratorData.Changed -= OnFavoritesChanged;
            SettingsLocalization.LanguageChanged -= OnLanguageChanged;
            Undo.undoRedoPerformed -= OnUndoRedo;
            EditorApplication.hierarchyChanged -= OnHierarchyChanged;
            EditorApplication.projectChanged -= OnHierarchyChanged;
            UnityEditor.SceneManagement.EditorSceneManager.sceneOpened -= OnSceneOpened;
            UnityEditor.SceneManagement.EditorSceneManager.sceneClosed -= OnSceneClosed;

#if UNITY_2022_1_OR_NEWER
            EditorApplication.delayCall -= ShowMeasured;
            EditorApplication.delayCall -= DiscardMeasurement;
            if (measuringArea != null)
            {
                measuringArea.UnregisterCallback<DetachFromPanelEvent>(OnMeasuringAreaDetached);
                measuringArea.RemoveFromHierarchy();
            }
            if (pendingWindow == this)
                pendingWindow = null;
#endif
            EditorApplication.delayCall -= ApplyBounds;
            EditorApplication.update -= CheckFocus;
            if (transientWindow == this)
                transientWindow = null;
            DisposeEditors();
        }
    }
}

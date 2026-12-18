// Copyright (c) 2026 VRCLearn.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using NativeEditor = UnityEditor.Editor;
using static VRCLearn.InspectorDecorator.Editor.SettingsLocalization;

namespace VRCLearn.InspectorDecorator.Editor
{
    internal sealed class ComponentHeader : IDisposable
    {
        private readonly InspectorSurface surface;
        private readonly VisualElement node;
        private readonly NativeEditor editor;
        private readonly Action original;
        private readonly Action draw;
        private readonly ComponentMotion motion;
        private readonly HeaderButtons buttons;
        private PropertyField script;
        private StyleEnum<DisplayStyle> scriptDisplay;
        private bool hovering;
        private Vector2 down;
        private Rect dragSource;
        private bool dragCollapsed;
        private bool reusedWindow;
        private int dragControl;
        private bool scriptClick;
        private ComponentInspectorWindow dragging;

        internal bool DefaultScript => Item is MonoBehaviour && editor.GetType().Name == "GenericInspector";
        internal Component Item { get; }
        internal IMGUIContainer Title { get; }
        internal bool IsCurrent => Item && surface.Accepts(Item.gameObject) && editor && editor.target == Item &&
            editor.targets.Length == 1 && Title.parent == node &&
            Title.onGUIHandler == draw && InspectorSurface.EditorFor(node) == editor;

        internal ComponentHeader(InspectorSurface surface, VisualElement node, IMGUIContainer title,
            NativeEditor editor, Component item)
        {
            this.surface = surface;
            this.node = node;
            this.editor = editor;
            Title = title;
            Item = item;
            original = title.onGUIHandler;
            draw = OnGUI;
            motion = new ComponentMotion(node, title);
            buttons = new HeaderButtons(surface, item);
            title.onGUIHandler = draw;
        }

        internal void Refresh(bool force)
        {
            if (force)
            {
                buttons.Refresh();
                Title.MarkDirtyRepaint();
            }
            if (script != null && (script.panel == null || !InspectorOptions.Current.hideScript))
                RestoreScript();
            if (script == null && InspectorOptions.Current.hideScript && DefaultScript)
            {
                var field = node.Q<PropertyField>("PropertyField:m_Script");
                if (field == null || field.bindingPath != "m_Script") return;
                script = field;
                scriptDisplay = script.style.display;
                script.style.display = DisplayStyle.None;
            }
        }

        private void RestoreScript()
        {
            if (script != null) script.style.display = scriptDisplay;
            script = null;
        }

        internal void SetHover(bool value)
        {
            hovering = value;
            if (InspectorOptions.Current.minimal) Title.MarkDirtyRepaint();
        }

        internal void ExpectFold(bool expanded) => motion.ExpectFold(expanded);

        internal void Remove()
        {
            if (!ComponentActions.Removable(Item))
            {
                surface.Notify("This component is required or read-only.");
                return;
            }
            if (!ConfirmRemoval(Item, EditorUtility.DisplayDialog) || !IsCurrent) return;
            motion.Remove(() =>
            {
                if (IsCurrent && node.panel != null && !EditorApplication.isPlayingOrWillChangePlaymode)
                    ComponentActions.Remove(Item);
            });
        }

        internal static bool ConfirmRemoval(Component item, Func<string, string, string, string, bool> ask)
        {
            var options = InspectorOptions.Current;
            if (!options.deleteShortcut || EditorApplication.isPlayingOrWillChangePlaymode) return false;
            return !options.confirmRemoval || ask(Text("Remove Component"),
                string.Format(Text("Remove {0} from “{1}”?"), ObjectNames.GetInspectorTitle(item), item.gameObject.name),
                Text("Remove Component"), Text("Cancel"));
        }

        private void OnGUI()
        {
            if (!Item || !surface.Accepts(Item.gameObject) || !editor || editor.target != Item || editor.targets.Length != 1)
            {
                original();
                return;
            }
            Gesture();
            bool input = Event.current.type == EventType.MouseUp || Event.current.type == EventType.MouseDown ||
                Event.current.type == EventType.KeyDown;
            bool expanded = input && InternalEditorUtility.GetIsInspectorExpanded(Item);
            buttons.Render(original, hovering);
            if (Event.current.type == EventType.Repaint && Item) DrawProviderIcon();
            if (input && Item && expanded != InternalEditorUtility.GetIsInspectorExpanded(Item))
                motion.ExpectFold(!expanded);
        }

        private static Rect IconRect(GUIStyle style)
        {
            const float size = 16f;
            return new Rect(style.padding.left, (style.fixedHeight - size) * 0.5f + style.padding.top, size, size);
        }

        private void DrawProviderIcon()
        {
            var icon = ComponentIconProviders.Get(Item.GetType());
            if (!icon) return;

            var style = GUI.skin.GetStyle("IN Title");
            var rect = IconRect(style);
            var header = new Rect(Vector2.zero, Title.contentRect.size);
            bool hover = header.Contains(Event.current.mousePosition);
            // Repaint the native background only under the thumbnail so transparent
            // provider icons never show the original script glyph through them.
            GUI.BeginClip(rect);
            try
            {
                header.position -= rect.position;
                style.Draw(header, GUIContent.none, hover, false, InternalEditorUtility.GetIsInspectorExpanded(Item), false);
            }
            finally { GUI.EndClip(); }

            using (new EditorGUI.DisabledScope((Item.hideFlags & HideFlags.NotEditable) != 0))
            {
                GUI.DrawTexture(rect, icon, ScaleMode.ScaleToFit);
                if (PrefabUtility.IsAddedComponentOverride(Item))
                {
                    var badge = EditorGUIUtility.IconContent("PrefabOverlayAdded Icon").image;
                    if (badge) GUI.DrawTexture(rect, badge, ScaleMode.ScaleToFit);
                }
            }
        }

        // Capture just our own gestures. Ordinary titlebar drags, foldouts, the
        // enabled checkbox and the native context menu remain Unity's controls.
        private void Gesture()
        {
            var e = Event.current;
            int id = GUIUtility.GetControlID(FocusType.Passive);
            bool canOpen = script != null && Item is MonoBehaviour;
            Rect area = new Rect(Vector2.zero, Title.contentRect.size);
            if (e.type == EventType.MouseDown && e.button == 0 && area.Contains(e.mousePosition) &&
                GUIUtility.hotControl == 0)
            {
                bool pin = e.alt && InspectorOptions.Current.componentWindows;
                scriptClick = canOpen && !e.alt && IconRect(GUI.skin.GetStyle("IN Title")).Contains(e.mousePosition);
                if (!pin && !scriptClick) return;
                GUIUtility.hotControl = dragControl = id;
                reusedWindow = false;
                down = GUIUtility.GUIToScreenPoint(e.mousePosition);
                if (pin)
                {
                    // The IMGUI origin belongs to the title. Include the whole EditorElement.
                    dragSource = node.worldBound;
                    dragCollapsed = dragSource.height <= Title.worldBound.height + 1f;
                    dragSource.position = GUIUtility.GUIToScreenPoint(dragSource.position - Title.worldBound.position);
                }
                dragging = null;
                if (scriptClick)
                {
                    var asset = MonoScript.FromMonoBehaviour((MonoBehaviour)Item);
                    if (asset && e.clickCount > 1) AssetDatabase.OpenAsset(asset);
                    else if (asset) EditorGUIUtility.PingObject(asset);
                }
                e.Use();
            }
            if (dragControl == 0 || GUIUtility.hotControl != dragControl) return;
            if (e.type == EventType.MouseDrag)
            {
                Vector2 delta = GUIUtility.GUIToScreenPoint(e.mousePosition) - down;
                if (!scriptClick && !reusedWindow && (dragging || delta.sqrMagnitude >= 16))
                {
                    if (!dragging)
                        dragging = ComponentInspectorWindow.OpenDrag(Item, surface.Window, dragSource, dragCollapsed);
                    if (dragging) dragging.Follow(dragSource.position + delta);
                    else reusedWindow = true;
                }
                e.Use();
            }
            else if (e.type == EventType.MouseUp || e.type == EventType.Ignore ||
                     e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                GUIUtility.hotControl = dragControl = 0;
                if (e.type == EventType.MouseUp && !scriptClick && !reusedWindow)
                {
                    if (dragging)
                        dragging.Follow(dragSource.position + (GUIUtility.GUIToScreenPoint(e.mousePosition) - down));
                    else if (area.Contains(e.mousePosition))
                        ComponentInspectorWindow.OpenBeside(Item, surface.Window, GUIUtility.GUIToScreenPoint(Vector2.zero).y);
                }
                else if (dragging)
                    dragging.CancelOpening();
                dragging = null;
                if (e.type != EventType.Ignore) e.Use();
            }
        }

        public void Dispose()
        {
            if (dragging) dragging.CancelOpening();
            motion.Dispose();
            RestoreScript();
            if (Title.onGUIHandler == draw) Title.onGUIHandler = original;
        }
    }

    internal sealed class HeaderButtons
    {
        private static readonly FieldInfo Items = typeof(EditorGUIUtility).GetField("s_EditorHeaderItemsMethods",
            BindingFlags.Static | BindingFlags.NonPublic);
        private readonly Component item;
        private readonly InspectorSurface surface;
        private IList native;
        private IList actions;
        private bool minimal;
        private bool copied;
        private bool saved;
        private bool canSave;
        private bool canPaste;
        private List<ComponentSnapshot> matches;

        internal HeaderButtons(InspectorSurface surface, Component item)
        {
            this.item = item;
            this.surface = surface;
        }

        internal void Refresh()
        {
            actions = null;
            copied = ComponentClipboard.Contains(item);
            matches = ComponentClipboard.Count == 0 ? null : ComponentClipboard.Matches(item);
            canPaste = matches != null && matches.Count > 0 && ComponentActions.Editable(item);
            canSave = InspectorOptions.Current.saveInPlayMode && PlayModeEdits.Existed(item) && ComponentActions.Editable(item);
            saved = canSave && PlayModeEdits.Contains(item);
        }

        // Unity uses one internal delegate list to measure and draw titlebar items.
        // Supply a private list only during this specific header's IMGUI call.
        // Never edit the shared list, and restore it even on ExitGUIException.
        internal void Render(Action draw, bool hovering)
        {
            var options = InspectorOptions.Current;
            if (!options.minimal && !options.hideHelp && !options.hidePresets && !options.clipboard && !canSave)
            {
                draw();
                return;
            }
            var list = Items?.GetValue(null) as IList;
            if (list == null)
            {
                draw();
                return;
            }
            bool quiet = InspectorOptions.Current.minimal && !hovering;
            if (native != list || actions == null || quiet != minimal)
                Build(list, quiet);
            Items.SetValue(null, actions);
            try { draw(); }
            finally { Items.SetValue(null, list); }
        }

        private void Build(IList list, bool quiet)
        {
            native = list;
            minimal = quiet;
            var options = InspectorOptions.Current;
            var type = list.GetType();
            actions = (IList)Activator.CreateInstance(type);
            foreach (Delegate callback in list)
            {
                var method = callback.Method;
                if ((quiet || options.hideHelp) && method.DeclaringType == typeof(EditorGUI) && method.Name == "HelpIconButton") continue;
                if ((quiet || options.hidePresets) && method.DeclaringType?.FullName == "UnityEditor.Presets.PresetSelector" &&
                    method.Name == "DrawPresetButton") continue;
                actions.Add(callback);
            }
            if (quiet) return;
            var signature = type.GetGenericArguments()[0];
            if (options.clipboard)
            {
                Add(Copy);
                if (canPaste) Add(Paste);
            }
            if (canSave) Add(Save);

            void Add(Func<Rect, Object[], bool> callback)
            {
                actions.Add(Delegate.CreateDelegate(signature, this, callback.Method));
            }
        }

        private bool Copy(Rect area, Object[] targets)
        {
            if (targets.Length != 1 || targets[0] != item) return false;
            if (Button(area, "TreeEditor.Duplicate", copied ? "Remove from Clipboard" : "Copy Component", copied))
                ComponentClipboard.Toggle(item);
            return true;
        }

        private bool Save(Rect area, Object[] targets)
        {
            if (targets.Length != 1 || targets[0] != item) return false;
            if (Button(area, "SaveAs", saved ? "Cancel Saved Values" : "Keep Play Mode Values", saved) &&
                !PlayModeEdits.Toggle(item))
                surface.Notify("This component references an object created during Play Mode.");
            return true;
        }

        private bool Paste(Rect area, Object[] targets)
        {
            if (targets.Length != 1 || targets[0] != item) return false;
            if (!Button(area, "Clipboard", "Paste Component Values", false)) return true;
            if (matches.Count == 1) Apply(matches[0]);
            else
            {
                var menu = new GenericMenu();
                for (int i = 0; i < matches.Count; i++)
                {
                    var entry = matches[i];
                    menu.AddItem(new GUIContent((i + 1) + ". " + entry.label.Replace('/', '∕')), false, () => Apply(entry));
                }
                menu.DropDown(area);
            }
            return true;
        }

        private void Apply(ComponentSnapshot snapshot)
        {
            if (!item || !surface.Accepts(item.gameObject) || !ComponentClipboard.PasteValues(snapshot, item))
                surface.Notify("Could not paste these component values.");
        }

        private static bool Button(Rect rect, string image, string hint, bool active)
        {
            if (active && Event.current.type == EventType.Repaint)
            {
                var accent = UnityDecoratorHome.Inspector;
                EditorGUI.DrawRect(rect, new Color(accent.r, accent.g, accent.b, 0.26f));
                EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - 2, rect.width, 2), accent);
            }
            var content = Content("", hint);
            if (!content.image) content.image = EditorGUIUtility.IconContent(image).image;
            return GUI.Button(rect, content, EditorStyles.iconButton);
        }
    }
}

// Copyright (c) 2026 VRCLearn.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditorInternal;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using static VRCLearn.InspectorDecorator.Editor.SettingsLocalization;
using NativeEditor = UnityEditor.Editor;

namespace VRCLearn.InspectorDecorator.Editor
{
    // Observe the Inspector's own tracker. A locked Inspector may show an entirely
    // different object from Selection.activeObject, even during a selection change.
    [InitializeOnLoad]
    internal static class InspectorWindows
    {
        private static readonly Type WindowType = typeof(NativeEditor).Assembly.GetType("UnityEditor.InspectorWindow");
        private static readonly MethodInfo Inspectors = WindowType?.GetMethod("GetInspectors", BindingFlags.NonPublic | BindingFlags.Static);
        private static readonly PropertyInfo Tracker = WindowType?.GetProperty("tracker");
        private static readonly Dictionary<EditorWindow, InspectorSurface> Surfaces = new Dictionary<EditorWindow, InspectorSurface>();
        private static readonly List<EditorWindow> Stale = new List<EditorWindow>();
        private static double next;
        private static bool dirty = true;

        static InspectorWindows()
        {
            if (Application.isBatchMode || Inspectors == null || Tracker == null) return;
            EditorApplication.update += Update;
            Selection.selectionChanged += Invalidate;
            EditorApplication.hierarchyChanged += Invalidate;
            EditorApplication.playModeStateChanged += _ => Invalidate();
            Undo.undoRedoPerformed += Invalidate;
            InspectorOptions.Changed += Invalidate;
            InspectorBookmarks.Changed += Invalidate;
            ComponentClipboard.Changed += Invalidate;
            PlayModeEdits.Changed += Invalidate;
            LanguageChanged += Invalidate;
            AssemblyReloadEvents.beforeAssemblyReload += Clear;
            EditorApplication.quitting += Clear;
        }

        internal static void Invalidate() => dirty = true;

        private static void Update()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            double now = EditorApplication.timeSinceStartup;
            if (!dirty && now < next) return;
            next = now + 0.3;
            bool refresh = dirty;
            dirty = false;
            var open = (IList)Inspectors.Invoke(null, null);
            Stale.Clear();
            foreach (var pair in Surfaces)
                if (!pair.Key || !open.Contains(pair.Key)) Stale.Add(pair.Key);
            foreach (var window in Stale)
            {
                Surfaces[window].Dispose();
                Surfaces.Remove(window);
            }
            for (int i = 0; i < open.Count; i++)
            {
                if (!(open[i] is EditorWindow window) || !window || window.rootVisualElement.panel == null) continue;
                if (!Surfaces.TryGetValue(window, out var surface))
                    Surfaces.Add(window, surface = new InspectorSurface(window));
                surface.Refresh((ActiveEditorTracker)Tracker.GetValue(window), refresh);
            }
        }

        private static void Clear()
        {
            EditorApplication.update -= Update;
            foreach (var surface in Surfaces.Values) surface.Dispose();
            Surfaces.Clear();
        }
    }

    internal sealed class InspectorSurface : IDisposable
    {
        private readonly EditorWindow window;
        internal EditorWindow Window => window;
        private readonly VisualElement root;
        private readonly InspectorNavigation navigation = new InspectorNavigation();
        private readonly FieldResetButton reset = new FieldResetButton();
        private readonly Dictionary<VisualElement, ComponentHeader> headers = new Dictionary<VisualElement, ComponentHeader>();
        private readonly List<VisualElement> obsolete = new List<VisualElement>();
        private readonly VisualElement footer = new VisualElement { name = "unitydecorator-clipboard" };
        private readonly Button paste;
        private readonly Button clear;
        private ActiveEditorTracker tracker;
        private VisualElement list;
        private VisualElement panelRoot;
        private GameObject owner;
        private ComponentHeader hovered;
        private Vector2 pointer;
        private KeyCode held;
        private static PropertyInfo editorProperty;

        internal InspectorSurface(EditorWindow window)
        {
            this.window = window;
            root = window.rootVisualElement;
            root.RegisterCallback<PointerMoveEvent>(Point, TrickleDown.TrickleDown);
            root.RegisterCallback<MouseLeaveWindowEvent>(Leave);
            footer.style.flexDirection = FlexDirection.Row;
            footer.style.justifyContent = Justify.Center;
            footer.style.marginBottom = 9;
            paste = new Button(PasteNew);
            paste.style.width = 188;
            paste.style.height = 22;
            clear = new Button(ComponentClipboard.Clear) { text = "×" };
            clear.style.width = clear.style.height = 22;
            footer.Add(paste);
            footer.Add(clear);
        }

        private void PasteNew()
        {
            var target = owner;
            if (!target || !Showing(target) || !ComponentClipboard.PasteNew(target))
            {
                Notify("Cannot add these components to this object.");
                return;
            }
            // Adding components from a UI Toolkit button does not necessarily
            // invalidate the editor list of an independent Inspector.
            EditorApplication.update += Rebuild;
            void Rebuild()
            {
                EditorApplication.update -= Rebuild;
                if (!target || !Showing(target)) return;
                tracker.ForceRebuild();
                InspectorWindows.Invalidate();
                window.Repaint();
            }
        }

        internal void Notify(string message)
        {
            if (window) window.ShowNotification(Content(message), 2);
        }

        // A multi-selection can reach Selection before Unity rebuilds its
        // editors. Protect that interval without disabling locked inspectors.
        internal bool Single => tracker != null && (tracker.isLocked || Selection.count == 1);

        internal bool Accepts(GameObject target) =>
            Single && (tracker.isLocked || Selection.activeGameObject == target);

        private bool Showing(GameObject target)
        {
            if (!window || !Accepts(target)) return false;
            var editors = tracker.activeEditors;
            return editors.Length > 0 && editors[0] && editors[0].target == target && editors[0].targets.Length == 1;
        }

        internal static NativeEditor EditorFor(VisualElement node)
        {
            if (node == null || node.GetType().Name != "EditorElement") return null;
            editorProperty ??= node.GetType().GetProperty("editor");
            return editorProperty?.GetValue(node) as NativeEditor;
        }

        // IMGUI headers often leave focus on the panel itself. Listen there
        // while this inspector is docked, and only handle its focused window.
        private void BindKeyboard(VisualElement panel)
        {
            if (panelRoot == panel) return;
            panelRoot?.UnregisterCallback<KeyDownEvent>(KeyDown, TrickleDown.TrickleDown);
            panelRoot?.UnregisterCallback<KeyUpEvent>(KeyUp, TrickleDown.TrickleDown);
            panelRoot = panel;
            panelRoot?.RegisterCallback<KeyDownEvent>(KeyDown, TrickleDown.TrickleDown);
            panelRoot?.RegisterCallback<KeyUpEvent>(KeyUp, TrickleDown.TrickleDown);
            held = KeyCode.None;
        }

        internal void Refresh(ActiveEditorTracker currentTracker, bool force)
        {
            BindKeyboard(root.panel?.visualTree);
            tracker = currentTracker;
            var scroll = root.Q<ScrollView>(className: "unity-inspector-root-scrollview");
            var editors = scroll?.Q(className: "unity-inspector-editors-list");
            if (list != editors) force = true;
            list = editors;
            bool normal = tracker != null && tracker.inspectorMode == InspectorMode.Normal;
            if (normal && scroll != null && InspectorOptions.Current.navigation)
            {
                if (navigation.Bar.parent != scroll.parent)
                {
                    navigation.Bar.RemoveFromHierarchy();
                    scroll.parent.Insert(scroll.parent.IndexOf(scroll), navigation.Bar);
                    force = true;
                }
                if (force) navigation.Invalidate();
            }
            else navigation.Bar.RemoveFromHierarchy();

            bool decorate = normal && Single;
            if (force || !decorate) reset.Clear();
            obsolete.Clear();
            foreach (var entry in headers)
                if (!decorate || list == null || entry.Key.parent != list || !entry.Value.IsCurrent)
                    obsolete.Add(entry.Key);
            foreach (var node in obsolete)
            {
                var row = headers[node];
                if (row == hovered) Hover(null);
                row.Dispose();
                headers.Remove(node);
            }

            GameObject target = null;
            if (decorate && list != null)
            {
                for (int i = 0; i < list.childCount; i++)
                {
                    var node = list[i];
                    if (headers.TryGetValue(node, out var existing))
                    {
                        existing.Refresh(force);
                        continue;
                    }
                    var editor = EditorFor(node);
                    if (!editor || !editor.target || editor.targets.Length != 1) continue;
                    if (editor.target is GameObject go && i == 0) target = go;
                    if (!(editor.target is Component item) || node.childCount == 0 || !(node[0] is IMGUIContainer title)) continue;
                    var row = new ComponentHeader(this, node, title, editor, item);
                    headers.Add(node, row);
                    row.Refresh(true);
                }
            }

            if (owner != target) force = true;
            owner = target;
            if (!owner || !InspectorOptions.Current.clipboard || ComponentClipboard.Count == 0)
            {
                footer.RemoveFromHierarchy();
                return;
            }
            var add = scroll.Q(className: "unity-inspector-add-component-button");
            if (add == null || add.resolvedStyle.display == DisplayStyle.None)
            {
                footer.RemoveFromHierarchy();
                return;
            }
            if (footer.parent != add.parent)
            {
                footer.RemoveFromHierarchy();
                add.parent.Insert(add.parent.IndexOf(add) + 1, footer);
                force = true;
            }
            if (!force) return;
            int count = ComponentClipboard.AddableCount;
            paste.text = count == 0 ? Text("Paste values in a matching header") :
                string.Format(Text(count == 1 ? "Paste {0} Component" : "Paste {0} Components"), count);
            paste.SetEnabled(count > 0 && ComponentActions.Editable(owner));
            clear.tooltip = Text("Clear Component Clipboard");
        }

        private void Hover(ComponentHeader row)
        {
            if (row == hovered) return;
            hovered?.SetHover(false);
            hovered = row;
            hovered?.SetHover(true);
        }

        private void Point(PointerMoveEvent e)
        {
            if (e.pressedButtons != 0) return;
            pointer = e.position;
            PropertyField field = null;
            for (var node = e.target as VisualElement; node != null && node != root; node = node.parent)
            {
                if (field == null && node is PropertyField property) field = property;
                if (!headers.TryGetValue(node, out var row)) continue;
                Hover(row.Title.worldBound.Contains(e.position) ? row : null);
                reset.Point(row, field);
                return;
            }
            reset.Clear();
            Hover(null);
        }

        private void Leave(MouseLeaveWindowEvent e)
        {
            Hover(null);
            reset.Clear();
            held = KeyCode.None;
        }

        private void KeyUp(KeyUpEvent e)
        {
            if (e.keyCode == held) held = KeyCode.None;
        }

        private void KeyDown(KeyDownEvent e)
        {
            if (EditorWindow.focusedWindow != window || EditorGUIUtility.editingTextField ||
                e.target is TextElement || e.altKey || !Single || tracker.inspectorMode != InspectorMode.Normal) return;
            var options = InspectorOptions.Current;
            bool all = options.collapseAll && e.keyCode == KeyCode.E && e.shiftKey && e.actionKey;
            bool isolate = options.isolate && e.keyCode == KeyCode.E && e.shiftKey && !e.actionKey;
            bool plain = !e.actionKey && !e.shiftKey && !e.ctrlKey && !e.commandKey;
            bool toggle = plain && options.toggle && e.keyCode == KeyCode.A;
            bool remove = plain && options.deleteShortcut && e.keyCode == KeyCode.X &&
                !EditorApplication.isPlayingOrWillChangePlaymode;
            if (!(all || isolate || toggle || remove) || headers.Count == 0) return;
            // Scrolling and folding can move a header out from under a stationary
            // pointer. In particular, never delete the previously hovered row.
            if (!all && (hovered == null || !hovered.IsCurrent || !hovered.Title.worldBound.Contains(pointer))) return;
            e.StopImmediatePropagation();
            if (held == e.keyCode) return;
            held = e.keyCode;
            if (toggle) ComponentActions.Toggle(hovered.Item);
            else if (remove) hovered.Remove();
            else Fold(all ? null : hovered.Item);
            window.Repaint();
        }

        private void Fold(Component only)
        {
            var editors = tracker.activeEditors;
            bool expand = true;
            if (!only)
                for (int i = 0; i < editors.Length; i++)
                    if (editors[i] && editors[i].target is Component && tracker.GetVisible(i) == 1)
                    {
                        expand = false;
                        break;
                    }
            for (int i = 0; i < editors.Length; i++)
            {
                if (!editors[i] || !(editors[i].target is Component component)) continue;
                bool show = only ? component == only : expand;
                if (tracker.GetVisible(i) == (show ? 1 : 0)) continue;
                if (i < list.childCount && headers.TryGetValue(list[i], out var row) && row.Item == component)
                    row.ExpectFold(show);
                tracker.SetVisible(i, show ? 1 : 0);
                InternalEditorUtility.SetIsInspectorExpanded(component, show);
            }
        }

        public void Dispose()
        {
            BindKeyboard(null);
            reset.Clear();
            root.UnregisterCallback<PointerMoveEvent>(Point, TrickleDown.TrickleDown);
            root.UnregisterCallback<MouseLeaveWindowEvent>(Leave);
            navigation.Bar.RemoveFromHierarchy();
            footer.RemoveFromHierarchy();
            foreach (var row in headers.Values) row.Dispose();
            headers.Clear();
        }
    }
}

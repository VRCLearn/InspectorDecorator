// Copyright (c) 2026 VRCLearn.
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace VRCLearn.InspectorDecorator.Editor
{
    // Clip the editor row, not the IMGUI body. Unity still owns its natural
    // height and visibility, including changes made through its native foldout.
    internal sealed class ComponentMotion : IDisposable
    {
        private const float Duration = 0.135f;
        private readonly VisualElement row;
        private readonly VisualElement title;
        private StyleLength height;
        private StyleEnum<Overflow> overflow;
        private StyleFloat opacity;
        private bool running;
        private Action removal;
        private double start;
        private float from;
        private float to;
        private bool? pendingFold;

        internal ComponentMotion(VisualElement row, VisualElement title)
        {
            this.row = row;
            this.title = title;
            row.RegisterCallback<GeometryChangedEvent>(Geometry);
        }

        internal void ExpectFold(bool expanded)
        {
            if (removal == null && InspectorOptions.Current.animateFolds)
                pendingFold = expanded;
        }

        private void Geometry(GeometryChangedEvent e)
        {
            // EditorElement is recycled for other selections. Geometry changes
            // during rebinding must not set a clip on Unity's new visual tree.
            if (!pendingFold.HasValue || running || !InspectorOptions.Current.animateFolds) return;
            float header = title.layout.height;
            float before = e.oldRect.height;
            float after = e.newRect.height;
            if (header < 1 || before < header - 1 || after < header - 1 || Mathf.Abs(before - after) < 8) return;
            if ((before <= header + 6) == (after <= header + 6)) return;
            bool expected = pendingFold.Value;
            pendingFold = null;
            if (expected == (after > before)) Begin(before, after);
        }

        internal void Remove(Action complete)
        {
            if (removal != null) return;
            float current = row.layout.height;
            Stop();
            removal = complete;
            Begin(current, 0);
        }

        private void Begin(float initial, float final)
        {
            from = initial;
            to = final;
            start = EditorApplication.timeSinceStartup;
            height = row.style.height;
            overflow = row.style.overflow;
            opacity = row.style.opacity;
            row.style.overflow = Overflow.Hidden;
            row.style.height = from;
            // Use the editor tick, not a callback queued behind the next GUI
            // repaint. A hidden Inspector must never retain a pending deletion.
            running = true;
            EditorApplication.update += Tick;
        }

        private void Tick()
        {
            if (row.panel == null)
            {
                Stop();
                return;
            }
            bool enabled = removal == null ? InspectorOptions.Current.animateFolds : InspectorOptions.Current.animateRemoval;
            float t = enabled ? Mathf.Clamp01((float)(EditorApplication.timeSinceStartup - start) / Duration) : 1f;
            if (t < 1f)
            {
                row.style.height = Mathf.Lerp(from, to, 1f - (1f - t) * (1f - t) * (1f - t));
                if (removal != null) row.style.opacity = 1f - t;
                return;
            }
            var complete = removal;
            Stop();
            complete?.Invoke();
        }

        private void Stop()
        {
            if (!running) return;
            EditorApplication.update -= Tick;
            row.style.height = height;
            row.style.overflow = overflow;
            if (removal != null) row.style.opacity = opacity;
            running = false;
            removal = null;
        }

        public void Dispose()
        {
            row.UnregisterCallback<GeometryChangedEvent>(Geometry);
            Stop();
        }
    }
}

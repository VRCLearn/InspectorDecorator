// Copyright (c) 2026 VRCLearn.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using static VRCLearn.InspectorDecorator.Editor.SettingsLocalization;

namespace VRCLearn.InspectorDecorator.Editor
{
    internal static class ComponentClipboard
    {
        internal static event Action Changed;
        private static readonly List<ComponentSnapshot> Items = new List<ComponentSnapshot>();
        internal static int Count => Items.Count;
        internal static int AddableCount
        {
            get
            {
                int count = 0;
                foreach (var item in Items)
                    if (!typeof(Transform).IsAssignableFrom(item.ComponentType)) count++;
                return count;
            }
        }
        internal static bool Contains(Component c) => c && Items.Exists(item => item.source == c);

        internal static void Toggle(Component c)
        {
            if (!c) return;
            if (Items.RemoveAll(item => item.source == c) == 0)
                Items.Add(ComponentSnapshot.Capture(c));
            Changed?.Invoke();
        }

        internal static void Clear()
        {
            Items.Clear();
            Changed?.Invoke();
        }

        internal static List<ComponentSnapshot> Matches(Component c)
        {
            return Items.FindAll(item => item.ComponentType == c.GetType() && item.source != c);
        }

        internal static bool PasteValues(ComponentSnapshot item, Component target)
        {
            return Transaction(Text("Paste Component Values"), () => item.Apply(target));
        }

        internal static bool PasteNew(GameObject target)
        {
            if (!ComponentActions.Editable(target)) return false;
            var entries = new List<ComponentSnapshot>();
            var types = new List<Type>();
            foreach (var item in Items)
            {
                Type type = item.ComponentType;
                if (typeof(Transform).IsAssignableFrom(type)) continue;
                if (!ComponentActions.CanAdd(target, type, types)) return false;
                entries.Add(item);
                types.Add(type);
            }
            if (entries.Count == 0) return false;
            return Transaction(Text("Paste Components"), () =>
            {
                var mapping = new Dictionary<Object, Object>();
                var copies = new Component[entries.Count];
                var original = new HashSet<Component>(target.GetComponents<Component>());
                for (int i = 0; i < entries.Count; i++)
                {
                    // Unity can add a required component before its turn in the queue.
                    foreach (var existing in target.GetComponents(types[i]))
                        if (existing && existing.GetType() == types[i] && !original.Contains(existing))
                        {
                            copies[i] = existing;
                            break;
                        }
                    if (!copies[i]) copies[i] = Undo.AddComponent(target, types[i]);
                    if (!copies[i]) return false;
                    original.Add(copies[i]);
                    var source = entries[i].source;
                    if (!source) continue;
                    mapping[source] = copies[i];
                    mapping[source.gameObject] = target;
                    mapping[source.transform] = target.transform;
                }
                for (int i = 0; i < copies.Length; i++)
                    if (!entries[i].Apply(copies[i], mapping)) return false;
                return true;
            });
        }

        internal static bool Transaction(string title, Func<bool> action)
        {
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            bool success = false;
            try
            {
                success = action();
                return success;
            }
            catch (Exception error)
            {
                Debug.LogWarning(title + ": " + error.Message);
                return false;
            }
            finally
            {
                if (success)
                {
                    Undo.SetCurrentGroupName(title);
                    Undo.CollapseUndoOperations(group);
                }
                else Undo.RevertAllDownToGroup(group);
                Undo.IncrementCurrentGroup();
            }
        }
    }
}

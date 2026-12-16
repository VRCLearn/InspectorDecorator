// Copyright (c) 2026 VRCLearn.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static VRCLearn.InspectorDecorator.Editor.SettingsLocalization;

namespace VRCLearn.InspectorDecorator.Editor
{
    internal static class ComponentActions
    {
        internal static bool Editable(GameObject owner)
        {
            if (!owner || EditorUtility.IsPersistent(owner) || !owner.scene.IsValid() || !owner.scene.isLoaded ||
                (owner.hideFlags & HideFlags.NotEditable) != 0 || PrefabUtility.IsPartOfImmutablePrefab(owner))
                return false;
            var stage = PrefabStageUtility.GetPrefabStage(owner);
            if (stage != null) return AssetDatabase.IsOpenForEdit(stage.assetPath);
            if (EditorSceneManager.IsPreviewScene(owner.scene)) return false;
            return !owner.scene.path.StartsWith("Packages/", StringComparison.Ordinal) || AssetDatabase.IsOpenForEdit(owner.scene.path);
        }

        internal static bool Editable(Component item) => item && (item.hideFlags & HideFlags.NotEditable) == 0 &&
            Editable(item.gameObject);

        internal static void Modified(Component item)
        {
            if (!item) return;
            if (PrefabUtility.IsPartOfPrefabInstance(item))
                PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            EditorApplication.RepaintHierarchyWindow();
        }

        internal static bool Toggle(Component item)
        {
            if (!Editable(item)) return false;
            int state = EditorUtility.GetObjectEnabled(item);
            if (state < 0) return false;
            Undo.RecordObject(item, Text("Toggle Component"));
            EditorUtility.SetObjectEnabled(item, state == 0);
            Modified(item);
            return true;
        }

        internal static bool Removable(Component item)
        {
            if (!Editable(item) || item is Transform) return false;
            var attached = item.gameObject.GetComponents<Component>();
            foreach (var other in attached)
            {
                if (!other || other == item) continue;
                foreach (RequireComponent rule in other.GetType().GetCustomAttributes(typeof(RequireComponent), true))
                {
                    if (Missing(rule.m_Type0) || Missing(rule.m_Type1) || Missing(rule.m_Type2)) return false;
                }
            }
            return true;

            bool Missing(Type type)
            {
                if (type == null || !type.IsInstanceOfType(item)) return false;
                foreach (var c in attached)
                    if (c && c != item && type.IsInstanceOfType(c)) return false;
                return true;
            }
        }

        internal static bool Remove(Component item)
        {
            if (!Removable(item)) return false;
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName(Text("Remove Component"));
            Undo.DestroyObjectImmediate(item);
            return !item;
        }

        // A new component may inherit its single-instance constraint from a base class.
        internal static bool CanAdd(GameObject owner, Type type, List<Type> pending)
        {
            if (type == null || type.IsAbstract || !typeof(Component).IsAssignableFrom(type) ||
                typeof(Transform).IsAssignableFrom(type)) return false;
            for (Type t = type; t != null && t != typeof(Component); t = t.BaseType)
            {
                if (!t.IsDefined(typeof(DisallowMultipleComponent), false)) continue;
                if (owner.GetComponent(t) || pending.Exists(t.IsAssignableFrom)) return false;
            }
            return true;
        }
    }
}

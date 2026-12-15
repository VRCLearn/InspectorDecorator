// Copyright (c) 2026 VRCLearn.
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace VRCLearn.InspectorDecorator.Editor
{
    // Editor JSON handles native components, curves, arrays and managed fields. Scene links
    // need separate identities because Unity does not preserve them across a play transition.
    [Serializable]
    internal sealed class ComponentSnapshot
    {
        [Serializable]
        private sealed class Link
        {
            public string path;
            public int instanceId;
            [NonSerialized] public Object live;
        }

        public int instanceId;
        public string scenePath;
        public string typeName;
        public string label;
        [SerializeField] private string payload;
        [SerializeField] private List<Link> links = new List<Link>();
        [NonSerialized] internal Component source;
        internal bool CanRestore => links.TrueForAll(link => PlayModeEdits.Existed(link.live));
        internal Type ComponentType => Type.GetType(typeName, false);

        internal static string SceneIdentity(Object obj)
        {
            if (!obj || EditorUtility.IsPersistent(obj)) return null;
            var owner = obj is Component c ? c.gameObject : obj as GameObject;
            if (!owner || !owner.scene.IsValid() || string.IsNullOrEmpty(owner.scene.path) ||
                EditorSceneManager.IsPreviewScene(owner.scene) || PrefabStageUtility.GetPrefabStage(owner) != null ||
                (owner.hideFlags & HideFlags.DontSaveInEditor) != 0) return null;
            var id = GlobalObjectId.GetGlobalObjectIdSlow(obj);
            return id.identifierType == 2 && id.targetObjectId != 0 ? id.ToString() : null;
        }

        internal static Object Resolve(string key)
        {
            return !string.IsNullOrEmpty(key) && GlobalObjectId.TryParse(key, out var id)
                ? GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id) : null;
        }

        internal static ComponentSnapshot Capture(Component item)
        {
            var snapshot = new ComponentSnapshot
            {
                source = item,
                instanceId = item.GetInstanceID(),
                scenePath = item.gameObject.scene.path,
                typeName = item.GetType().AssemblyQualifiedName,
                label = item.gameObject.name + " / " + ObjectNames.GetInspectorTitle(item),
                payload = EditorJsonUtility.ToJson(item)
            };
            using var serialized = new SerializedObject(item);
            using var prop = serialized.GetIterator();
            bool descend = true;
            HashSet<long> visited = null;
            while (prop.Next(descend))
            {
                descend = false;
                if (prop.depth == 0 && Structural(prop.name)) continue;
                if (prop.propertyType == SerializedPropertyType.ManagedReference)
                {
                    visited ??= new HashSet<long>();
                    descend = visited.Add(prop.managedReferenceId);
                }
                else if (prop.propertyType == SerializedPropertyType.Generic)
                    descend = true;
                else if (prop.propertyType == SerializedPropertyType.ObjectReference)
                {
                    var value = prop.objectReferenceValue;
                    if (!value || EditorUtility.IsPersistent(value)) continue;
                    snapshot.links.Add(new Link { path = prop.propertyPath, live = value, instanceId = value.GetInstanceID() });
                }
            }
            return snapshot;
        }

        private static bool Structural(string name)
        {
            switch (name)
            {
                case "m_Script":
                case "m_GameObject":
                case "m_Father":
                case "m_Children":
                case "m_CorrespondingSourceObject":
                case "m_PrefabInstance":
                case "m_PrefabAsset": return true;
                default: return false;
            }
        }

        internal bool Apply(Component target, IReadOnlyDictionary<Object, Object> replacements = null)
        {
            if (!ComponentActions.Editable(target) || target.GetType() != ComponentType) return false;

            // Resolve every link before editing. An unresolved play-only reference must
            // never silently clear an existing edit-mode reference.
            var values = new Object[links.Count];
            for (int i = 0; i < links.Count; i++)
            {
                var link = links[i];
                // A destroyed live object is not a deserialized link. A recycled
                // scene ID must never turn it into an unrelated object.
                var value = ReferenceEquals(link.live, null) ? EditorUtility.InstanceIDToObject(link.instanceId) : link.live;
                if (!value) return false;
                if (replacements != null && replacements.TryGetValue(value, out var mapped)) value = mapped;
                if (EditorSceneManager.preventCrossSceneReferences)
                {
                    var go = value is Component c ? c.gameObject : value as GameObject;
                    if (go && target.gameObject.scene != go.scene) return false;
                }
                values[i] = value;
            }

            Undo.RegisterCompleteObjectUndo(target, SettingsLocalization.Text("Paste Component Values"));
            EditorJsonUtility.FromJsonOverwrite(payload, target);
            if (links.Count != 0)
            {
                using var serialized = new SerializedObject(target);
                for (int i = 0; i < links.Count; i++)
                {
                    using var property = serialized.FindProperty(links[i].path);
                    if (property == null || property.propertyType != SerializedPropertyType.ObjectReference)
                        return false;
                    property.objectReferenceValue = values[i];
                }
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            ComponentActions.Modified(target);
            return true;
        }
    }
}

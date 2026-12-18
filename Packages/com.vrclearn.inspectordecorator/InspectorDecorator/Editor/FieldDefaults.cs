// Copyright (c) 2026 VRCLearn.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine.UIElements;
using UnityEngine;
using UnityEngine.SceneManagement;
using static VRCLearn.InspectorDecorator.Editor.SettingsLocalization;

namespace VRCLearn.InspectorDecorator.Editor
{
    [InitializeOnLoad]
    internal static class FieldDefaults
    {
        static FieldDefaults() => EditorApplication.contextualPropertyMenu += Populate;

        private static void Populate(GenericMenu menu, SerializedProperty property)
        {
            string action = ActionFor(property);
            if (action == null) return;
            var item = (Component)property.serializedObject.targetObject;
            string path = property.propertyPath;
            menu.AddSeparator("");
            menu.AddItem(Content(action), false, () => Apply(item, path));
        }

        internal static string ActionFor(SerializedProperty property)
        {
            if (!InspectorOptions.Current.fieldReset || EditorApplication.isPlayingOrWillChangePlaymode ||
                property == null || property.serializedObject.isEditingMultipleObjects ||
                !(property.serializedObject.targetObject is MonoBehaviour item) || !ComponentActions.Editable(item) ||
                !Eligible(property)) return null;
            if (PrefabUtility.GetCorrespondingObjectFromSource(item))
                return property.prefabOverride ? "Reset to Prefab Value" : null;
            return "Reset to Script Default";
        }

        internal static void Apply(Component item, string path)
        {
            if (!Reset(item, path)) Debug.LogWarning(Text("No default value for this field."), item);
        }

        private static bool Eligible(SerializedProperty property) =>
            property.editable && property.propertyPath != "m_Script" && property.propertyPath != "m_Enabled" &&
            property.propertyPath != "m_GameObject" && property.propertyPath != "m_ObjectHideFlags" &&
            property.propertyType != SerializedPropertyType.ArraySize &&
            property.propertyType != SerializedPropertyType.ManagedReference;

        internal static bool Reset(Component item, string path)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !(item is MonoBehaviour) || !ComponentActions.Editable(item)) return false;
            using var current = new SerializedObject(item);
            using var field = current.FindProperty(path);
            if (field == null || !Eligible(field)) return false;
            if (PrefabUtility.GetCorrespondingObjectFromSource(item))
            {
                if (!field.prefabOverride) return false;
                PrefabUtility.RevertPropertyOverride(field, InteractionMode.UserAction);
                return true;
            }

            // Construct the script's defaults only on explicit request, outside
            // the inspected scene. Never reset the user's live component.
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var host = EditorUtility.CreateGameObjectWithHideFlags("Default values", HideFlags.HideAndDontSave);
                host.SetActive(false);
                SceneManager.MoveGameObjectToScene(host, preview);
                var template = host.AddComponent(item.GetType());
                if (!template) return false;
                using var defaults = new SerializedObject(template);
                using var original = defaults.FindProperty(path);
                if (original == null || original.propertyType != field.propertyType) return false;
                if (original.propertyType == SerializedPropertyType.ObjectReference && original.objectReferenceValue &&
                    !EditorUtility.IsPersistent(original.objectReferenceValue)) return false;
                current.CopyFromSerializedProperty(original);
                current.ApplyModifiedProperties();
                ComponentActions.Modified(item);
                return true;
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
        }
    }
    // The command lives in unused label space, so hovering never changes the
    // field width and the text box and object picker keep their full hit areas.
    internal sealed class FieldResetButton
    {
        private readonly Button button;
        private PropertyField field;
        private ComponentHeader header;
        private string path;

        internal FieldResetButton()
        {
            button = new Button(Click) { name = "unitydecorator-field-reset", focusable = false };
            button.style.position = Position.Absolute;
            button.style.width = button.style.height = 16;
            button.style.paddingLeft = button.style.paddingRight = 1;
            button.style.paddingTop = button.style.paddingBottom = 1;
            button.style.marginTop = button.style.marginLeft = 0;
            button.style.backgroundImage = EditorGUIUtility.FindTexture("Refresh");
            button.style.borderTopWidth = button.style.borderBottomWidth = 0;
            button.style.borderLeftWidth = button.style.borderRightWidth = 0;
        }

        internal void Point(ComponentHeader row, PropertyField property)
        {
            if (property == field && (property == null || row == header)) return;
            Clear();
            if (property == null || !property.enabledInHierarchy || !InspectorOptions.Current.fieldReset ||
                EditorApplication.isPlayingOrWillChangePlaymode || !row.IsCurrent || !row.DefaultScript) return;
            var label = property.Q<Label>(className: "unity-property-field__label");
            if (label == null || string.IsNullOrEmpty(property.bindingPath)) return;
            float width = label.MeasureTextSize(label.text, 0, VisualElement.MeasureMode.Undefined,
                0, VisualElement.MeasureMode.Undefined).x;
            if (label.layout.width < width + 28 || label.layout.height < 16) return;
            using var data = new SerializedObject(row.Item);
            using var value = data.FindProperty(property.bindingPath);
            var action = FieldDefaults.ActionFor(value);
            if (action == null) return;
            path = value.propertyPath;
            header = row;
            field = property;
            button.tooltip = Text(action);
            button.style.left = label.worldBound.xMax - property.worldBound.x - 19;
            button.style.top = label.worldBound.center.y - property.worldBound.y - 8;
            property.Add(button);
        }

        private void Click()
        {
            if (header != null && header.IsCurrent && field.panel != null && field.bindingPath == path)
                FieldDefaults.Apply(header.Item, path);
            Clear();
        }

        internal void Clear()
        {
            button.RemoveFromHierarchy();
            path = null;
            field = null;
            header = null;
        }
    }
}

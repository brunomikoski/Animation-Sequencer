using System;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace BrunoMikoski.AnimationSequencer
{
    internal static class SequencerUI
    {
        private const string StyleGuid = "efe65abc07ed459189e079f5238c2761";
        private static StyleSheet styles;

        internal static void ApplyStyle(VisualElement root)
        {
            if (styles == null)
                styles = AssetDatabase.LoadAssetAtPath<StyleSheet>(AssetDatabase.GUIDToAssetPath(StyleGuid));

            root.styleSheets.Add(styles);
            root.AddToClassList("sequencer");
            root.EnableInClassList("seq-light", !EditorGUIUtility.isProSkin);
        }

        internal static Texture Icon(string name)
        {
            if (EditorGUIUtility.isProSkin)
            {
                Texture dark = EditorGUIUtility.FindTexture("d_" + name);
                if (dark != null)
                    return dark;
            }

            return EditorGUIUtility.FindTexture(name);
        }

        internal static ToolbarButton Tool(string icon, string tooltip, Action click, string label = "")
        {
            ToolbarButton button = new ToolbarButton { tooltip = tooltip, name = icon };
            if (click != null)
                button.clicked += click;
            button.AddToClassList("seq-tool");
            button.Add(new Image { image = Icon(icon), pickingMode = PickingMode.Ignore });
            if (!string.IsNullOrEmpty(label))
                button.Add(new Label(label) { pickingMode = PickingMode.Ignore });

            return button;
        }

        internal static Label Caption(string text)
        {
            Label label = new Label(text);
            label.AddToClassList("seq-caption");
            return label;
        }

        internal static PropertyField Field(SerializedProperty property, string label = null)
        {
            PropertyField field = new PropertyField(property.Copy(), label);
            field.name = property.name;
            return field;
        }

        internal static void ShowWhen(VisualElement element, SerializedProperty property, Func<int, bool> visible)
        {
            void Refresh(SerializedProperty value)
            {
                if (visible(value.intValue))
                    element.style.display = DisplayStyle.Flex;
                else
                    element.style.display = DisplayStyle.None;
            }

            Refresh(property);
            element.TrackPropertyValue(property, Refresh);
        }

        internal static void AddChildren(VisualElement container, SerializedProperty property, DOTweenAnimationStep tween = null)
        {
            using SerializedProperty child = property.Copy();
            using SerializedProperty end = child.GetEndProperty();
            if (!child.NextVisible(true))
                return;

            do
            {
                if (SerializedProperty.EqualContents(child, end))
                    break;

                if (child.name == "actions" && property.managedReferenceValue is DOTweenAnimationStep)
                    continue;

                PropertyField field = Field(child);
                if (child.name == "loopType" && property.managedReferenceValue is DOTweenAnimationStep)
                    ShowWhen(field, property.FindPropertyRelative("loopCount"), value => value != 0);

                if (child.name == "elementName" && property.managedReferenceValue is VisualElementAction)
                    AddElementPicker(container, field, child.Copy(), tween);
                else
                    container.Add(field);
            }
            while (child.NextVisible(false));
        }

        private static void AddElementPicker(VisualElement parent, PropertyField field, SerializedProperty name, DOTweenAnimationStep tween)
        {
            VisualElement row = new VisualElement { style = { flexDirection = FlexDirection.Row } };
            field.style.flexGrow = 1;
            row.Add(field);
            Button pick = new Button { text = "Pick", tooltip = "Choose a named element in the UI Document" };
            pick.clicked += () => SequencePicker.Elements(pick, tween.Target, selected =>
            {
                if (pick.panel == null)
                    return;

                name.stringValue = selected;
                name.serializedObject.ApplyModifiedProperties();
            });
            row.Add(pick);
            parent.Add(row);
        }
    }
}

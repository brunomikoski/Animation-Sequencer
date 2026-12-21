using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace BrunoMikoski.AnimationSequencer
{
    [CustomPropertyDrawer(typeof(CustomEase))]
    public sealed class CustomEasePropertyDrawer : PropertyDrawer
    {
        private sealed class EaseField : BaseField<string>
        {
            internal EaseField(string label, VisualElement input) : base(label, input)
            {
                AddToClassList(alignedFieldUssClassName);
            }
        }

        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            SerializedProperty mode = property.FindPropertyRelative("ease");
            SerializedProperty curve = property.FindPropertyRelative("curve");
            string[] modes = mode.enumNames;
            VisualElement root = new VisualElement();
            SequencerUI.ApplyStyle(root);
            VisualElement input = new VisualElement();
            input.AddToClassList("seq-ease");
            Button button = new Button { tooltip = "Search easing functions", name = "ChooseEase" };
            button.AddToClassList("seq-ease-button");
            Label caption = new Label { pickingMode = PickingMode.Ignore };
            VisualElement graph = new VisualElement { pickingMode = PickingMode.Ignore };
            graph.AddToClassList("seq-ease-graph");
            button.Add(caption);
            button.Add(graph);
            input.Add(button);
            input.Add(new Button(() => Application.OpenURL("https://easings.net/"))
            {
                text = "?",
                tooltip = "Open easing reference"
            });
            root.Add(new EaseField(property.displayName, input));
            PropertyField curveField = SequencerUI.Field(curve);
            root.Add(curveField);

            void SetMode(int index)
            {
                if (button.panel == null)
                    return;

                mode.enumValueIndex = index;
                if (modes[index] == "INTERNAL_Custom" && curve.animationCurveValue.length == 0)
                    curve.animationCurveValue = AnimationCurve.EaseInOut(0, 0, 1, 1);

                mode.serializedObject.ApplyModifiedProperties();
            }

            void UpdateMode(SerializedProperty selected)
            {
                int index = selected.enumValueIndex;
                if ((uint)index >= (uint)modes.Length)
                    return;

                caption.text = modes[index];
                curveField.style.display = DisplayStyle.None;
                if (modes[index] == "INTERNAL_Custom")
                {
                    caption.text = "Custom";
                    curveField.style.display = DisplayStyle.Flex;
                }

                graph.MarkDirtyRepaint();
            }

            button.clicked += () =>
            {
                List<SequencePicker.Choice> options = new List<SequencePicker.Choice>();
                for (int i = 0; i < modes.Length; i++)
                {
                    int index = i;
                    string name = modes[i];
                    if (name == "INTERNAL_Zero")
                        continue;

                    if (name == "INTERNAL_Custom")
                        name = "Custom";

                    options.Add(new SequencePicker.Choice(name, () => SetMode(index)));
                }

                SequencePicker.Show(button, "Ease", options);
            };

            graph.generateVisualContent += context =>
            {
                if (AnimationSequencerController.Backend == null)
                    return;

                if (property.boxedValue is CustomEase ease)
                    DrawGraph(context, graph, ease);
            };
            root.TrackPropertyValue(mode, UpdateMode);
            graph.TrackPropertyValue(curve, _ => graph.MarkDirtyRepaint());
            UpdateMode(mode);
            return root;
        }

        private static void DrawGraph(MeshGenerationContext context, VisualElement graph, CustomEase ease)
        {
            Painter2D painter = context.painter2D;
            painter.strokeColor = graph.resolvedStyle.color;
            painter.lineWidth = 1.2f;
            painter.BeginPath();
            painter.MoveTo(new Vector2(0, graph.contentRect.height));
            for (int i = 1; i <= 36; i++)
            {
                float progress = i / 36f;
                painter.LineTo(new Vector2(progress * graph.contentRect.width,
                    (1 - ease.Evaluate(progress)) * graph.contentRect.height));
            }

            painter.Stroke();
        }
    }
}

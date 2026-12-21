using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace BrunoMikoski.AnimationSequencer
{
    internal sealed class AnimationSequencerWindow : EditorWindow
    {
        [SerializeField]
        private AnimationSequencerController controller;
        [SerializeField]
        private bool locked;

        private ObjectField targetField;
        private ToolbarToggle lockButton;
        private ScrollView scroll;
        private Editor inspector;

        [MenuItem("Window/Animation/Animation Sequencer")]
        private static void Open()
        {
            GetWindow<AnimationSequencerWindow>().Show();
        }

        [MenuItem("CONTEXT/AnimationSequencerController/Open in Animation Sequencer")]
        private static void OpenController(MenuCommand command)
        {
            AnimationSequencerWindow window = GetWindow<AnimationSequencerWindow>();
            window.SetTarget((AnimationSequencerController)command.context, true);
            window.Focus();
        }

        public void CreateGUI()
        {
            titleContent = new GUIContent("Animation Sequencer", SequencerUI.Icon("UnityEditor.AnimationWindow"));
            minSize = new Vector2(300, 240);
            Toolbar toolbar = new Toolbar();
            targetField = new ObjectField
            {
                objectType = typeof(AnimationSequencerController),
                allowSceneObjects = true,
                tooltip = "Pick a sequence to keep it open",
                style = { flexGrow = 1, minWidth = 0 }
            };
            targetField.RegisterValueChangedCallback(evt => SetTarget(evt.newValue as AnimationSequencerController, evt.newValue != null));
            toolbar.Add(targetField);
            lockButton = new ToolbarToggle { text = "Lock", tooltip = "Keep editing this sequence when the selection changes" };
            lockButton.RegisterValueChangedCallback(evt =>
            {
                locked = evt.newValue;
                OnSelectionChange();
            });
            toolbar.Add(lockButton);
            rootVisualElement.Add(toolbar);
            scroll = new ScrollView { style = { paddingLeft = 18, paddingRight = 6, paddingTop = 4 } };
            rootVisualElement.Add(scroll);
            if (locked && controller != null)
                SetTarget(controller, true);
            else
            {
                locked = false;
                OnSelectionChange();
            }
        }

        private void OnSelectionChange()
        {
            if (locked || scroll == null)
                return;

            AnimationSequencerController selected = null;
            if (Selection.activeGameObject != null)
                Selection.activeGameObject.TryGetComponent(out selected);

            SetTarget(selected, false);
        }

        private void OnHierarchyChange()
        {
            if (scroll == null || controller != null)
                return;

            locked = false;
            OnSelectionChange();
        }

        private void SetTarget(AnimationSequencerController next, bool pin)
        {
            locked = pin;
            controller = next;
            if (scroll == null)
                return;

            lockButton.SetValueWithoutNotify(locked);
            lockButton.SetEnabled(controller != null);
            targetField.SetValueWithoutNotify(controller);
            if (inspector != null && inspector.target != null && inspector.target == controller)
                return;

            ClearInspector();
            if (controller == null)
            {
                scroll.Add(new HelpBox("Select a GameObject with an Animation Sequencer Controller, or drag a controller into the field above.", HelpBoxMessageType.Info));
                return;
            }

            inspector = Editor.CreateEditor(controller);
            scroll.Add(new InspectorElement(inspector));
        }

        private void ClearInspector()
        {
            scroll?.Clear();
            if (inspector != null)
                DestroyImmediate(inspector);
        }

        private void OnDisable()
        {
            ClearInspector();
        }
    }
}

using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace BrunoMikoski.AnimationSequencer
{
    [CustomEditor(typeof(AnimationSequencerController), true)]
    public class AnimationSequencerControllerCustomEditor : Editor
    {
        private readonly List<long> actionIds = new List<long>();
        private AnimationSequencerController controller;
        private VisualElement root;
        private VisualElement body;
        private VisualElement details;
        private SequencePreview preview;
        private SequenceStepList steps;
        private HelpBox notice;
        private Label settingsSummary;
        private long selectedId;
        private bool rebuilding;

        private SerializedProperty SelectedStep => serializedObject.FindProperty("animationSteps").GetArrayElementAtIndex(steps.Selected);

        public override VisualElement CreateInspectorGUI()
        {
            controller = (AnimationSequencerController)target;
            AnimationSequencerAuthoring.ApplyDefaults(controller);
            serializedObject.Update();
            root = new VisualElement { name = "AnimationSequencer", focusable = true };
            SequencerUI.ApplyStyle(root);

            Foldout settings = Section("Settings", AddSettings);
            settingsSummary = SequencerUI.Caption(string.Empty);
            settings.Q<Toggle>().Add(settingsSummary);
            root.Add(settings);
            root.Add(Section("Events", AddEvents));
            preview = new SequencePreview(controller);
            root.Add(preview);
            notice = new HelpBox(string.Empty, HelpBoxMessageType.Warning);
            root.Add(notice);

            body = new VisualElement { name = "SequenceBody" };
            steps = new SequenceStepList(serializedObject);
            body.Add(steps);
            details = new VisualElement { name = "StepDetails" };
            // Let Unity align native fields against this column instead of the outer Inspector.
            details.AddToClassList(InspectorElement.ussClassName);
            details.AddToClassList("unity-inspector-main-container");
            body.Add(details);
            root.Add(body);

            steps.BeforeEdit += ClearDetails;
            steps.SelectionChanged += RebuildDetails;
            steps.Seek += preview.Seek;
            preview.PositionChanged += steps.ShowProgress;
            preview.PreviewChanged += value =>
            {
                if (value && AnimationSequencerSettings.GetInstance().AutoHideStepsWhenPreviewing)
                    body.style.display = DisplayStyle.None;
                else
                    body.style.display = DisplayStyle.Flex;
            };

            root.RegisterCallback<GeometryChangedEvent>(evt =>
            {
                root.EnableInClassList("seq-compact", evt.newRect.width < 335);
                body.EnableInClassList("seq-wide", evt.newRect.width >= 750);
            });
            root.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            root.TrackSerializedObjectValue(serializedObject, _ => Refresh());
            Refresh();
            return root;
        }

        private void OnDisable()
        {
            preview?.Dispose();
        }

        private Foldout Section(string label, Action<VisualElement> build)
        {
            Foldout section = new Foldout { text = label, name = label, value = false };
            section.RegisterValueChangedCallback(evt =>
            {
                if (evt.target != section || !evt.newValue || section.childCount != 0)
                    return;

                VisualElement fields = new VisualElement();
                build(fields);
                section.Add(fields);
                fields.Bind(serializedObject);
            });
            return section;
        }

        private void AddSettings(VisualElement parent)
        {
            SerializedProperty auto = serializedObject.FindProperty("autoplayMode");
            parent.Add(SequencerUI.Field(auto));
            PropertyField paused = SequencerUI.Field(serializedObject.FindProperty("startPaused"));
            SequencerUI.ShowWhen(paused, auto, value => value != (int)AnimationSequencerController.AutoplayType.Nothing);
            parent.Add(paused);
            parent.Add(SequencerUI.Field(serializedObject.FindProperty("playbackSpeed")));
            parent.Add(SequencerUI.Field(serializedObject.FindProperty("playType"), "Direction"));
            parent.Add(SequencerUI.Field(serializedObject.FindProperty("updateType")));
            parent.Add(SequencerUI.Field(serializedObject.FindProperty("timeScaleIndependent"), "Unscaled Time"));
            parent.Add(SequencerUI.Field(serializedObject.FindProperty("autoKill")));
            SerializedProperty loops = serializedObject.FindProperty("loops");
            parent.Add(SequencerUI.Field(loops));
            PropertyField loopType = SequencerUI.Field(serializedObject.FindProperty("loopType"));
            SequencerUI.ShowWhen(loopType, loops, value => value != 0);
            parent.Add(loopType);
        }

        private void AddEvents(VisualElement parent)
        {
            parent.Add(SequencerUI.Field(serializedObject.FindProperty("onStartEvent")));
            parent.Add(SequencerUI.Field(serializedObject.FindProperty("onProgressEvent")));
            parent.Add(SequencerUI.Field(serializedObject.FindProperty("onFinishedEvent")));
        }

        private void Refresh()
        {
            if (controller == null || rebuilding)
                return;

            AnimationSequencerAuthoring.ApplyDefaults(controller);
            float duration = steps.Refresh() * Mathf.Max(1, controller.EffectiveLoops);
            SerializedProperty autoplay = serializedObject.FindProperty("autoplayMode");
            string summary = autoplay.enumDisplayNames[autoplay.enumValueIndex];
            if (summary == "Nothing")
                summary = "Manual";
            if (controller.AutoKill)
                summary += " · Auto Kill";
            settingsSummary.text = summary + " · " + controller.Direction;

            string issue = string.Empty;
            if (AnimationSequencerController.Backend == null)
                issue = "Assign a playback backend or set up DOTween to preview.";
            else if (EditorUtility.IsPersistent(controller))
                issue = "Open this prefab in Prefab Mode to preview it.";
            else if (controller.TryGetIssue(out string reason))
                issue = reason;

            notice.text = issue;
            notice.style.display = DisplayStyle.None;
            if (issue.Length > 0)
                notice.style.display = DisplayStyle.Flex;

            preview.Refresh(duration, issue.Length == 0 && controller.AnimationSteps.Length > 0);
            if (DetailsChanged())
                RebuildDetails();
        }

        private bool DetailsChanged()
        {
            if (controller.AnimationSteps.Length == 0)
                return details.childCount != 0;

            SerializedProperty step = SelectedStep;
            if (details.childCount == 0 || selectedId != step.managedReferenceId)
                return true;

            if (!(step.managedReferenceValue is DOTweenAnimationStep))
                return false;

            SerializedProperty actions = step.FindPropertyRelative("actions");
            if (actionIds.Count != actions.arraySize)
                return true;

            for (int i = 0; i < actions.arraySize; i++)
            {
                if (actionIds[i] != actions.GetArrayElementAtIndex(i).managedReferenceId)
                    return true;
            }

            return false;
        }

        private void ClearDetails()
        {
            details.Unbind();
            details.Clear();
            actionIds.Clear();
        }

        private void RebuildDetails()
        {
            rebuilding = true;
            try
            {
                ClearDetails();
                if (controller.AnimationSteps.Length == 0)
                    return;

                SerializedProperty step = SelectedStep;
                selectedId = step.managedReferenceId;
                if (!(step.managedReferenceValue is AnimationStepBase value))
                    return;

                Label heading = new Label($"{steps.Selected + 1}. {value.DisplayName}");
                heading.AddToClassList("seq-title");
                details.Add(heading);
                SequencerUI.AddChildren(details, step);
                if (value is DOTweenAnimationStep tween)
                    AddActions(step.FindPropertyRelative("actions"), tween);

                if (details.panel != null)
                    details.Bind(serializedObject);
            }
            finally
            {
                rebuilding = false;
            }
        }

        private void AddActions(SerializedProperty actions, DOTweenAnimationStep tween)
        {
            Toolbar toolbar = new Toolbar();
            Label title = new Label($"Actions ({actions.arraySize})");
            title.AddToClassList("seq-title");
            toolbar.Add(title);
            toolbar.Add(new ToolbarSpacer { flex = true });
            ToolbarButton add = SequencerUI.Tool("Toolbar Plus", "Add an action to this target", null, "Add Action");
            add.clicked += () => SequencePicker.Actions(add, tween, type =>
            {
                if (add.panel == null)
                    return;

                DOTweenActionBase action = AnimationSequencerAuthoring.NewAction(type, tween);
                ClearDetails();
                AnimationSequencerAuthoring.Insert(actions, actions.arraySize, action);
                RebuildDetails();
            });
            toolbar.Add(add);
            details.Add(toolbar);

            for (int i = 0; i < actions.arraySize; i++)
            {
                SerializedProperty action = actions.GetArrayElementAtIndex(i);
                actionIds.Add(action.managedReferenceId);
                int index = i;
                DOTweenActionBase value = action.managedReferenceValue as DOTweenActionBase;
                Foldout foldout = new Foldout { text = value?.DisplayName ?? "Missing action", value = true };
                foldout.AddToClassList("seq-action");
                Button delete = new Button(() =>
                {
                    ClearDetails();
                    actions.DeleteArrayElementAtIndex(index);
                    serializedObject.ApplyModifiedProperties();
                    RebuildDetails();
                }) { tooltip = "Remove action", name = "RemoveAction" };
                delete.Add(new Image { image = SequencerUI.Icon("Toolbar Minus"), pickingMode = PickingMode.Ignore });
                foldout.Q<Toggle>().Add(delete);
                if (value != null)
                    SequencerUI.AddChildren(foldout, action, tween);
                details.Add(foldout);
            }
        }

        private void OnKey(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Escape && preview.IsPreviewing)
                preview.Stop();
            else if (evt.target != root && !steps.HasFocus(evt))
                return;
            else if (evt.keyCode == KeyCode.Space)
                preview.TogglePlay();
            else if (evt.keyCode == KeyCode.Home)
                preview.Seek(0);
            else if (evt.keyCode == KeyCode.End)
                preview.Seek(float.MaxValue);
            else
                return;

            evt.StopImmediatePropagation();
        }
    }
}

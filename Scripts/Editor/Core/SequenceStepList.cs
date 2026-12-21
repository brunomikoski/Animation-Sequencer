using System;
using System.Collections.Generic;
#if DOTWEEN || DOTWEEN_ENABLED
using DG.Tweening;
#endif
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using PasteMode = BrunoMikoski.AnimationSequencer.SequenceStepClipboard.PasteMode;

namespace BrunoMikoski.AnimationSequencer
{
    internal sealed class SequenceStepList : VisualElement
    {
        private const int RowHeight = 36;
        private readonly AnimationSequencerController controller;
        private readonly SerializedObject data;
        private readonly List<int> indices = new List<int>();
        private readonly List<(float start, float end)> timings = new List<(float, float)>();
        private readonly List<Row> visibleRows = new List<Row>();
        private readonly ListView list;
        private readonly ToolbarButton duplicate;
        private readonly ToolbarButton remove;
        private readonly Label count;
        private readonly Label empty;
        private bool refreshing;
        private float cycle;
        private float progress;
        private int selected;
        internal int Selected => selected;
        internal bool HasFocus(EventBase evt) => evt.target is VisualElement target && (target == list || list.Contains(target));
        internal event Action SelectionChanged;
        internal event Action BeforeEdit;
        internal event Action<float> Seek;

        private SerializedProperty Steps => data.FindProperty("animationSteps");

        internal SequenceStepList(SerializedObject data)
        {
            this.data = data;
            controller = (AnimationSequencerController)data.targetObject;
            name = "Steps";
            Toolbar header = new Toolbar();
            count = new Label { tooltip = "Drop a GameObject here to animate it" };
            count.AddToClassList("seq-title");
            header.Add(count);
            header.Add(new ToolbarSpacer { flex = true });
            ToolbarButton add = SequencerUI.Tool("Toolbar Plus", "Add a step", null, "Add Step");
            add.clicked += ShowPicker;
            header.Add(add);
            ToolbarMenu presets = new ToolbarMenu { text = "UI Presets", tooltip = "Add an editable tween on this GameObject" };
            foreach (UITweenPresets.Preset preset in Enum.GetValues(typeof(UITweenPresets.Preset)))
            {
                presets.menu.AppendAction(ObjectNames.NicifyVariableName(preset.ToString()), _ =>
                {
                    if (UITweenPresets.TryCreate(preset, controller.gameObject, out DOTweenAnimationStep step))
                        Append(step);
                }, menuAction =>
                {
                    if (UITweenPresets.TryCreate(preset, controller.gameObject, out _))
                        return DropdownMenuAction.Status.Normal;

                    return DropdownMenuAction.Status.Disabled;
                });
            }
            header.Add(presets);
            duplicate = SequencerUI.Tool("TreeEditor.Duplicate", "Duplicate selected step (Ctrl+D)", Duplicate);
            remove = SequencerUI.Tool("Toolbar Minus", "Remove selected step (Delete)", Remove);
            header.Add(duplicate);
            header.Add(remove);
            Add(header);

            list = new ListView(indices, RowHeight, () => new Row(this), BindRow)
            {
                name = "StepList",
                selectionType = SelectionType.Single,
                virtualizationMethod = CollectionVirtualizationMethod.FixedHeight,
                reorderMode = ListViewReorderMode.Animated,
                reorderable = true,
                showAlternatingRowBackgrounds = AlternatingRowBackground.ContentOnly,
                showBorder = true,
                unbindItem = (element, _) => visibleRows.Remove((Row)element)
            };
            list.selectionChanged += _ =>
            {
                if (!refreshing && list.selectedIndex >= 0 && selected != list.selectedIndex)
                    Select(list.selectedIndex);
            };
            list.itemIndexChanged += Move;
            list.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            Add(list);
            empty = new Label("Drop a GameObject here, add a step or right-click to paste.")
            {
                name = "EmptySteps",
                focusable = true
            };
            empty.AddToClassList("seq-empty");
            empty.AddManipulator(new ContextualMenuManipulator(evt =>
                evt.menu.AppendAction("Paste", _ => Paste(), _ => Status(SequenceStepClipboard.HasStep))));
            Add(empty);
            RegisterCallback<ValidateCommandEvent>(evt =>
            {
                if (CanExecute(evt.commandName))
                    evt.StopPropagation();
            });
            RegisterCallback<ExecuteCommandEvent>(evt =>
            {
                if (!CanExecute(evt.commandName))
                    return;

                if (evt.commandName == "Copy")
                    Copy();
                else
                    Paste();

                evt.StopPropagation();
            });

            RegisterCallback<DragUpdatedEvent>(evt =>
            {
                if (!TryGetDropTarget(out _))
                    return;

                DragAndDrop.visualMode = DragAndDropVisualMode.Link;
                AddToClassList("seq-drop");
                evt.StopPropagation();
            }, TrickleDown.TrickleDown);
            RegisterCallback<DragLeaveEvent>(_ => RemoveFromClassList("seq-drop"));
            RegisterCallback<DragExitedEvent>(_ => RemoveFromClassList("seq-drop"));
            RegisterCallback<DragPerformEvent>(evt =>
            {
                if (!TryGetDropTarget(out GameObject target))
                    return;

                DragAndDrop.AcceptDrag();
                RemoveFromClassList("seq-drop");
                evt.StopPropagation();
                SequencePicker.Target(count, target, step =>
                {
                    if (panel != null && target != null)
                        Append(step);
                });
            }, TrickleDown.TrickleDown);

            void ShowPicker()
            {
                SequencePicker.Steps(add, type =>
                {
                    if (panel != null)
                        Append(AnimationSequencerAuthoring.NewStep(type, controller.gameObject));
                });
            }
        }

        private bool TryGetDropTarget(out GameObject target)
        {
            target = null;
            UnityEngine.Object[] objects = DragAndDrop.objectReferences;
            if (objects.Length != 1)
                return false;

            target = objects[0] as GameObject;
            if (objects[0] is Component component)
                target = component.gameObject;

            if (target == null)
                return false;

            if (!target.scene.IsValid())
                return false;

            return target.scene == controller.gameObject.scene;
        }

        internal float Refresh()
        {
            refreshing = true;
            cycle = controller.GetCycleDuration(timings);
            int length = timings.Count;
            if (indices.Count != length)
            {
                indices.Clear();
                for (int i = 0; i < length; i++)
                    indices.Add(i);
            }

            count.text = $"Steps ({length})";
            list.style.height = Mathf.Min(8, length) * RowHeight + 8;
            list.style.display = DisplayStyle.Flex;
            empty.style.display = DisplayStyle.None;
            if (length == 0)
            {
                list.style.display = DisplayStyle.None;
                empty.style.display = DisplayStyle.Flex;
            }

            list.RefreshItems();
            selected = Mathf.Clamp(selected, 0, Mathf.Max(0, length - 1));
            if (length > 0)
                list.SetSelectionWithoutNotify(new[] { selected });

            UpdateButtons();
            refreshing = false;
            return cycle;
        }

        private void BindRow(VisualElement element, int index)
        {
            if ((uint)index >= (uint)timings.Count)
                return;

            Row row = (Row)element;
            if (!visibleRows.Contains(row))
                visibleRows.Add(row);
            row.Bind(index);
        }

        internal void ShowProgress(float fraction)
        {
            float loops = fraction * Mathf.Max(1, controller.EffectiveLoops);
            progress = Mathf.Repeat(loops, 1);
            if (controller.LoopMode == LoopType.Yoyo)
                progress = Mathf.PingPong(loops, 1);
            else if (fraction >= 1)
                progress = 1;

            foreach (Row row in visibleRows)
                row.ShowProgress(progress);
        }

        private void UpdateButtons()
        {
            duplicate.SetEnabled(controller.TryGetStepAtIndex(selected, out AnimationStepBase _));
            remove.SetEnabled(indices.Count > 0);
        }

        private void Select(int index)
        {
            selected = index;
            list.SetSelectionWithoutNotify(new[] { index });
            list.ScrollToItem(index);
            UpdateButtons();
            SelectionChanged?.Invoke();
        }

        private void FinishEdit(int index)
        {
            selected = index;
            Refresh();
            if (indices.Count != 0)
                list.ScrollToItem(selected);
            SelectionChanged?.Invoke();
        }

        private void Append(AnimationStepBase step)
        {
            BeforeEdit?.Invoke();
            SerializedProperty steps = Steps;
            int index = steps.arraySize;
            AnimationSequencerAuthoring.Insert(steps, index, step);
            FinishEdit(index);
        }

        private void Duplicate()
        {
            if (!duplicate.enabledSelf)
                return;

            BeforeEdit?.Invoke();
            AnimationSequencerAuthoring.Duplicate(Steps, selected);
            FinishEdit(selected + 1);
        }

        private static DropdownMenuAction.Status Status(bool enabled)
        {
            if (enabled)
                return DropdownMenuAction.Status.Normal;

            return DropdownMenuAction.Status.Disabled;
        }

        private bool CanExecute(string command)
        {
            switch (command)
            {
                case "Copy":
                    return duplicate.enabledSelf;
                case "Paste":
                    return SequenceStepClipboard.HasStep;
                default:
                    return false;
            }
        }

        private void Copy()
        {
            if (controller.TryGetStepAtIndex(selected, out AnimationStepBase step))
                SequenceStepClipboard.Copy(step, controller.gameObject);
        }

        private void Paste(PasteMode mode = PasteMode.Insert)
        {
            if (!SequenceStepClipboard.HasStep)
                return;

            int index = selected;
            if (mode == PasteMode.Insert)
                index = Mathf.Min(index + 1, controller.AnimationSteps.Length);
            else if ((uint)index >= (uint)controller.AnimationSteps.Length)
                return;
            else if (mode == PasteMode.KeepTarget && !SequenceStepClipboard.CanKeepTarget(controller.AnimationSteps[index]))
                return;

            BeforeEdit?.Invoke();
            int cleared = SequenceStepClipboard.Paste(Steps, index, mode);
            FinishEdit(index);
            list.Focus();
            if (cleared > 0)
                EditorWindow.focusedWindow?.ShowNotification(new GUIContent("Reassign references from other scenes."), 2);
        }

        private void Remove()
        {
            if (indices.Count == 0)
                return;

            BeforeEdit?.Invoke();
            Steps.DeleteArrayElementAtIndex(selected);
            data.ApplyModifiedProperties();
            FinishEdit(selected);
        }

        private void Move(int from, int to)
        {
            if ((uint)to >= (uint)indices.Count || from == to)
                return;

            BeforeEdit?.Invoke();
            Steps.MoveArrayElement(from, to);
            data.ApplyModifiedProperties();
            FinishEdit(to);
        }

        private void OnKey(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Delete)
                Remove();
            else if (evt.actionKey && evt.keyCode == KeyCode.D)
                Duplicate();
            else if (evt.actionKey && evt.keyCode == KeyCode.UpArrow)
                Move(selected, selected - 1);
            else if (evt.actionKey && evt.keyCode == KeyCode.DownArrow)
                Move(selected, selected + 1);
            else
                return;

            evt.StopImmediatePropagation();
        }

        private sealed class Row : VisualElement
        {
            private readonly SequenceStepList owner;
            private readonly Image icon = new Image();
            private readonly Label title = new Label();
            private readonly Label description = new Label();
            private readonly Label duration = SequencerUI.Caption(string.Empty);
            private readonly VisualElement track = new VisualElement();
            private readonly VisualElement bar = new VisualElement();
            private readonly VisualElement grip = new VisualElement();
            private readonly VisualElement marker = new VisualElement();
            private string resizeField;
            private string dragField;
            private float startX;
            private float initialValue;
            private float pendingValue;
            private bool moved;
            private int index;

            internal Row(SequenceStepList owner)
            {
                this.owner = owner;
                AddToClassList("seq-row");
                title.AddToClassList("seq-step-name");
                Add(icon);
                VisualElement summary = new VisualElement();
                summary.AddToClassList("seq-summary");
                summary.Add(title);
                description.AddToClassList("seq-description");
                summary.Add(description);
                Add(summary);
                Add(duration);
                Add(track);
                track.AddToClassList("seq-track");
                bar.AddToClassList("seq-bar");
                grip.AddToClassList("seq-grip");
                bar.Add(grip);
                marker.pickingMode = PickingMode.Ignore;
                marker.AddToClassList("seq-marker");
                track.Add(bar);
                track.Add(marker);
                track.RegisterCallback<PointerDownEvent>(BeginDrag);
                track.RegisterCallback<PointerMoveEvent>(Drag);
                track.RegisterCallback<PointerUpEvent>(Release);
                track.RegisterCallback<PointerCaptureOutEvent>(_ => CancelDrag());
                track.RegisterCallback<ClickEvent>(evt =>
                {
                    if (moved || evt.button != 0)
                        return;

                    float value = track.WorldToLocal(evt.position).x / track.contentRect.width;
                    owner.Seek?.Invoke(Mathf.Clamp01(value) * owner.cycle);
                });
                this.AddManipulator(new ContextualMenuManipulator(evt =>
                {
                    owner.Select(index);
                    evt.menu.AppendAction("Copy", _ => owner.Copy(), _ => Status(owner.duplicate.enabledSelf));
                    evt.menu.AppendAction("Paste After", _ => owner.Paste(), _ => Status(SequenceStepClipboard.HasStep));
                    evt.menu.AppendAction("Paste Over", _ => owner.Paste(PasteMode.Replace), _ => Status(SequenceStepClipboard.HasStep));
                    if (SequenceStepClipboard.CanKeepTarget(owner.controller.AnimationSteps[index]))
                        evt.menu.AppendAction("Paste Values (Keep Target)", _ => owner.Paste(PasteMode.KeepTarget));

                    evt.menu.AppendSeparator();
                    evt.menu.AppendAction("Duplicate", _ => owner.Duplicate(), _ => Status(owner.duplicate.enabledSelf));
                    evt.menu.AppendAction("Move Up", _ => owner.Move(index, index - 1), _ => Status(index > 0));
                    evt.menu.AppendAction("Move Down", _ => owner.Move(index, index + 1), _ => Status(index < owner.indices.Count - 1));
                    evt.menu.AppendSeparator();
                    evt.menu.AppendAction("Remove", _ => owner.Remove());
                }));
            }

            private void BeginDrag(PointerDownEvent evt)
            {
                moved = false;
                if (evt.button != 0 || owner.controller.AnimationSteps[index] == null)
                    return;

                if (evt.target != bar && evt.target != grip)
                    return;

                dragField = "delay";
                if (evt.target == grip)
                    dragField = resizeField;

                startX = evt.position.x;
                initialValue = owner.Steps.GetArrayElementAtIndex(index).FindPropertyRelative(dragField).floatValue;
                track.CapturePointer(evt.pointerId);
                evt.StopPropagation();
            }

            private void Drag(PointerMoveEvent evt)
            {
                if (dragField == null || !track.HasPointerCapture(evt.pointerId))
                    return;

                float dx = evt.position.x - startX;
                if (!moved && Mathf.Abs(dx) < 2)
                    return;

                moved = true;
                float change = dx * owner.cycle / track.contentRect.width;
                int repeats = 1;
                if (owner.controller.AnimationSteps[index] is DOTweenAnimationStep tween)
                    repeats = tween.EffectiveLoopCount;

                if (dragField != "delay")
                    change /= repeats;
                pendingValue = Mathf.Max(0, Mathf.Round((initialValue + change) * 100) / 100);
                change = pendingValue - initialValue;
                (float start, float end) = owner.timings[index];
                if (dragField == "delay")
                    start += change;
                end += change * repeats;
                bar.style.left = Length.Percent(100 * start / owner.cycle);
                bar.style.width = Length.Percent(100 * (end - start) / owner.cycle);
                description.text = $"{ObjectNames.NicifyVariableName(dragField)}  {pendingValue:0.00} s";
                evt.StopPropagation();
            }

            private void Release(PointerUpEvent evt)
            {
                if (dragField == null)
                    return;

                // Commit once so dragging is one Undo operation and never rebuilds a running preview per pixel.
                if (moved)
                {
                    SerializedProperty step = owner.Steps.GetArrayElementAtIndex(index);
                    step.FindPropertyRelative(dragField).floatValue = pendingValue;
                    owner.data.ApplyModifiedProperties();
                    owner.Select(index);
                }

                track.ReleasePointer(evt.pointerId);
                CancelDrag();
                evt.StopPropagation();
            }

            private void CancelDrag()
            {
                if (dragField == null)
                    return;

                dragField = null;
                if (moved && (uint)index < (uint)owner.timings.Count)
                    Bind(index);
            }

            internal void Bind(int rowIndex)
            {
                dragField = null;
                index = rowIndex;
                AnimationStepBase step = owner.controller.AnimationSteps[index];
                tooltip = step?.GetDisplayNameForEditor(index + 1) ?? $"{index + 1}. Missing step";
                (float start, float end) = owner.timings[index];
                title.text = tooltip;
                description.text = $"At {start:0.##} s";
                if (step is DOTweenAnimationStep tween)
                {
                    title.text = $"{index + 1}. Missing target";
                    if (tween.Target != null)
                        title.text = $"{index + 1}. {tween.Target.name}";
                    if (tween.Target == owner.controller.gameObject)
                        title.text = $"{index + 1}. Self";

                    description.text = "Add an action";
                    if (tween.Actions.Length > 0)
                        description.text = tween.GetActionSummary();
                }
                else if (step is SetTargetStep set && set.Target != null)
                {
                    title.text = $"{index + 1}. {set.Target.name}";
                    description.text = set.DisplayName.Replace("Set Target ", "Set ");
                    if (set is SetGameObjectActiveStep toggle)
                        description.text = $"Set Active · {toggle.Active}";
                }
                else if (step is WaitForIntervalStep)
                    title.text = $"{index + 1}. Wait";
                else if (step is PlaySequenceAnimationStep nested && nested.Sequencer != null)
                {
                    title.text = $"{index + 1}. {nested.Sequencer.name}";
                    description.text = step.DisplayName;
                }

                bool joined = step?.FlowType == FlowType.Join;
                EnableInClassList("seq-joined", joined);
                if (step == null || step.TryGetIssue(out _))
                    icon.image = SequencerUI.Icon("console.warnicon.sml");
                else if (joined)
                    icon.image = SequencerUI.Icon("Linked");
                else
                    icon.image = GetIcon(step);
                duration.text = $"{end - start:0.##} s";
                resizeField = null;
                if (step is GameObjectAnimationStep || step is PlayParticleSystemAnimationStep)
                    resizeField = "duration";
                else if (step is WaitForIntervalStep)
                    resizeField = "interval";

                grip.style.display = DisplayStyle.None;
                if (resizeField != null)
                    grip.style.display = DisplayStyle.Flex;
                track.tooltip = $"{step?.FlowType} · {start:0.##} – {end:0.##} s. Click to scrub. Drag the bar to change delay.";
                if (resizeField != null)
                    track.tooltip += " Drag its right edge to change duration.";
                if (owner.cycle > 0 && AnimationSequencerSettings.GetInstance().DrawTimingsWhenPreviewing)
                {
                    track.style.display = DisplayStyle.Flex;
                    bar.style.left = Length.Percent(100 * start / owner.cycle);
                    bar.style.marginLeft = 0;
                    if (end == start && start == owner.cycle)
                        bar.style.marginLeft = -3;
                    bar.style.width = Length.Percent(100 * (end - start) / owner.cycle);
                    ShowProgress(owner.progress);
                }
                else
                    track.style.display = DisplayStyle.None;
            }

            private static Texture GetIcon(AnimationStepBase step)
            {
                switch (step)
                {
                    case GameObjectAnimationStep target:
                        return AssetPreview.GetMiniThumbnail(target.Target);
                    case SetTargetStep set:
                        return AssetPreview.GetMiniThumbnail(set.Target);
                    case PlayParticleSystemAnimationStep particles:
                        return AssetPreview.GetMiniThumbnail(particles.ParticleSystem);
                    case InvokeCallbackAnimationStep _:
                        return SequencerUI.Icon("Animation.AddEvent");
                    case WaitForIntervalStep _:
                        return SequencerUI.Icon("Animation.NextKey");
                    default:
                        return SequencerUI.Icon("UnityEditor.AnimationWindow");
                }
            }

            internal void ShowProgress(float fraction)
            {
                marker.style.left = Length.Percent(fraction * 100);
            }
        }
    }
}

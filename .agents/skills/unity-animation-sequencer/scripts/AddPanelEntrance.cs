using System;
using BrunoMikoski.AnimationSequencer;
using UnityEditor;
using UnityEngine;

GameObject target = Selection.activeGameObject;
if (EditorApplication.isPlayingOrWillChangePlaymode)
    throw new InvalidOperationException("Author in Edit Mode.");
if (Selection.gameObjects.Length != 1)
    throw new InvalidOperationException("Select one UI GameObject.");
if (EditorUtility.IsPersistent(target))
    throw new InvalidOperationException("Open the prefab in Prefab Mode.");
if (target.TryGetComponent(out AnimationSequencerController existing) && existing.AnimationSteps.Length > 0)
    throw new InvalidOperationException("This controller already has steps. Tune them in place or choose an empty target.");
if (!UITweenPresets.TryCreate(UITweenPresets.Preset.FadeIn, target, out DOTweenAnimationStep fade))
    throw new InvalidOperationException("Select a CanvasGroup, Graphic or UI Document.");
if (!UITweenPresets.TryCreate(UITweenPresets.Preset.SlideIn, target, out DOTweenAnimationStep slide))
    throw new InvalidOperationException("The slide needs a RectTransform or UI Document.");

slide.FlowType = FlowType.Join;
if (fade.TryGetIssue(out string fadeError))
    throw new InvalidOperationException(fadeError);
if (slide.TryGetIssue(out string slideError))
    throw new InvalidOperationException(slideError);

Undo.IncrementCurrentGroup();
int group = Undo.GetCurrentGroup();
Undo.SetCurrentGroupName("Add panel entrance");
AnimationSequencerController controller = existing;
try
{
    if (controller == null)
    {
        controller = Undo.AddComponent<AnimationSequencerController>(target);
        AnimationSequencerAuthoring.ApplyDefaults(controller);
        controller.SetAutoplayMode(AnimationSequencerController.AutoplayType.Nothing);
        controller.SetTimeScaleIndependent(true);
    }

    AnimationSequencerAuthoring.Append(controller, fade);
    AnimationSequencerAuthoring.Append(controller, slide);
    Undo.CollapseUndoOperations(group);
}
catch
{
    Undo.RevertAllDownToGroup(group);
    throw;
}

return new { target = target.name, steps = controller.AnimationSteps.Length, seconds = controller.GetCycleDuration() };

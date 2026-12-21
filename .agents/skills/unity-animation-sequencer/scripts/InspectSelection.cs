using System;
using System.Collections.Generic;
using BrunoMikoski.AnimationSequencer;
using UnityEditor;
using UnityEngine;

GameObject target = Selection.activeGameObject;
if (Selection.gameObjects.Length != 1)
    throw new InvalidOperationException("Select one GameObject.");
if (!target.TryGetComponent(out AnimationSequencerController controller))
    throw new InvalidOperationException("The selection has no Animation Sequencer Controller.");

List<(float start, float end)> times = new List<(float start, float end)>();
float seconds = controller.GetCycleDuration(times);
List<object> rows = new List<object>();
for (int i = 0; i < controller.AnimationSteps.Length; i++)
{
    AnimationStepBase step = controller.AnimationSteps[i];
    List<object> actions = new List<object>();
    if (step is DOTweenAnimationStep tween)
    {
        foreach (DOTweenActionBase action in tween.Actions)
        {
            actions.Add(new
            {
                action = action?.DisplayName,
                direction = action?.Direction.ToString(),
                relative = action?.IsRelative,
                easing = action?.Ease?.Ease.ToString(),
                element = (action as VisualElementAction)?.ElementName
            });
        }
    }

    rows.Add(new
    {
        index = i,
        name = step?.GetDisplayNameForEditor(i + 1),
        flow = step?.FlowType.ToString(),
        delay = step?.Delay,
        duration = (step as GameObjectAnimationStep)?.Duration,
        start = times[i].start,
        end = times[i].end,
        actions
    });
}

controller.TryGetIssue(out string issue);
return new
{
    target = target.name,
    backend = AnimationSequencerController.Backend?.GetType().Name,
    cycleSeconds = seconds,
    direction = controller.Direction.ToString(),
    controller.PlaybackSpeed,
    controller.AutoKill,
    loops = controller.Loops,
    controller.TimeScaleIndependent,
    issue,
    rows
};

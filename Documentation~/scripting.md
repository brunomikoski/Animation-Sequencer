# Scripting Animation Sequencer

[Component example](../README.md#play-from-code) · [Inspector guide](index.md) · [Migration](../CHANGELOG.md#upgrading)

Use the `BrunoMikoski.AnimationSequencer` namespace and runtime assembly. Keep an [AnimationSequencerController](../Scripts/Runtime/Core/AnimationSequencerController.cs) reference on the owning script. Set **Autoplay Mode** to **Nothing** when that script controls playback.

## Playback

| Operation | Behaviour |
| --- | --- |
| `Play()` | Creates playback from the current pose using the component's direction. |
| `PlayForward()` / `PlayBackwards()` | Reuses active playback and starts at the corresponding boundary. Pass `resetFirst: false` or `completeFirst: false` to change direction in place. |
| `Pause()`, `Resume()`, `TogglePause()` | Control the current playback. |
| `SetTime(seconds, false)` / `SetProgress(fraction, false)` | Seek and pause. DOTween evaluates Set steps in both directions, including those in nested sequences. It skips intervening Invoke Callback steps, timeline start and finish events and particle play or stop commands. |
| `Complete(withCallbacks)` | Skip to the end. Set steps still apply. An Invoke Callback step requires both `withCallbacks` and its own **Invoke On Skip To End** setting. |
| `Rewind()` / `Kill()` | Rewind active playback or end it at the current pose. |
| `StopAndRestore()` | Clear playback and restore captured values, including after Auto Kill. On Enable autoplay calls this on disable. |
| `PlayEnumerator()` / `PlayAsync()` | Use a coroutine or, with UniTask installed, await playback. |

Turn **Auto Kill** off to reuse a completed sequence for reversal. Call `StopAndRestore()` before a fresh `Play()` when an interrupted From tween must restart from its authored pose. Use `ReplaceTarget<T>` or `ReplaceTargets` before creating playback to redirect GameObject tween steps.

Going backwards past a Set restores the value immediately before that step. For example, if a panel starts visible, turns off at 0.2 seconds and turns on at 0.6, reversing to 0.4 hides it. Reversing to 0.1 shows it again. A seek to exactly 0.2 applies the first Set. Stop restores the original pose.

The optional action passed to `Play`, `PlayForward` or `PlayBackwards` belongs to that request. Starting another request replaces it. The action runs once at the final boundary for its direction. Use `OnStartEvent`, `OnProgressEvent` and `OnFinishedEvent` for persistent listeners. Boundary events can run on each loop. `Complete(false)` controls Invoke Callback steps, so do not use it as a global mute for events.

For manual update, set **Update Type** to **Manual**. While the component is playing, call `controller.Playback.Tick(deltaSeconds)` from your update loop. The supplied backend advances that sequence only.

## Editor authoring

Put editor code in an Editor folder or an editor-only assembly. Reference `BrunoMikoski.AnimationSequencer.Editor` and the runtime assembly. The following helper appends two editable steps to an empty controller. Pass the GameObject to animate, which may be a child of the controller.

```csharp
using BrunoMikoski.AnimationSequencer;
using UnityEngine;

public static class PanelEntrance
{
    public static bool TryAdd(AnimationSequencerController controller, GameObject panel)
    {
        if (controller.AnimationSteps.Length != 0)
            return false;

        if (!UITweenPresets.TryCreate(UITweenPresets.Preset.FadeIn, panel, out DOTweenAnimationStep fade))
            return false;

        if (!UITweenPresets.TryCreate(UITweenPresets.Preset.SlideIn, panel, out DOTweenAnimationStep slide))
            return false;

        slide.FlowType = FlowType.Join;
        AnimationSequencerAuthoring.Append(controller, fade);
        AnimationSequencerAuthoring.Append(controller, slide);
        return true;
    }
}
```

For a named UI Toolkit element, assign `ElementName` on both [VisualElementAction](../Scripts/Runtime/Core/DOTweenActions/VisualElementActions.cs) instances before appending. For an existing controller, use `TryGetStepAtIndex<T>` and `TryGetActionAtIndex<T>` to edit the intended fields. The [skill's entrance script](../.agents/skills/unity-animation-sequencer/scripts/AddPanelEntrance.cs) shows selection checks, defaults and Undo grouping.

Call `controller.TryGetIssue(out string issue)` to find the first invalid step. `GetCycleDuration()` measures a single cycle without generating a tween. Pass a reusable `List<(float start, float end)>` to collect one timing pair per step. Recalculate when the instructions change. The UI Toolkit Inspector uses that schedule to draw the visible rows.

## Add a DOTween action

Use a serializable, concrete class with a public parameterless constructor. Unity's type cache supplies the picker. [ComponentTweenAction<T>](../Scripts/Runtime/Core/DOTweenActions/ComponentTweenAction.cs) resolves the component and retains the preview target. This example animates a uGUI Slider without sending value-change events while scrubbing.

**First import from Git** · Run DOTween Setup and commit the generated `DOTween.Modules.asmdef`, its `.meta` file and the scripting defines in `ProjectSettings/ProjectSettings.asset` for your build targets. An unguarded override can fail with `CS0115` before DOTween registers its scripting define.

Keep your class and serialized fields available during setup. Guard the DOTween import and overrides as shown below, including `AddTweenToSequence` on custom steps. The controller itself is available without a DOTween define. If you use assembly definition version defines, add the same DOTween condition to your extension assembly. Version defines are local to each assembly.

```csharp
using System;
using BrunoMikoski.AnimationSequencer;
#if DOTWEEN || DOTWEEN_ENABLED
using DG.Tweening;
#endif
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public sealed class SliderValueAction : ComponentTweenAction<Slider>
{
    public override string DisplayName => "Slider Value";

    [SerializeField]
    private float endValue = 1f;
    public float EndValue
    {
        get => endValue;
        set => endValue = value;
    }

#if DOTWEEN || DOTWEEN_ENABLED
    private float original;

    protected override Tweener CreateTween(Slider target, float duration)
    {
        original = target.value;
        return DOTween.To(() => target.value, target.SetValueWithoutNotify, EndValue, duration);
    }

    public override void ResetToInitialState()
    {
        if (PreviousTarget != null)
            PreviousTarget.SetValueWithoutNotify(original);
    }
#endif
}
```

The base class applies direction, easing and relative mode. The action owns the original value. To implement a custom step, subclass [AnimationStepBase](../Scripts/Runtime/Core/Steps/AnimationStepBase.cs). Include delay in `GetDuration()`, validate required references in `TryGetIssue` and restore what you change. For DOTween, use `AppendOrJoin(parent, tween)` once per step. Group several operations into one child sequence so a delay affects just that step.

A sequence with Set steps needs DOTween to evaluate callbacks when seeking. If a custom step uses an event for a side effect such as sound, check `IsSeekingSilently` inside its callback and skip the side effect when true. To request callbacks explicitly, call `controller.Playback.Seek(seconds, false, true)` on active playback. Progress updates and playback completion keep their usual behaviour.

## Alternate backends

[DOTweenBackend](../Scripts/Runtime/Core/DOTweenBackend.cs) is the supplied production adapter. Swapping libraries requires an implementation of [ISequenceBackend and ISequencePlayback](../Scripts/Runtime/Core/ISequenceBackend.cs), including a mapping for the actions you use. The existing `DOTweenAnimationStep` and `DOTweenActionBase` type names preserve serialized data.

1. Register the adapter through `AnimationSequencerController.Backend` before autoplay. Register it in the editor too for previews. The assignment affects newly created playbacks.
2. Read typed steps and actions. Respect Append, Join, delay, loops, direction, relative mode, update mode, speed, unscaled time and Auto Kill. Capture original values before applying From actions. Implement ease evaluation.
3. Support manual ticks and bidirectional seeking in seconds without advancing unrelated animations. Honour the callback flag when seeking. Make captured state available to `Restore()` after completion or kill.
4. Call `NotifyStart()` and `NotifyEnd()` at their timeline boundaries when `AnimationSequencerController.InvokeEvents` allows events. Apply the same policy to `OnProgressEvent`. Call `NotifyCompletion(direction)` once at final completion. Keep Set operations independent of event listeners.

With DOTween installed, `PlayingSequence`, `GenerateSequence()`, `AddTweenToSequence` and `GenerateTween_Internal` remain available for library-specific code. When removing DOTween, also remove its scripting symbols and adapt custom code that references its API. Without a registered backend, the component data and Inspector remain available and playback is disabled.

---
name: unity-animation-sequencer
description: Author, tune, preview and debug tween animations on an AnimationSequencerController in Unity. Use for animated panels, UI Toolkit elements, uGUI, TMP, scene objects, particle timing, easing, replay and sequence callbacks.
---

# Unity Animation Sequencer

Keep the sequence editable on the GameObject's **Animation Sequencer Controller**. Preserve existing component references, UnityEvents and unrelated steps. Prefer the project's existing playback hooks.

## Inspect before editing

1. Identify the scene or prefab and its owner. Check for unsaved work and existing animation drivers. Open prefab assets in Prefab Mode. Stop previews on the target before recording its resting pose.
2. Inspect the installed `com.brunomikoski.animationsequencer` package. Look for `UITweenPresets` and `AnimationSequencerAuthoring` before using the helpers below. Older releases may only have the IMGUI Inspector.
3. Check the target component, layout constraints, alpha, active state, transform and input state. If a layout group or Animator writes the same property, animate a visual child. If a controller already has steps, tune them in place.
4. Determine who starts the animation. Use **On Enable** for a reusable panel that resets on disable, **Awake** for one-time startup or **Nothing** for manual playback. Enable **Unscaled Time** for paused menus. Keep the project's window lifecycle and input handling intact.

## Choose the motion

Start from the authored resting pose. Prefer a shorter offset or a fade alone when reduced motion is requested. These timings are starting points.

| Goal | Steps | Timing |
| --- | --- | --- |
| Panel entrance | Fade In and Slide In, joined | 0.20 s OutQuad and 0.24 s OutCubic |
| Panel exit | Fade Out and Slide Out, joined | 0.15 s InQuad and 0.18 s InCubic |
| Card stack | Fade and rise each card, staggered by 0.09 s | 0.22 s OutQuad and 0.42 s OutCubic |
| Icon reveal | Pop In with a short delay | 0.24 s OutBack |
| Confirmation | Pulse a Transform child | 0.28 s with two oscillations |
| Progress | RectTransform Size with a left pivot, or Fill Amount on a filled Image | 0.25–0.45 s InOutCubic |

- **Append** starts after the preceding group. **Join** shares that group's start. Delay offsets one step. Multiple actions on a Tween Target share timing. Use separate joined steps for different durations or repeated action types.
- **From** starts at the action value and finishes at the authored pose. **To** moves toward the action value. Choose **Is Relative** for offsets. Positive Y points up in anchored uGUI coordinates and down in UI Toolkit.
- For uGUI, fade a whole panel using a CanvasGroup or a single Graphic directly. A fade leaves input and raycast settings unchanged. Coordinate those with the owner.
- For a UI Document, target the GameObject carrying it. Use **Pick** on an Element action, or set `VisualElementAction.ElementName` to a unique UXML name. Empty means the document root. Wait for the live tree before playing. Avoid a USS transition on the same property.
- For particles, set the step's delay, duration and **Stop Emitting When Over** explicitly. Use Join to overlap another action. For nested sequences, check for cycles.

## Author

In the Inspector, drag a child onto the step list and choose an action or preset. **UI Presets** targets the owner. Use **Window → Animation → Animation Sequencer** and **Lock** when selecting other objects. In editor scripts, call `UITweenPresets.TryCreate` with the actual target, set timing and flow, then `AnimationSequencerAuthoring.Append`. Use `TryGetStepAtIndex<T>` and `TryGetActionAtIndex<T>` for existing entries. Record Undo before changing values and prefab instance modifications afterward. Let Unity serialize managed references.

In 0.6.1 and later, right-click a step and use **Copy** and **Paste After** to insert an independent copy in the same or another controller. For an empty list, right-click the drop area and choose **Paste**. Use **Paste Values (Keep Target)** to transfer motion between two existing Tween Target rows. **Paste Over** replaces the entire row. Check changes to the destination before replacing a step. **Self** follows the new owner. Reassign any scene references cleared during paste, including waypoints and UnityEvent targets.

### Optional Unity CLI helpers

The two scripts require a connected Unity editor with Unity CLI and the Pipeline package. Keep them in this skill folder, outside Assets. Inspect the commands and run from the Unity project root. Adjust the path if the skill is installed elsewhere.

```powershell
$skill = ".agents/skills/unity-animation-sequencer"
unity command --project-path "$PWD" script eval --file "$skill/scripts/InspectSelection.cs" --result-only
```

[InspectSelection.cs](scripts/InspectSelection.cs) reads a single selected controller and reports zero-based indices, timing, actions, easing, backend and validation issues. The Inspector numbers rows from one.

When asked to add an entrance to an empty selected panel, use [AddPanelEntrance.cs](scripts/AddPanelEntrance.cs). It requires a RectTransform with CanvasGroup or Graphic, or a live UI Document. It creates a fade and joined slide as one undoable edit, preserves settings on an existing empty controller, refuses to overwrite steps and leaves saving to the caller. A new controller uses manual playback and unscaled time.

```powershell
unity command --project-path "$PWD" script eval --file "$skill/scripts/AddPanelEntrance.cs" --result-only
```

## Verify and hand off

1. Check `TryGetIssue` and `GetCycleDuration`. Confirm the expected targets and timings, especially delayed joins. If preview is unavailable, check the backend and Prefab Mode.
2. Scrub the start, midpoint and end. Test backward scrubbing across Set steps. Try Loop, then Stop. Confirm the original pose and inherited styles return. Keep Edit Mode events off unless their listeners have been reviewed.
3. Follow the project's Play Mode rules. Check interruption, replay, disable and re-enable. For reversal keep **Auto Kill** off and call `PlayBackwards(completeFirst: false)`. Use `StopAndRestore()` for a full reset. A callback supplied to `Play` belongs to that request. Use the component's UnityEvents for persistent listeners.
4. Check Console errors, unexpected overrides and dirty scenes. Save only the intended asset when appropriate. Report the component, steps, timing and tests, including any preview or runtime checks you could not run.

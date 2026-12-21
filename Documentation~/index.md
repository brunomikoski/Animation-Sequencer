# Animation Sequencer Inspector

[Overview and installation](../README.md) · [Scripting](scripting.md) · [Upgrade notes](../CHANGELOG.md#upgrading)

Add **UI → Animation Sequencer Controller** to the GameObject that owns the animation. Select the component to edit the sequence. For prefabs, open Prefab Mode first. To keep a sequence visible while selecting other objects, choose **Open in Animation Sequencer** from its component menu. The dockable window can follow selection or stay locked to one controller.

![The component Inspector with the fourth step selected, timing bars on the left and action fields on the right](images/inspector.png)

A wide Inspector puts the selected step beside the list. A narrow one puts the fields below it. Only the visible rows and the selected step's fields need to be displayed.

## Timing and targets

- **UI Presets** creates editable steps on the controller's GameObject. Drag a GameObject from the same scene or prefab onto the list to pick a preset or action for that object. Escape cancels the drop.
- **Add Step → Tween Target** lets you assign a target and add one or more actions. The picker explains missing components and duplicate actions. Actions on one step share a duration. Use separate joined steps for different timings.
- **Append** starts a new group after the longest scheduled step. **Join** starts at the beginning of that group. A link icon marks joined steps. **Delay** offsets just that step. The right edge of each bar shows when it finishes.
- **From** starts at the configured value and returns to the authored pose. **To** animates toward the configured value. **Is Relative** treats a movement as an offset. Choose an **Ease** by name or choose **Custom** to edit an animation curve.
- The bars show one cycle. The scrubber spans the full sequence. A loop count of 0 or 1 plays once. A count of 2 plays twice. Use −1 for endless controller playback. Edit Mode limits an endless loop to ten cycles.

Use a visual child when a layout group or Animator controls the parent transform. Fading a CanvasGroup leaves input and raycast settings unchanged. Coordinate interaction with the UI owner.

## Examples

These recipes describe the GIFs in the [README](../README.md). Build them with your own artwork and targets. The times are in seconds.

### Checkpoint panel

Use a RectTransform with a CanvasGroup, a badge child and a left-pivoted progress bar. Save the panel in its visible resting pose and give the bar a final size of 206.4 × 6.

| Step | Target and action | Flow | Delay | Duration | Ease |
| --- | --- | --- | ---: | ---: | --- |
| 1 | Panel · Fade In from 0 | Append | 0 | 0.20 | OutQuad |
| 2 | Panel · Slide In from a relative Y of −24 | Join | 0 | 0.24 | OutCubic |
| 3 | Badge · Scale from 0.55 on each axis | Join | 0.06 | 0.30 | OutBack |
| 4 | Progress · RectTransform Size from 137.6 × 6 | Join | 0.17 | 0.42 | InOutCubic |
| 5 | Wait for Interval | Append | 0 | 0.08 | — |
| 6 | Badge · Pulse | Append | 0 | 0.28 | Linear |

The first four steps finish at 0.59. The pulse starts at 0.67 and the sequence lasts 0.95. At 0.38 the bar should be 172 units wide. Stop should restore its width to 206.4.

### Upgrade cards

Put the controller on an object with a **UI Document**. Give the three card roots unique UXML names. Use **Pick** on each Element action. A blank name selects the document root. The document needs a live visual tree. If you create it in code, choose manual playback and play after the elements exist.

1. Give each card an **Element Opacity** action from 0 over 0.22 s with OutQuad and a separate **Element Translate** action from a relative (0, 64) over 0.42 s with OutCubic. Positive Y goes down in UI Toolkit.
2. Append the first action and join all the others. Set the delays for the three cards to 0, 0.09 and 0.18. For each card's named icon, add **Element Scale** from (0.58, 0.58) over 0.38 s with OutBack, starting 0.06 s after its card.
3. At 0.75, scale the middle card to (1.12, 1.12) over 0.35 s and lift it 6 points. Fade its neighbours to 0.55 starting at 0.80. Reveal the selection label at 0.93.

Avoid USS transitions that animate the same properties. Stop restores inline styles, including an unset value that inherits from a stylesheet.

### Treasure chest

Put the lid's pivot at the hinge and the latch's pivot at its lower edge. Animate local transforms so the whole chest can move as a unit. The example uses one group with delayed joined steps.

| Start | Action | Duration |
| ---: | --- | ---: |
| 0.12 | Rotate the latch to −107° on X with OutCubic | 0.25 |
| 0.29 | Rotate the lid to 105° on X with OutBack | 0.55 |
| 0.51 | Raise the gem from inside the chest with OutBack | 0.64 |
| 0.52 | Scale the gem up and spin it 315° on Y using Fast Beyond 360 | 0.50 and 1.80 |
| 0.55 | Play Particle System with **Stop Emitting When Over** | 1.15 |
| 1.98 | Lower the gem and shrink it | 0.43 |
| 2.26 | Close the lid, then start returning the latch at 2.59 | 0.38 and 0.25 |

The particle step occupies one row. Its delay leaves the latch and lid timings alone. Turn off **Play On Awake** on the emitter. In Edit Mode the preview simulates the system for the step's duration. In Play Mode, **Stop Emitting When Over** stops new particles at the end of the step. Existing particles live out their remaining lifetime. Leave the option off to let the system keep playing.

## Preview and editing

For a panel in Prefab Mode, switch the Scene view to 2D and frame the panel with **F**. Press Play in the component toolbar, drag the scrubber or type a time in seconds. **Loop** repeats the Edit Mode preview independently of saved loops. Changing a field rebuilds the preview at its current time.

| Gesture | Result |
| --- | --- |
| Click a row or use arrow keys | Inspect the step |
| Drag the left handle or use Ctrl/Cmd + Up or Down | Reorder |
| Ctrl/Cmd + C or V with list focus | Copy the selected step or insert a copy after the selection |
| Ctrl/Cmd + D or Delete | Duplicate or remove the selected step |
| Right-click a row | Copy, paste, duplicate, move or remove |
| Click a track | Scrub to that time in the first cycle |
| Drag a bar or its right edge | Change delay or duration in 0.01 s increments. Release to commit one Undo operation |
| Space, Home, End with list focus | Play or pause, go to the start, go to the end |
| Escape in the Inspector or Stop | End the Edit Mode preview and restore target values |

Edit Mode uses a temporary copy of the instructions against the original targets. Only one preview runs at a time. Stopping, detaching the Inspector, saving a scene or prefab, reloading scripts or entering Play Mode ends the preview. Play Mode controls operate on the live component.

Use **Preferences → Animation Sequencer** to show timing bars, hide steps during playback or run events in Edit Mode. Events default to off. Review listeners before enabling them. Stop cannot undo arbitrary code executed by an event or a custom step.

Use **Assets → Create → Animation Sequencer → Create Animation Sequencer Default** for project-wide defaults. Without a defaults asset the editor uses temporary values.

## Copy and paste steps

Right-click a step and choose **Copy**. Open the destination controller in the Inspector or the docked window. Right-click the destination row and choose how to apply the copy.

| Command | Result |
| --- | --- |
| **Paste After** | Insert the copy after this row. In an empty list, right-click the drop area and choose **Paste**. |
| **Paste Over** | Replace the row with the copied step, including its target. |
| **Paste Values (Keep Target)** | Transfer timing, loops, easing and all actions to the existing target. Available when both rows are **Tween Target** steps. |

For example, tune a punch on one badge, then use **Paste Values (Keep Target)** on each of the other badges. Each copy is independent. Change one delay to stagger the motion, preview the result and press **Stop** to restore the pose.

**Self** follows the receiving controller. Other targets in the same scene and shared assets keep their references. When moving between scenes or Prefab Mode stages, Unity cannot save a link to another scene. The editor clears those references and prompts you to reassign them. Check waypoints and event listeners as well as the main target.

The step clipboard is shared across sequencer views until scripts reload or you copy another step. It leaves the system text clipboard alone. Each paste is one Undo operation.

## Other steps and actions

- Move, rotate or scale Transforms. Follow paths, punch or shake position, rotation or scale.
- Move or resize RectTransforms. Animate CanvasGroup or Graphic opacity, Graphic color, Image fill, or TextMesh Pro text and opacity.
- Set a GameObject's active state or apply properties to a Transform, RectTransform, CanvasGroup, Graphic or Image. Set Active can turn a child off and later on, even when it starts on.
- Wait, run a callback or play another sequence. A nested sequence must not reference its parent, directly or indirectly.

If preview is disabled, read the message above the steps. Check for missing targets, an empty action list, unresolved element names, a circular reference or a missing [playback backend](scripting.md#alternate-backends).

# Changelog

## 0.6.1 · 2026-12-21

### Added

- Copy a step between controllers in the Inspector or the docked window. Paste after a row, replace it, or keep the destination tween's target while transferring timing, actions and curves. Each paste supports Undo. See [Copy and paste steps](Documentation~/index.md#copy-and-paste-steps) and [#96](https://github.com/brunomikoski/Animation-Sequencer/issues/96).

### Fixed

- The controller's progress range includes its idle value of `-1`. Existing prefabs keep their values and animation clips still drive progress from 0 to 1. [#82](https://github.com/brunomikoski/Animation-Sequencer/issues/82)
- The [custom action example](Documentation~/scripting.md#add-a-dotween-action) now compiles before DOTween registers its scripting define. If you copied the old example or wrote a custom step, guard the DOTween import and overrides in your own script too. [#90](https://github.com/brunomikoski/Animation-Sequencer/issues/90)

## 0.6.0 · 2026-12-21

### Added

- A UI Toolkit Inspector and a dockable **Window → Animation → Animation Sequencer** view of the same controller.
- Searchable steps, actions, named UI elements and easing functions. Drag a GameObject into the step list to animate it. Drag a timing bar to change its delay or its right edge to change duration.
- Editable Fade In, Fade Out, Slide In, Slide Out, Pop In and Pulse presets. UI Documents support opacity, translation and scale on the root or a named element.
- A [portable AI skill](.agents/skills/unity-animation-sequencer/SKILL.md) with optional Unity CLI helpers, plus [three examples](Documentation~/index.md).
- Playback interfaces for other tween libraries, `StopAndRestore()` for interruption, `TryGetIssue` for validation and `GetCycleDuration` for inspecting timing without playing.

### Changed

- The Inspector creates rows for the visible portion of the list and builds fields for the selected step. The timing view reads step durations without inspecting DOTween internals.
- Edit Mode previews use a temporary copy of the instructions and restore targets when stopped, saved or detached. UnityEvents are off by default during preview. Review listeners before enabling them in **Preferences → Animation Sequencer**.
- In Edit Mode the particle step simulates the system and children when scrubbing. Stop restores their captured particles and playback state.
- DOTween is the default adapter. A project without it can still inspect the component and register a different adapter. The package no longer changes global scripting defines.

### Fixed

- Playing backwards across a Set restores the preceding value, including after another Set or tween affected the same target. Delayed Sets in a joined group follow their scheduled times even when a frame crosses several at once.
- `SetTime` and `SetProgress` now apply Set steps during forward and backward seeks, including nested sequences. [Seeking report](https://github.com/brunomikoski/Animation-Sequencer/commit/968601ac99046b07ab6afefb8836ca381b18184d)
- Repeated playback no longer accumulates completion listeners. The optional callback belongs to the current request and runs once at its final boundary. [Callback report](https://github.com/brunomikoski/Animation-Sequencer/commit/c232c2aa879326f3ce511acb1e15084f85de4aab)
- Set Game Object Active runs even when its value matches the starting state. A preceding step may already have changed it. [Active state report](https://github.com/brunomikoski/Animation-Sequencer/commit/25e6540e3e517cb5ab29f6da072ab6ab071b7f14)
- Play Particle System follows Append, Join and its own delay without shifting the parent sequence. It occupies one timing row. [Particle timing report](https://github.com/brunomikoski/Animation-Sequencer/commit/bd9f9dcac8ee5f6e48a370591071f7a7f1ed67d2)
- Stopping a preview restores the original target even after retargeting a tween. Nested sequence cycles and missing targets are reported before playback.

## Upgrading

1. This revision raises the minimum Unity version from 2021.3 to **2022.3**. Keep your existing `AnimationSequencerController` components. Their script identity, serialized step and action types, references, custom easing curves and UnityEvents are preserved.
2. For DOTween, check that the UI module and `DOTween.Modules` assembly definition are present. The adapter recognizes `DOTWEEN`, `DOTWEEN_ENABLED` and the `com.demigiant.dotween` package. Check any project code that relied on the old setup helper writing `DOTWEEN_ENABLED` globally.
3. If you extended the old IMGUI editor, replace calls to its drawers, dropdown helpers or `DOTweenProxy` with [the current authoring and timing APIs](Documentation~/scripting.md). For custom steps, implement `GetDuration()` including the delay and restore changed values in `ResetToInitialState()`.
4. Review Edit Mode event preferences and test one prefab before saving changes across a project. Try an interrupted preview and confirm Stop restores the authored pose.

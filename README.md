# Animation Sequencer

Build an animation on a GameObject and play it directly in the Unity Inspector. Drag in targets, combine tweens, then scrub the result and adjust the timing without entering Play Mode. The **Animation Sequencer Controller** component stores the sequence in your scene or prefab.

[Install](#install) · [First animation](#animate-a-panel) · [Inspector guide](Documentation~/index.md) · [Scripting](Documentation~/scripting.md) · [What's changed](CHANGELOG.md)

**Using an AI assistant?** This repo includes a [portable skill](.agents/skills/unity-animation-sequencer/SKILL.md) for creating and tuning editable sequences. [Set it up or try a prompt](#use-with-ai).

![A checkpoint panel fades and slides into place while the Inspector shows six steps and a moving playhead](Documentation~/images/checkpoint.gif)

The panel, badge and progress bar share a start time. The bar finishes at 0.59 s, then a short wait separates the entrance from the final pulse. [Recreate the six steps](Documentation~/index.md#checkpoint-panel).

| UI Toolkit · Staggered cards | Scene objects · Chest and particles |
| --- | --- |
| ![Three UI Toolkit cards rise in sequence and the selected card grows](Documentation~/images/ui-toolkit-cards.gif) | ![A latch turns, the lid opens and a spinning gem rises with a burst of particles](Documentation~/images/chest.gif) |
| [Animate named elements](Documentation~/index.md#upgrade-cards) with opacity, translation and scale. | [Time a reveal](Documentation~/index.md#treasure-chest) with local transforms and a joined particle step. |

## Install

[Animation Sequencer 0.6.1](https://github.com/brunomikoski/Animation-Sequencer/releases/tag/v0.6.1) targets **Unity 2022.3 or later**. The examples here use **Unity 6.6 and DOTween 1.3.045**. If you're upgrading, read the [migration notes](CHANGELOG.md#upgrading).

1. Install [DOTween](https://dotween.demigiant.com/download.php) separately for the default playback backend. Open **Tools → Demigiant → DOTween Utility Panel**, run Setup, enable the UI module and generate the `DOTween.Modules` assembly definition.
2. In Unity's Package Manager, choose **Install package from Git URL** and paste the URL below.

   ```text
   https://github.com/brunomikoski/Animation-Sequencer.git#v0.6.1
   ```

3. Select a GameObject and choose **Add Component → UI → Animation Sequencer Controller**.

You can also install from [OpenUPM](https://openupm.com/packages/com.brunomikoski.animationsequencer/) or choose **Install package from disk** and select [package.json](package.json) from a local checkout.

## Animate a panel

1. Place a uGUI panel in its final pose. Add a **Canvas Group** and an **Animation Sequencer Controller**.
2. Choose **UI Presets → Fade In**, then **UI Presets → Slide In**. Select the second row and set **Flow Type → Join** to start both steps together.
3. Press **Play** in the component toolbar. Drag the scrubber, adjust an ease or drag the right edge of a timing bar. **Stop** restores the original values.
4. Set **Settings → Autoplay Mode** to **On Enable** for a reusable panel or **Nothing** for manual playback. Turn on **Unscaled Time** if the animation should run while the game is paused.

To animate a child, drag it from the Hierarchy onto the step list and choose a preset or action. For a UI Document, choose **Element Opacity**, **Element Translate** or **Element Scale** and use **Pick** to select a named element.

The UI Toolkit Inspector is the full editor. If you need to keep a sequence open while selecting other objects, use **Window → Animation → Animation Sequencer** and enable **Lock**.

To reuse a tween, right-click its row and choose **Copy**. On another controller, right-click a row and choose **Paste After**, or choose **Paste** in an empty list. Use **Paste Values (Keep Target)** to give several objects the same motion. [See all paste options](Documentation~/index.md#copy-and-paste-steps).

## Play from code

Assign the controller in the Inspector. Reference the `BrunoMikoski.AnimationSequencer` assembly if your script uses an assembly definition.

```csharp
using BrunoMikoski.AnimationSequencer;
using UnityEngine;

public sealed class PanelMotion : MonoBehaviour
{
    [SerializeField]
    private AnimationSequencerController entrance;

    public void Open() => entrance.PlayForward(resetFirst: false);
    public void Close() => entrance.PlayBackwards(completeFirst: false);
    public void ResetPanel() => entrance.StopAndRestore();
}
```

Set **Autoplay Mode** to **Nothing** and turn **Auto Kill** off for this example. That keeps the playback available for reversal after the entrance finishes. See [callbacks, custom actions and alternate backends](Documentation~/scripting.md).

## Use with AI

The [`unity-animation-sequencer` skill](.agents/skills/unity-animation-sequencer/) teaches an assistant how to choose actions, preserve existing steps, tune easing and check that Stop restores the original pose.

- **Codex** · [Download the skill ZIP](https://github.com/brunomikoski/Animation-Sequencer/releases/download/v0.6.1/unity-animation-sequencer.zip) and extract it into `<your Unity project>/.agents/skills/`. The result should be `.agents/skills/unity-animation-sequencer/SKILL.md`. You can also copy the [whole skill folder](.agents/skills/unity-animation-sequencer/) from this repository. See [Codex skill discovery](https://developers.openai.com/codex/skills/).
- **Other assistants** · Attach [SKILL.md](.agents/skills/unity-animation-sequencer/SKILL.md) or ask the assistant to read it from this checkout. It includes an Inspector workflow and optional Unity CLI helpers.

Try this with a UI panel selected in a connected editor.

> Use $unity-animation-sequencer to fade in the selected panel and slide it up 24 points. Stagger its three icons by 0.06 seconds. Keep existing events and leave every timing editable. Preview the result, stop and verify the resting pose.

The skill supplies instructions. An assistant needs access to your Unity project to edit it and a connected editor to preview it.

<details>
<summary>Earlier examples from the IMGUI Inspector</summary>

These recordings show the previous controls. See the [current Inspector guide](Documentation~/index.md) for the UI Toolkit workflow.

![Original Animation Sequencer example](https://user-images.githubusercontent.com/600419/109826506-c299cb00-7c32-11eb-8b0d-8c0e97c4b5b7.gif)
![Original sequence preview](https://user-images.githubusercontent.com/600419/128615966-ee93d57b-9cfe-4402-9f9c-ded83ef2b0e8.gif)

The original custom tween and animation curve controls are shown below. For a current extension example, see [Add a DOTween action](Documentation~/scripting.md#add-a-dotween-action).

![Adding a custom tween action in the original Inspector](https://user-images.githubusercontent.com/600419/109774425-3965a280-7bf8-11eb-9bfe-90b0be8b8617.gif)
![Editing a custom ease curve in the original Inspector](https://user-images.githubusercontent.com/600419/109780020-7af94c00-7bfe-11eb-8f0f-52480dd97ea3.gif)

</details>

## Credits and license

Inspired by Space Ape's [Creative Engineering presentation](https://youtu.be/4JoBw212Kyg).

Animation Sequencer uses the [MIT License](LICENSE). DOTween has [its own license](https://dotween.demigiant.com/license.php).

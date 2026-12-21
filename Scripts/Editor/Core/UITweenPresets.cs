using System;
using UnityEngine;
using UnityEngine.UI;
using Direction = BrunoMikoski.AnimationSequencer.DOTweenActionBase.AnimationDirection;

namespace BrunoMikoski.AnimationSequencer
{
    public static class UITweenPresets
    {
        public enum Preset
        {
            FadeIn,
            FadeOut,
            SlideIn,
            SlideOut,
            PopIn,
            Pulse
        }

        public static bool TryCreate(Preset preset, GameObject target, out DOTweenAnimationStep step)
        {
            step = new DOTweenAnimationStep { Target = target };
            if (target == null)
                return false;

            bool document = target.TryGetComponent(out UnityEngine.UIElements.UIDocument _);
            switch (preset)
            {
                case Preset.FadeIn:
                case Preset.FadeOut:
                    DOTweenActionBase fade;
                    if (document)
                        fade = new VisualElementOpacityAction();
                    else if (target.TryGetComponent(out CanvasGroup _))
                        fade = new FadeCanvasGroupDOTweenAction { Alpha = 0 };
                    else if (target.TryGetComponent(out Graphic _))
                        fade = new FadeGraphicDOTweenAction { Alpha = 0 };
                    else
                        return false;

                    step.Duration = 0.15f;
                    fade.Ease = CustomEase.InQuad;
                    if (preset == Preset.FadeIn)
                    {
                        step.Duration = 0.2f;
                        fade.Direction = Direction.From;
                        fade.Ease = CustomEase.OutQuad;
                    }

                    step.Actions = new[] { fade };
                    break;
                case Preset.SlideIn:
                case Preset.SlideOut:
                    DOTweenActionBase slide;
                    if (document)
                        slide = new VisualElementTranslateAction { Translation = new Vector2(0, 24) };
                    else if (target.transform is RectTransform)
                        slide = new AnchoredPositionMoveToPositionDOTweenActionBase { Position = Vector2.down * 24 };
                    else
                        return false;

                    slide.IsRelative = true;
                    slide.Ease = CustomEase.InCubic;
                    step.Duration = 0.18f;
                    if (preset == Preset.SlideIn)
                    {
                        step.Duration = 0.24f;
                        slide.Direction = Direction.From;
                        slide.Ease = CustomEase.OutCubic;
                    }

                    step.Actions = new[] { slide };
                    break;
                case Preset.PopIn:
                    step.Duration = 0.24f;
                    DOTweenActionBase pop;
                    if (document)
                        pop = new VisualElementScaleAction { Scale = Vector2.one * 0.86f };
                    else
                        pop = new ScaleDOTweenAction { Scale = target.transform.localScale * 0.86f };

                    pop.Direction = Direction.From;
                    pop.Ease = CustomEase.OutBack;
                    step.Actions = new[] { pop };
                    break;
                case Preset.Pulse:
                    if (document)
                        return false;

                    step.Duration = 0.28f;
                    step.Actions = new DOTweenActionBase[]
                    {
                        new PunchScaleDOTweenAction { Punch = Vector3.one * 0.08f, Vibrato = 2, Elasticity = 0.35f, Ease = CustomEase.Linear }
                    };
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(preset));
            }

            return true;
        }
    }
}

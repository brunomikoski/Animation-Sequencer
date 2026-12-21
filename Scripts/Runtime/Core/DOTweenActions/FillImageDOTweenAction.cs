using System;
#if DOTWEEN || DOTWEEN_ENABLED
using DG.Tweening;
using DG.Tweening.Core;
using DG.Tweening.Plugins.Options;
#endif
using UnityEngine;
using UnityEngine.UI;

namespace BrunoMikoski.AnimationSequencer
{
    [Serializable]
    public sealed class FillImageDOTweenAction : ComponentTweenAction<Image>
    {
        public override string DisplayName => "Fill Amount";

        [SerializeField, Range(0, 1)]
        private float fillAmount;
        public float FillAmount
        {
            get => fillAmount;
            set => fillAmount = Mathf.Clamp01(value);
        }

#if DOTWEEN || DOTWEEN_ENABLED
        private float previousFillAmount;

        protected override Tweener CreateTween(Image image, float duration)
        {
            previousFillAmount = image.fillAmount;
            TweenerCore<float, float, FloatOptions> tween = image.DOFillAmount(fillAmount, duration);
            return tween;
        }

        public override void ResetToInitialState()
        {
            if (PreviousTarget == null)
                return;

            PreviousTarget.fillAmount = previousFillAmount;
        }
#endif
    }
}

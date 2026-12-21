using System;
#if DOTWEEN || DOTWEEN_ENABLED
using DG.Tweening;
using DG.Tweening.Core;
using DG.Tweening.Plugins.Options;
#endif
using UnityEngine;

namespace BrunoMikoski.AnimationSequencer
{
    [Serializable]
    public sealed class FadeCanvasGroupDOTweenAction : ComponentTweenAction<CanvasGroup>
    {

        public override string DisplayName => "Fade Canvas Group";

        [SerializeField]
        private float alpha;
        public float Alpha
        {
            get => alpha;
            set => alpha = value;
        }

#if DOTWEEN || DOTWEEN_ENABLED
        private float previousFade;

        protected override Tweener CreateTween(CanvasGroup canvasGroup, float duration)
        {
            previousFade = canvasGroup.alpha;
            TweenerCore<float, float, FloatOptions> canvasTween = canvasGroup.DOFade(alpha, duration);
            return canvasTween;
        }

        public override void ResetToInitialState()
        {
            if (PreviousTarget == null)
                return;

            PreviousTarget.alpha = previousFade;
        }
#endif
    }
}

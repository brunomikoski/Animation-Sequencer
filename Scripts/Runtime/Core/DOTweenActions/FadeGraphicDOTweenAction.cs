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
    public sealed class FadeGraphicDOTweenAction : ComponentTweenAction<Graphic>
    {
        public override string DisplayName => "Fade Graphic";

        [SerializeField]
        private float alpha;
        public float Alpha
        {
            get => alpha;
            set => alpha = value;
        }

#if DOTWEEN || DOTWEEN_ENABLED
        private float previousAlpha;

        protected override Tweener CreateTween(Graphic targetGraphic, float duration)
        {
            previousAlpha = targetGraphic.color.a;
            TweenerCore<Color, Color, ColorOptions> graphicTween = targetGraphic.DOFade(alpha, duration);
            
            return graphicTween;
        }

        public override void ResetToInitialState()
        {
            if (PreviousTarget == null)
                return;

            Color color = PreviousTarget.color;
            color.a = previousAlpha;
            PreviousTarget.color = color;
        }
#endif
    }
}

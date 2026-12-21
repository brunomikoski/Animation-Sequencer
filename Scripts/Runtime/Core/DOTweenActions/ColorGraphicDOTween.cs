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
    public sealed class ColorGraphicDOTween : ComponentTweenAction<Graphic>
    {
        public override string DisplayName => "Color Graphic";

        [SerializeField]
        private Color color;
        public Color Color => color;

#if DOTWEEN || DOTWEEN_ENABLED
        private Color previousColor;

        protected override Tweener CreateTween(Graphic targetGraphic, float duration)
        {
            previousColor = targetGraphic.color;
            TweenerCore<Color, Color, ColorOptions> graphicTween = targetGraphic.DOColor(color, duration);

            return graphicTween;
        }
        
        public override void ResetToInitialState()
        {
            if (PreviousTarget == null)
                return;

            PreviousTarget.color = previousColor;
        }
#endif
    }
}

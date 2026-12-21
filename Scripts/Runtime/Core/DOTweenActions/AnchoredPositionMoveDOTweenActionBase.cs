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
    public abstract class AnchoredPositionMoveDOTweenActionBase : DOTweenActionBase
    {
        public override Type TargetComponentType => typeof(RectTransform);

        [SerializeField]
        private AxisConstraint axisConstraint;
        public AxisConstraint AxisConstraint
        {
            get => axisConstraint;
            set => axisConstraint = value;
        }

        protected abstract Vector2 GetPosition();

#if DOTWEEN || DOTWEEN_ENABLED
        private RectTransform rectTransform;
        private Vector2 previousAnchorPosition;

        protected override Tweener GenerateTween_Internal(GameObject target, float duration)
        {
            rectTransform = (RectTransform)target.transform;

            previousAnchorPosition = rectTransform.anchoredPosition;
            TweenerCore<Vector2, Vector2, VectorOptions> anchorPosTween = rectTransform.DOAnchorPos(GetPosition(), duration);

            anchorPosTween.SetOptions(axisConstraint);

            return anchorPosTween;
        }

        public override void ResetToInitialState()
        {
            if (rectTransform == null)
                return;

            rectTransform.anchoredPosition = previousAnchorPosition;
        }
#endif
    }
}

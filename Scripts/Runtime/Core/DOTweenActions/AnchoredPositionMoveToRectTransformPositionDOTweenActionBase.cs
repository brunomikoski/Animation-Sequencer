using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace BrunoMikoski.AnimationSequencer
{
    [Serializable]
    public sealed class AnchoredPositionMoveToRectTransformPositionDOTweenActionBase : AnchoredPositionMoveDOTweenActionBase
    {
        [FormerlySerializedAs("rectTransform")] [SerializeField]
        private RectTransform target;
        public RectTransform Target => target;

        public override string DisplayName => "Move to RectTransform Anchored Position";

        public override bool TryGetIssue(out string issue)
        {
            if (target == null)
            {
                issue = "Assign a destination transform.";
                return true;
            }

            return base.TryGetIssue(out issue);
        }

        protected override Vector2 GetPosition()
        {
            return target.anchoredPosition;
        }
    }
}

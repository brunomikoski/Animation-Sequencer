using System;
#if DOTWEEN || DOTWEEN_ENABLED
using DG.Tweening;
#endif
using UnityEngine;

namespace BrunoMikoski.AnimationSequencer
{
    [Serializable]
    public sealed class PathPositionDOTweenActionBase : PathDOTweenActionBase
    {
        [SerializeField]
        private Vector3[] positions;
        public Vector3[] Positions => positions;

        public override string DisplayName => "Move to Path Positions" ;

        public override bool TryGetIssue(out string issue)
        {
            if (positions == null || positions.Length == 0)
            {
                issue = "Add at least one waypoint.";
                return true;
            }

            if (PathType == PathType.CubicBezier && positions.Length % 3 != 0)
            {
                issue = "A cubic Bézier path needs three points per segment.";
                return true;
            }

            return base.TryGetIssue(out issue);
        }

        protected override Vector3[] GetPathPositions()
        {
            return positions;
        }
    }
}

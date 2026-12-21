using System;
#if DOTWEEN || DOTWEEN_ENABLED
using DG.Tweening;
#endif
using UnityEngine;

namespace BrunoMikoski.AnimationSequencer
{
    [Serializable]
    public sealed class PathTransformPositionsDOTweenActionBase : PathDOTweenActionBase
    {
        [SerializeField]
        private Transform[] pointPositions;
        public Transform[] PointPositions
        {
            get => pointPositions;
            set => pointPositions = value;
        }

        public override string DisplayName => "Move to Path Transform Positions";
        
        public override bool TryGetIssue(out string issue)
        {
            if (pointPositions == null || pointPositions.Length == 0)
            {
                issue = "Add at least one waypoint.";
                return true;
            }

            if (PathType == PathType.CubicBezier && pointPositions.Length % 3 != 0)
            {
                issue = "A cubic Bézier path needs three points per segment.";
                return true;
            }

            foreach (Transform point in pointPositions)
            {
                if (point != null)
                    continue;

                issue = "Assign every waypoint transform.";
                return true;
            }

            return base.TryGetIssue(out issue);
        }

        protected override Vector3[] GetPathPositions()
        {
            Vector3[] result = new Vector3[pointPositions.Length];

            for (int i = 0; i < pointPositions.Length; i++)
            {
                Transform pointTransform = pointPositions[i];

                if (isLocal)
                    result[i] = pointTransform.localPosition;
                else
                    result[i] = pointTransform.position;
            }

            return result;
        }
    }
}

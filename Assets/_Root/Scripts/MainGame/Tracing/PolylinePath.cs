using System;
using UnityEngine;

namespace _Root.Scripts.MainGame.Tracing
{
    public readonly struct PathProjection
    {
        public PathProjection
        (
            Vector2 point,
            float pathDistance,
            float distanceToPath
        )
        {
            Point = point;
            PathDistance = pathDistance;
            DistanceToPath = distanceToPath;
        }

        public Vector2 Point { get; }
        public float PathDistance { get; }
        public float DistanceToPath { get; }
    }

    public sealed class PolylinePath
    {
        private readonly Vector2[] _points;
        private readonly float[] _cumulativeLengths;

        public PolylinePath(Vector2[] points)
        {
            if (points == null)
                throw new ArgumentNullException(nameof(points));

            if (points.Length < 2)
            {
                throw new ArgumentException(
                    "Polyline requires at least two points.",
                    nameof(points));
            }

            _points = points;
            _cumulativeLengths = new float[points.Length];

            for (int i = 1; i < points.Length; i++)
            {
                float segmentLength = Vector2.Distance(points[i - 1], points[i]);
                _cumulativeLengths[i] = _cumulativeLengths[i - 1] + segmentLength;
            }

            TotalLength = _cumulativeLengths[^1];
        }

        public float TotalLength { get; }

        public Vector2 Evaluate(float pathDistance)
        {
            pathDistance = Mathf.Clamp(pathDistance, 0f, TotalLength);

            for (int i = 0; i < _points.Length - 1; i++)
            {
                float segmentStart = _cumulativeLengths[i];
                float segmentEnd = _cumulativeLengths[i + 1];
                if (pathDistance > segmentEnd)
                    continue;

                float segmentLength = segmentEnd - segmentStart;
                if (segmentLength <= Mathf.Epsilon)
                    return _points[i + 1];

                float t = (pathDistance - segmentStart) / segmentLength;

                return Vector2.Lerp(_points[i], _points[i + 1], t);
            }

            return _points[^1];
        }

        public PathProjection Project(Vector2 position, float minimumPathDistance, float maximumPathDistance)
        {
            minimumPathDistance = Mathf.Clamp(minimumPathDistance, 0f, TotalLength);

            maximumPathDistance = Mathf.Clamp(maximumPathDistance, minimumPathDistance, TotalLength);

            float bestDistanceSqr = float.PositiveInfinity;

            Vector2 bestPoint = _points[0];

            float bestPathDistance = minimumPathDistance;

            for (int i = 0; i < _points.Length - 1; i++)
            {
                float segmentStartDistance = _cumulativeLengths[i];

                float segmentEndDistance = _cumulativeLengths[i + 1];

                if (segmentEndDistance < minimumPathDistance)
                {
                    continue;
                }

                if (segmentStartDistance > maximumPathDistance)
                {
                    break;
                }

                Vector2 start = _points[i];
                Vector2 end = _points[i + 1];
                Vector2 segment = end - start;

                float segmentLength = segment.magnitude;

                if (segmentLength <= Mathf.Epsilon)
                    continue;

                float localMinimum = Mathf.Clamp01((minimumPathDistance - segmentStartDistance) / segmentLength);
                float localMaximum = Mathf.Clamp01((maximumPathDistance - segmentStartDistance) / segmentLength);
                float rawT = Vector2.Dot(position - start, segment) / segment.sqrMagnitude;
                float t = Mathf.Clamp(rawT, localMinimum, localMaximum);

                Vector2 projected = start + segment * t;
                float distanceSqr = (position - projected).sqrMagnitude;

                if (distanceSqr >= bestDistanceSqr)
                    continue;

                bestDistanceSqr = distanceSqr;
                bestPoint = projected;

                bestPathDistance = segmentStartDistance + segmentLength * t;
            }

            return new PathProjection(bestPoint, bestPathDistance, Mathf.Sqrt(bestDistanceSqr));
        }
    }
}
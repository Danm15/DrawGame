using System;
using UnityEngine;

namespace _Root.Scripts.MainGame.Tracing
{
    public static class TracingPointConverter
    {
        public static Vector2[] ToLocalLine(Vector2 normalizedStart, Vector2 normalizedEnd, Rect rect)
        {
            return new[]
            {
                ToLocalPoint(
                    normalizedStart,
                    rect),

                ToLocalPoint(
                    normalizedEnd,
                    rect)
            };
        }

        public static Vector2[] ToLocalCircle
        (
            Vector2 normalizedCenter,
            float normalizedRadius,
            float startAngleDegrees,
            float sweepAngleDegrees,
            bool clockwise,
            Rect rect,
            int segmentCount
        )
        {
            if (normalizedRadius <= 0f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(normalizedRadius),
                    normalizedRadius,
                    "Circle radius must be greater than zero.");
            }

            if (sweepAngleDegrees <= 0f || sweepAngleDegrees > 360f)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(sweepAngleDegrees),
                    sweepAngleDegrees, "Circle sweep angle must be between 0 and 360.");
            }

            segmentCount = Mathf.Max(2, segmentCount);
            Vector2 center = ToLocalPoint(normalizedCenter, rect);
            
            float radius = normalizedRadius * Mathf.Min(rect.width, rect.height);
            float direction = clockwise ? -1f : 1f;
            float signedSweep = sweepAngleDegrees * direction;

            var points = new Vector2[segmentCount + 1];

            for (int i = 0; i <= segmentCount; i++)
            {
                float progress = i / (float)segmentCount;
                float angleDegrees = startAngleDegrees + signedSweep * progress;
                float angleRadians = angleDegrees * Mathf.Deg2Rad;
                Vector2 directionVector = new(Mathf.Cos(angleRadians), Mathf.Sin(angleRadians));

                points[i] = center + directionVector * radius;
            }
            
            if (Mathf.Approximately(sweepAngleDegrees, 360f))
            {
                points[^1] = points[0];
            }

            return points;
        }
        
        private static Vector2 ToLocalPoint(Vector2 normalizedPoint, Rect rect)
        {
            return new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, normalizedPoint.x),
                Mathf.Lerp(rect.yMin, rect.yMax, normalizedPoint.y));
        }
    }
}
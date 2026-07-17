using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Root.Scripts.MainGame.Tracing
{
    public enum TracingStrokeType
    {
        Line = 0,
        Circle = 1
    }
    
    [Serializable]
    public sealed class TracingStrokeConfig
    {
        [Header("Line")]
        [field:SerializeField]
        public Vector2 NormalizedStart { get; private set; }

        [field:SerializeField]
        public Vector2 NormalizedEnd  { get; private set; }
        
        [Header("Circle / Arc")]
        [field:SerializeField]
        public Vector2 NormalizedCenter { get; private set; }

        [field:SerializeField, Min(0.001f)]
        public float NormalizedRadius { get; private set; }

        [field:SerializeField]
        public float StartAngleDegrees { get; private set; }

        [field:SerializeField, Range(1f, 360f)]
        public float SweepAngleDegrees { get; private set; }

        [field:SerializeField]
        public bool Clockwise { get; private set; }
    }

    [Serializable]
    public sealed class TracingShapeConfig
    {
        [field:SerializeField]
        public string SpriteId { get; private set; }
        
        [field:SerializeField]
        public TracingStrokeType Type { get; private set; }

        [SerializeField]
        private List<TracingStrokeConfig> _strokes = new();
        
        [Header("Trail")]
        [SerializeField, Min(1f)]
        private float _trailWidth = 60f;

        [SerializeField, Min(2)]
        private int _trailPointCount = 50;

        public IReadOnlyList<TracingStrokeConfig> Strokes => _strokes;
        public float TrailWidth => _trailWidth;
        public int TrailPointCount => _trailPointCount;
    }
}
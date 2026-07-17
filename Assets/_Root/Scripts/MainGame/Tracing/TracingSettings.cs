using UnityEngine;

namespace _Root.Scripts.MainGame.Tracing
{
    [CreateAssetMenu(fileName = "TracingSettings", menuName = "Game/Configs/Tracing Settings")]
    public sealed class TracingSettings : ScriptableObject
    {
        [Header("Input validation")]
        [SerializeField, Min(1f)]
        private float _corridorRadius = 45f;

        [SerializeField, Min(0f)]
        private float _resumeBackDistance = 100f;

        [SerializeField, Min(0f)]
        private float _startAheadTolerance = 40f;

        [SerializeField, Min(1f)]
        private float _maxForwardAdvance = 100f;

        [SerializeField, Min(0f)]
        private float _completionTolerance = 10f;
        
        [Header("Circle path")]
        [SerializeField, Range(16, 256)]
        private int _circleSegments = 64;

        [Header("Visuals")]
        [SerializeField, Min(1f)]
        private float _routeDotSpacing = 35f;

        [SerializeField, Min(0f)]
        private float _routeRevealDuration = 1f;

        [SerializeField, Range(0f, 1f)]
        private float _silhouetteAlpha = 0.15f;

        [Header("Hints")]
        [SerializeField, Min(0f)]
        private float _voiceHintDelay = 7f;

        [SerializeField, Min(0f)]
        private float _fingerHintDelay = 14f;

        public float CorridorRadius => _corridorRadius;
        public float ResumeBackDistance => _resumeBackDistance;
        public float StartAheadTolerance => _startAheadTolerance;
        public float MaxForwardAdvance => _maxForwardAdvance;
        public float CompletionTolerance => _completionTolerance;
        public float RouteDotSpacing => _routeDotSpacing;
        public float RouteRevealDuration => _routeRevealDuration;
        public float SilhouetteAlpha => _silhouetteAlpha;
        public float VoiceHintDelay => _voiceHintDelay;
        public float FingerHintDelay => _fingerHintDelay;
        public int CircleSegments => _circleSegments;
    }
}
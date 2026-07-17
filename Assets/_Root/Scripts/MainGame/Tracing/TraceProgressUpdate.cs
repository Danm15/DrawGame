using UnityEngine;

namespace _Root.Scripts.MainGame.Tracing
{
    public readonly struct TraceProgressUpdate
    {
        public TraceProgressUpdate
        (
            bool isInsideCorridor,
            bool progressChanged,
            bool completed,
            float previousProgress,
            float currentProgress,
            Vector2 routePosition
        )
        {
            IsInsideCorridor = isInsideCorridor;
            ProgressChanged = progressChanged;
            Completed = completed;
            PreviousProgress = previousProgress;
            CurrentProgress = currentProgress;
            RoutePosition = routePosition;
        }

        public bool IsInsideCorridor { get; }
        public bool ProgressChanged { get; }
        public bool Completed { get; }
        public float PreviousProgress { get; }
        public float CurrentProgress { get; }
        public Vector2 RoutePosition { get; }
    }

    public sealed class StrokeTraceProcessor
    {
        private readonly PolylinePath _path;
        private readonly TracingSettings _settings;

        private bool _pointerActive;

        public StrokeTraceProcessor(PolylinePath path, TracingSettings settings)
        {
            _path = path;
            _settings = settings;
        }

        public float Progress { get; private set; }

        public bool IsCompleted => Progress >= _path.TotalLength - _settings.CompletionTolerance;

        public bool TryBegin(Vector2 inputPosition)
        {
            float minimum = Mathf.Max(0f, Progress - _settings.ResumeBackDistance);
            float maximum = Mathf.Min(_path.TotalLength, Progress + _settings.StartAheadTolerance);

            PathProjection projection = _path.Project(inputPosition, minimum, maximum);
            _pointerActive = projection.DistanceToPath <= _settings.CorridorRadius;

            return _pointerActive;
        }

        public TraceProgressUpdate Drag(Vector2 inputPosition)
        {
            if (!_pointerActive || IsCompleted)
            {
                return CreateUnchangedUpdate(false);
            }

            float minimum = Mathf.Max(0f, Progress - _settings.ResumeBackDistance);
            float maximum = Mathf.Min(_path.TotalLength, Progress + _settings.MaxForwardAdvance);

            PathProjection projection = _path.Project(inputPosition, minimum, maximum);

            if (projection.DistanceToPath > _settings.CorridorRadius)
            {
                return CreateUnchangedUpdate(false);
            }

            float previousProgress = Progress;
            Progress = Mathf.Max(Progress, projection.PathDistance);

            bool changed = Progress > previousProgress + Mathf.Epsilon;

            if (IsCompleted)
                Progress = _path.TotalLength;

            return new TraceProgressUpdate
            (
                isInsideCorridor: true,
                progressChanged: changed,
                completed: IsCompleted,
                previousProgress: previousProgress,
                currentProgress: Progress,
                routePosition: _path.Evaluate(Progress)
            );
        }

        public void End()
        {
            _pointerActive = false;
        }

        private TraceProgressUpdate CreateUnchangedUpdate(bool insideCorridor)
        {
            return new TraceProgressUpdate
            (
                insideCorridor,
                progressChanged: false,
                completed: IsCompleted,
                previousProgress: Progress,
                currentProgress: Progress,
                routePosition: _path.Evaluate(Progress)
            );
        }
    }
}
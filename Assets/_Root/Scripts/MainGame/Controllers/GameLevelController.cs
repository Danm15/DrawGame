using System;
using System.Linq;
using System.Threading;
using _Root.Scripts.Core;
using _Root.Scripts.MainGame.Hints;
using _Root.Scripts.MainGame.Tracing;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;
using Random = UnityEngine.Random;

namespace _Root.Scripts.MainGame
{
    public sealed class GameLevelController : IInitializable, IDisposable
    {
        private readonly LevelSessionService _sessionService;
        private readonly ILevelSpriteProvider _spriteProvider;
        private readonly TracingRouteLibrary _routeLibrary;
        private readonly TracingSettings _settings;
        private readonly AudioService _audioService;
        private readonly SceneNavigationService _sceneNavigationService;
        private readonly GameLevelView _view;
        private readonly TraceInputView _inputView;
        private readonly IdleHintController _idleHints;

        private readonly CancellationTokenSource _disposeCancellation = new();

        private StrokeTraceProcessor _traceProcessor;
        private PolylinePath _activePath;
        private TracingShapeConfig _shapeConfig;
        private LevelModel _currentLevel;

        private int _strokeIndex;

        private bool _spritesAcquired;
        private bool _subscribed;
        private bool _levelTransitioning;
        private bool _disposed;

        public GameLevelController
        (
            LevelSessionService sessionService,
            ILevelSpriteProvider spriteProvider,
            TracingRouteLibrary routeLibrary,
            TracingSettings settings,
            AudioService audioService,
            SceneNavigationService sceneNavigationService,
            GameLevelView view,
            TraceInputView inputView,
            IdleHintController idleHints
        )
        {
            _sessionService = sessionService;
            _spriteProvider = spriteProvider;
            _routeLibrary = routeLibrary;
            _settings = settings;
            _audioService = audioService;
            _sceneNavigationService = sceneNavigationService;
            _view = view;
            _inputView = inputView;
            _idleHints = idleHints;
        }

        public void Initialize()
        {
            Subscribe();

            InitializeAsync(_disposeCancellation.Token).Forget();
            _view.HomeClicked += GoHome;
        }

        private void GoHome()
        {
            _sceneNavigationService.OpenMenuAsync();
        }

        private async UniTask InitializeAsync(CancellationToken cancellationToken)
        {
            try
            {
                if (!_sessionService.HasActiveSession)
                {
                    throw new InvalidOperationException(
                        "Cannot initialize Game scene because " +
                        "LevelSessionService has no active session.");
                }

                string[] spriteIds = _sessionService.Levels
                    .Select(level => level.SpriteId)
                    .Where(spriteId =>
                        !string.IsNullOrWhiteSpace(spriteId))
                    .Distinct(StringComparer.Ordinal)
                    .ToArray();

                await _spriteProvider.AcquireAsync(spriteIds, cancellationToken);
                
                _spritesAcquired = true;

                cancellationToken.ThrowIfCancellationRequested();
                
                Canvas.ForceUpdateCanvases();
                await StartCurrentLevelAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                ReleaseSprites();
            }
            catch (Exception exception)
            {
                ReleaseSprites();
                Debug.LogException(exception);
            }
        }

        private void Subscribe()
        {
            if (_subscribed)
                return;
            
            _inputView.PointerDown += HandlePointerDown;
            _inputView.PointerDragged += HandlePointerDragged;
            _inputView.PointerUp += HandlePointerUp;
            _inputView.ActivityDetected += HandleActivityDetected;

            _subscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_subscribed)
                return;
            
            _inputView.PointerDown -= HandlePointerDown;
            _inputView.PointerDragged -= HandlePointerDragged;
            _inputView.PointerUp -= HandlePointerUp;
            _inputView.ActivityDetected -= HandleActivityDetected;

            _subscribed = false;
        }

        private async UniTask StartCurrentLevelAsync(
            CancellationToken cancellationToken)
        {
            _levelTransitioning = true;

            try
            {
                _strokeIndex = 0;
                _traceProcessor = null;
                _activePath = null;

                _currentLevel = _sessionService.CurrentLevel;

                Sprite sprite = _spriteProvider.GetLoaded(_currentLevel.SpriteId);
                _shapeConfig = _routeLibrary.Get(_currentLevel.SpriteId);

                ValidateShapeConfig(_currentLevel, _shapeConfig);

                _idleHints.Stop();
                _view.ClearLevel();

                _view.ShowSilhouette(sprite, _settings.SilhouetteAlpha);
                _view.SetupDrawSettings(_shapeConfig);
                
                await _audioService.PlayCategoryAsync(_currentLevel.CategoryId, cancellationToken);

                cancellationToken.ThrowIfCancellationRequested();

                await StartStrokeAsync(cancellationToken);
            }
            finally
            {
                _levelTransitioning = false;
            }
        }
        
        private Vector2[] BuildStrokePoints(TracingStrokeType type, TracingStrokeConfig stroke)
        {
            Rect tracingRect = _view.TracingRect.rect;

            switch (type)
            {
                case TracingStrokeType.Line:
                    return TracingPointConverter.ToLocalLine(
                        stroke.NormalizedStart,
                        stroke.NormalizedEnd,
                        tracingRect);

                case TracingStrokeType.Circle:
                    return TracingPointConverter.ToLocalCircle(
                        stroke.NormalizedCenter,
                        stroke.NormalizedRadius,
                        stroke.StartAngleDegrees,
                        stroke.SweepAngleDegrees,
                        stroke.Clockwise,
                        tracingRect,
                        _settings.CircleSegments);

                default:
                    throw new ArgumentOutOfRangeException(nameof(type), type, "Unsupported tracing stroke type.");
            }
        }
        
        private async UniTask StartStrokeAsync(CancellationToken cancellationToken)
        {
            if (_shapeConfig == null)
            {
                throw new InvalidOperationException(
                    "Tracing shape configuration is not assigned.");
            }

            if (_strokeIndex < 0 || _strokeIndex >= _shapeConfig.Strokes.Count)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(_strokeIndex),
                    _strokeIndex,
                    "Stroke index is outside the configured range.");
            }

            TracingStrokeConfig stroke = _shapeConfig.Strokes[_strokeIndex];

            if (stroke == null)
            {
                throw new InvalidOperationException(
                    $"Stroke {_strokeIndex} is null.");
            }

            Vector2[] points = BuildStrokePoints(_shapeConfig.Type, stroke);

            _activePath = new PolylinePath(points);

            _traceProcessor = new StrokeTraceProcessor(_activePath, _settings);
            LevelModel level = _sessionService.CurrentLevel;

            _view.PrepareStroke(_activePath, level.Color);

            await _view.RevealRouteAsync(_activePath, cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            Vector2 startPosition = _activePath.Evaluate(0f);

            _view.ShowMascot(startPosition);

            _idleHints.Start(level.CategoryId, _activePath, currentProgress: 0f);
        }

        private void HandlePointerDown(Vector2 position)
        {
            if (_traceProcessor == null || _levelTransitioning)
                return;

            bool tracingStarted = _traceProcessor.TryBegin(position);

            if (!tracingStarted)
                return;

            Vector2 currentPosition = _activePath.Evaluate(_traceProcessor.Progress);

            _view.SetMascotPosition(currentPosition);
        }

        private void HandlePointerDragged(Vector2 position)
        {
            if (_traceProcessor == null || _activePath == null || _levelTransitioning)
            {
                return;
            }

            TraceProgressUpdate update = _traceProcessor.Drag(position);

            if (!update.ProgressChanged)
            {
                return;
            }

            LevelModel level = _sessionService.CurrentLevel;

            _view.AddTrailSegment(_activePath, update.PreviousProgress,
                update.CurrentProgress, level.Color);

            _view.SetMascotPosition(update.RoutePosition);
            _idleHints.UpdateProgress(update.CurrentProgress);

            if (!update.Completed)
                return;
            
            CompleteStrokeAsync(_disposeCancellation.Token).Forget(HandleAsyncException);
        }

        private void HandlePointerUp()
        {
            _traceProcessor?.End();
        }

        private void HandleActivityDetected()
        {
            _idleHints.RegisterActivity();
        }

        private async UniTask CompleteStrokeAsync(CancellationToken cancellationToken)
        {
            if (_levelTransitioning)
            {
                return;
            }

            _levelTransitioning = true;

            try
            {
                _traceProcessor?.End();

                _idleHints.Stop();
                _view.CompleteCurrentStroke();

                _strokeIndex++;

                if (_strokeIndex < _shapeConfig.Strokes.Count)
                {
                    await StartStrokeAsync(cancellationToken);
                    return;
                }

                await CompleteLevelAsync(cancellationToken);
            }
            finally
            {
                _levelTransitioning = false;
            }
        }

        private async UniTask CompleteLevelAsync(CancellationToken cancellationToken)
        {
            _traceProcessor = null;
            _activePath = null;

            int randomSoundIndex = Random.Range(0, 3);
            
            SoundId randomSoundId = randomSoundIndex switch
            {
                0 => SoundId.AwesomeSound,
                1 => SoundId.ExcellentSound,
                _ => SoundId.ThatsGoodSound
            };
            
            await _audioService.PlayAsync(randomSoundId, cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            _sessionService.MoveNextCircular();

            await StartCurrentLevelAsync(cancellationToken);
        }

        private static void ValidateShapeConfig(LevelModel level, TracingShapeConfig shapeConfig)
        {
            if (shapeConfig == null)
            {
                throw new InvalidOperationException(
                    $"Tracing configuration for level " +
                    $"'{level.Id}' is null.");
            }

            if (shapeConfig.Strokes == null || shapeConfig.Strokes.Count == 0)
            {
                throw new InvalidOperationException(
                    $"Tracing configuration for SpriteId " +
                    $"'{level.SpriteId}' does not contain strokes.");
            }

            for (int i = 0; i < shapeConfig.Strokes.Count; i++)
            {
                TracingStrokeConfig stroke = shapeConfig.Strokes[i];

                if (stroke == null)
                {
                    throw new InvalidOperationException(
                        $"Stroke {i} for SpriteId " +
                        $"'{level.SpriteId}' is null.");
                }

                if (shapeConfig.Type != TracingStrokeType.Circle && Vector2.Distance(stroke.NormalizedStart, stroke.NormalizedEnd) <= Mathf.Epsilon)
                {
                    throw new InvalidOperationException(
                        $"Stroke {i} for SpriteId " +
                        $"'{level.SpriteId}' has identical " +
                        "start and end coordinates.");
                }
            }
        }

        private static void HandleAsyncException(Exception exception)
        {
            if (exception is OperationCanceledException)
            {
                return;
            }

            Debug.LogException(exception);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            _disposeCancellation.Cancel();

            Unsubscribe();

            _traceProcessor?.End();
            _traceProcessor = null;
            _activePath = null;
            
            _idleHints.Stop();

            ReleaseSprites();

            _disposeCancellation.Dispose();
            
            _view.HomeClicked -= GoHome;
        }

        private void ReleaseSprites()
        {
            if (!_spritesAcquired)
            {
                return;
            }

            _spriteProvider.Release();
            _spritesAcquired = false;
        }
    }
}
using System;
using System.Threading;
using _Root.Scripts.LevelMenu;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;

namespace _Root.Scripts.Core
{
    public sealed class SceneNavigationService : IInitializable, IDisposable
    {
        private readonly SceneNavigationConfig _config;
        private readonly LevelSessionService _sessionService;
        private readonly SignalBus _signalBus;

        private readonly CancellationTokenSource _disposeCancellation = new();

        private bool _disposed;

        public SceneNavigationService
        (
            SceneNavigationConfig config,
            LevelSessionService sessionService,
            SignalBus signalBus
        )
        {
            _config = config;
            _sessionService = sessionService;
            _signalBus = signalBus;
        }

        public bool IsTransitioning { get; private set; }

        public void Initialize()
        {
            _signalBus.Subscribe<LevelSelectedSignal>(HandleLevelSelected);
        }

        private void HandleLevelSelected(LevelSelectedSignal signal)
        {
            OpenLevelAsync(signal.Category, signal.Level, _disposeCancellation.Token)
                .Forget(HandleTransitionException);
        }

        public async UniTask OpenLevelAsync(LevelCategoryModel category, LevelModel selectedLevel, CancellationToken cancellationToken = default)
        {
            if (category == null)
            {
                throw new ArgumentNullException(nameof(category));
            }

            if (selectedLevel == null)
            {
                throw new ArgumentNullException(nameof(selectedLevel));
            }

            if (IsTransitioning)
            {
                return;
            }

            _sessionService.Start(category.Levels, selectedLevel);
            try
            {
                await LoadSceneAsync(_config.LevelSceneName, cancellationToken);
            }
            catch
            {
                _sessionService.Clear();
                throw;
            }
        }

        public async UniTask OpenMenuAsync(CancellationToken cancellationToken = default)
        {
            if (IsTransitioning)
            {
                return;
            }

            await LoadSceneAsync(_config.MenuSceneName, cancellationToken);

            _sessionService.Clear();
        }

        private async UniTask LoadSceneAsync(string sceneName, CancellationToken cancellationToken)
        {
            ThrowIfDisposed();

            if (string.IsNullOrWhiteSpace(sceneName))
            {
                throw new InvalidOperationException("Scene name cannot be empty.");
            }

            Scene activeScene = SceneManager.GetActiveScene();

            if (string.Equals(activeScene.name, sceneName, StringComparison.Ordinal))
            {
                return;
            }

            IsTransitioning = true;

            using CancellationTokenSource linkedCancellation = 
                CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _disposeCancellation.Token);

            try
            {
                AsyncOperation operation =
                    SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);

                if (operation == null)
                {
                    throw new InvalidOperationException(
                        $"Unity could not start loading scene '{sceneName}'.");
                }

                await operation.ToUniTask(cancellationToken: linkedCancellation.Token);
            }
            finally
            {
                IsTransitioning = false;
            }
        }

        private static void HandleTransitionException(Exception exception)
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

            _signalBus.Unsubscribe<LevelSelectedSignal>(HandleLevelSelected);

            _disposeCancellation.Cancel();
            _disposeCancellation.Dispose();
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(SceneNavigationService));
            }
        }
    }
}
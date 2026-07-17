using System;
using System.Threading;
using _Root.Scripts.MainGame.Tracing;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Root.Scripts.MainGame.Hints
{
    public sealed class FingerHintView : MonoBehaviour
    {
        [Header("References")]
        [SerializeField]
        private RectTransform _fingerRect;

        [SerializeField]
        private CanvasGroup _canvasGroup;

        [Header("Animation")]
        [SerializeField, Min(1f)]
        private float _moveSpeed = 180f;

        [SerializeField, Min(0f)]
        private float _restartDelay = 0.4f;

        [SerializeField, Min(0f)]
        private float _fadeDuration = 0.2f;

        private PolylinePath _path;

        private CancellationTokenSource _animationCancellation;

        private float _startProgress;
        private bool _destroyed;
        

        public void SetPath(PolylinePath path, float startProgress = 0f)
        {
            _path = path ?? throw new ArgumentNullException(nameof(path));

            SetStartProgress(startProgress);
        }

        public void SetStartProgress(float progress)
        {
            if (_path == null)
            {
                _startProgress = Mathf.Max(0f, progress);
                return;
            }

            _startProgress = Mathf.Clamp(progress, 0f, _path.TotalLength);

            if (_fingerRect != null)
            {
                _fingerRect.anchoredPosition = _path.Evaluate(_startProgress);
            }
        }

        public void ShowLoop()
        {
            if (_destroyed)
            {
                return;
            }

            if (_path == null)
            {
                throw new InvalidOperationException("FingerHintView path has not been assigned.");
            }

            StopAnimation();

            _animationCancellation = new CancellationTokenSource();

            PlayLoopAsync(_animationCancellation.Token).Forget(HandleAnimationException);
        }

        public void Hide()
        {
            StopAnimation();
            HideImmediately();
        }

        private async UniTask PlayLoopAsync(CancellationToken cancellationToken)
        {
            ShowImmediately();
            await FadeAsync(targetAlpha: 1f, _fadeDuration, cancellationToken);

            while (!cancellationToken.IsCancellationRequested)
            {
                float startDistance = Mathf.Clamp(_startProgress, 0f, _path.TotalLength);

                _fingerRect.anchoredPosition = _path.Evaluate(startDistance);

                await MoveAlongPathAsync(startDistance, cancellationToken);

                await FadeAsync(targetAlpha: 0f, _fadeDuration, cancellationToken);

                if (_restartDelay > 0f)
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(_restartDelay), 
                        ignoreTimeScale: true, cancellationToken: cancellationToken);
                }

                _fingerRect.anchoredPosition = _path.Evaluate(startDistance);

                await FadeAsync(targetAlpha: 1f, _fadeDuration, cancellationToken);
            }
        }

        private async UniTask MoveAlongPathAsync(float startDistance, CancellationToken cancellationToken)
        {
            float currentDistance = startDistance;

            while (currentDistance < _path.TotalLength)
            {
                cancellationToken.ThrowIfCancellationRequested();
                
                float delta = _moveSpeed * Time.unscaledDeltaTime;
                currentDistance = Mathf.Min(currentDistance + delta, _path.TotalLength);
                _fingerRect.anchoredPosition = _path.Evaluate(currentDistance);

                await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);
            }
        }

        private async UniTask FadeAsync(float targetAlpha, float duration, CancellationToken cancellationToken)
        {
            if (_canvasGroup == null)
            {
                return;
            }

            if (duration <= 0f)
            {
                _canvasGroup.alpha = targetAlpha;
                return;
            }

            float startAlpha = _canvasGroup.alpha;
            float elapsed = 0f;

            while (elapsed < duration)
            {
                cancellationToken.ThrowIfCancellationRequested();

                elapsed += Time.unscaledDeltaTime;
                float normalizedTime = Mathf.Clamp01(elapsed / duration);
                _canvasGroup.alpha = Mathf.Lerp(startAlpha, targetAlpha, normalizedTime);

                await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);
            }

            _canvasGroup.alpha = targetAlpha;
        }

        private void HideImmediately()
        {
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 0f;
                _canvasGroup.blocksRaycasts = false;
                _canvasGroup.interactable = false;
            }

            if (_fingerRect != null)
            {
                _fingerRect.gameObject.SetActive(false);
            }
        }

        private void ShowImmediately()
        {
            if (_fingerRect != null)
            {
                _fingerRect.gameObject.SetActive(true);
            }

            if (_canvasGroup != null)
            {
                _canvasGroup.blocksRaycasts = false;
                _canvasGroup.interactable = false;
            }
        }

        private void StopAnimation()
        {
            if (_animationCancellation == null)
            {
                return;
            }

            _animationCancellation.Cancel();
            _animationCancellation.Dispose();
            _animationCancellation = null;
        }

        private static void HandleAnimationException(Exception exception)
        {
            if (exception is OperationCanceledException)
            {
                return;
            }

            Debug.LogException(exception);
        }

        private void OnDestroy()
        {
            _destroyed = true;
            StopAnimation();
        }
    }
}
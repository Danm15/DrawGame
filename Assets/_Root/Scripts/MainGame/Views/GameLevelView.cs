using System;
using System.Collections.Generic;
using System.Threading;
using _Root.Scripts.MainGame.Tracing;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace _Root.Scripts.MainGame
{
    public sealed class GameLevelView : MonoBehaviour, IInitializable, IDisposable
    {
        [Header("Main tracing area")]
        [SerializeField]
        private RectTransform _tracingRect;

        [SerializeField]
        private Image _silhouetteImage;

        [Header("Containers")]
        [SerializeField]
        private RectTransform _trailContainer;

        [SerializeField]
        private RectTransform _routeContainer;

        [SerializeField]
        private Image _starImage;
        
        [SerializeField]
        private TracingDotView _dotViewPrefab;

        [SerializeField, Min(1f)]
        private float _trailStampSpacing = 8f;

        [Header("Mascot")]
        [SerializeField]
        private RectTransform _mascotRect;

        [Header("Navigation")]
        [SerializeField]
        private Button _homeButton;

        private readonly List<TracingDotView> _activeRouteDots = new();
        private readonly List<TracingDotView> _activeTrailDots = new();

        private readonly Stack<TracingDotView> _routeDotPool = new();
        private readonly Stack<TracingDotView> _trailDotPool = new();

        private readonly List<Image> _revealSequence = new();

        private TracingSettings _settings;
        private TracingShapeConfig _tracingShapeConfig;

        private PolylinePath _currentPath;
        private Color _currentStrokeColor;

        private int _nextTrailPointIndex;

        public RectTransform TracingRect => _tracingRect;

        public event Action HomeClicked;

        [Inject]
        private void Construct(TracingSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }
        
        public void Initialize()
        {
            ValidateReferences();
            HideSilhouette();
            HideMascot();
            HideStar();
            
            _homeButton.onClick.AddListener(HandleHomeClicked);
        }

        #region Level

        public void ShowSilhouette(Sprite sprite, float alpha)
        {
            if (sprite == null)
            {
                throw new ArgumentNullException(nameof(sprite));
            }

            _silhouetteImage.sprite = sprite;
            _silhouetteImage.preserveAspect = true;
            _silhouetteImage.enabled = true;
            _silhouetteImage.gameObject.SetActive(true);

            Color color = _silhouetteImage.color;
            color.a = Mathf.Clamp01(alpha);
            _silhouetteImage.color = color;
        }

        public void SetupDrawSettings(TracingShapeConfig tracingShapeConfig)
        {
            _tracingShapeConfig = tracingShapeConfig ?? throw new ArgumentNullException(nameof(tracingShapeConfig));
        }

        public void ClearLevel()
        {
            ClearCurrentRoute();
            ClearTrail();

            _currentPath = null;
            _nextTrailPointIndex = 0;

            HideMascot();
            HideStar();
            HideSilhouette();
        }

        private void HideSilhouette()
        {
            _silhouetteImage.sprite = null;
            _silhouetteImage.enabled = false;
        }

        #endregion

        #region Stroke

        public void PrepareStroke(PolylinePath path, Color color)
        {
            _currentPath = path ?? throw new ArgumentNullException(nameof(path));

            _currentStrokeColor = color;
            _nextTrailPointIndex = 0;

            ClearCurrentRoute();
            HideMascot();
            HideStar();
        }

        public async UniTask RevealRouteAsync(PolylinePath path, CancellationToken cancellationToken)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            ClearCurrentRoute();
            BuildRoute(path);

            if (_revealSequence.Count == 0)
                return;

            using CancellationTokenSource linkedCancellation =
                CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, this.GetCancellationTokenOnDestroy());

            CancellationToken linkedToken = linkedCancellation.Token;

            try
            {
                float totalDuration = Mathf.Max(0f, _settings.RouteRevealDuration);

                float elementDuration = _revealSequence.Count > 0
                        ? totalDuration / _revealSequence.Count : 0f;

                foreach (Image image in _revealSequence)
                {
                    linkedToken.ThrowIfCancellationRequested();

                    await FadeImageAsync(image, targetAlpha: 1f, elementDuration, linkedToken);
                }
            }
            catch (OperationCanceledException)
            {
                ClearCurrentRoute();
                throw;
            }
        }

        public void CompleteCurrentStroke()
        {
            if (_currentPath != null)
            {
                AddFinalTrailStamp();
            }

            ClearCurrentRoute();
            HideMascot();

            _currentPath = null;
            _nextTrailPointIndex = 0;
        }

        #endregion

        #region Route

        private void BuildRoute(PolylinePath path)
        {
            float desiredSpacing = Mathf.Max(1f, _settings.RouteDotSpacing);
            
            int segmentCount = Mathf.Max(1, Mathf.CeilToInt(path.TotalLength / desiredSpacing));

            for (int i = 0; i < segmentCount; i++)
            {
                float normalizedDistance = i / (float)segmentCount;
                float pathDistance = path.TotalLength * normalizedDistance;

                TracingDotView dot = RentRouteDot();
                dot.RectTransform.anchoredPosition = path.Evaluate(pathDistance);

                SetImageAlpha(dot.Image, 0f);

                _activeRouteDots.Add(dot);
                _revealSequence.Add(dot.Image);
            }
            
            Vector2 lastPointPosition = path.Evaluate(path.TotalLength);

            _starImage.rectTransform.anchoredPosition = lastPointPosition;
            _starImage.gameObject.SetActive(true);

            SetImageAlpha(_starImage, 0f);
            _revealSequence.Add(_starImage);
        }

        private TracingDotView RentRouteDot()
        {
            TracingDotView dot;

            if (_routeDotPool.Count > 0)
            {
                dot = _routeDotPool.Pop();
            }
            else
            {
                dot = Instantiate(_dotViewPrefab, _routeContainer);
            }

            dot.RectTransform.SetParent(_routeContainer, worldPositionStays: false);

            dot.RectTransform.localScale = Vector3.one;
            dot.RectTransform.localRotation = Quaternion.identity;
            dot.gameObject.SetActive(true);

            return dot;
        }

        private void ReturnRouteDot(TracingDotView dot)
        {
            if (dot == null)
            {
                return;
            }

            dot.gameObject.SetActive(false);
            _routeDotPool.Push(dot);
        }

        private void ClearCurrentRoute()
        {
            foreach (TracingDotView dot in _activeRouteDots)
            {
                ReturnRouteDot(dot);
            }

            _activeRouteDots.Clear();
            _revealSequence.Clear();

            HideStar();
        }

        private void HideStar()
        {
            if (_starImage == null)
            {
                return;
            }

            SetImageAlpha(
                _starImage,
                0f);

            _starImage.gameObject.SetActive(false);
        }

        #endregion

        #region Mascot

        public void ShowMascot(Vector2 localPosition)
        {
            _mascotRect.anchoredPosition = localPosition;
            _mascotRect.gameObject.SetActive(true);
        }

        public void SetMascotPosition(
            Vector2 localPosition)
        {
            if (!_mascotRect.gameObject.activeSelf)
            {
                _mascotRect.gameObject.SetActive(true);
            }

            _mascotRect.anchoredPosition = localPosition;
        }

        private void HideMascot()
        {
            if (_mascotRect != null)
            {
                _mascotRect.gameObject.SetActive(false);
            }
        }

        #endregion

        #region Trail

        public void AddTrailSegment(PolylinePath path, float fromDistance, float toDistance, Color color)
        {
            if (path == null)
            {
                throw new ArgumentNullException(nameof(path));
            }

            if (toDistance <= fromDistance)
            {
                return;
            }

            int pointCount = Mathf.Max(2, _tracingShapeConfig.TrailPointCount);
            float spacing = path.TotalLength / (pointCount - 1);
            float clampedEndDistance = Mathf.Clamp(toDistance, 0f, path.TotalLength);

            while (_nextTrailPointIndex < pointCount)
            {
                float pointDistance = _nextTrailPointIndex * spacing;

                if (pointDistance > clampedEndDistance)
                {
                    break;
                }

                AddTrailStamp(path.Evaluate(pointDistance), color);

                _nextTrailPointIndex++;
            }
        }

        private void AddFinalTrailStamp()
        {
            if (_currentPath == null)
            {
                return;
            }

            int pointCount = Mathf.Max(2, _tracingShapeConfig.TrailPointCount);

            float spacing = _currentPath.TotalLength / (pointCount - 1);

            while (_nextTrailPointIndex < pointCount)
            {
                float pointDistance = Mathf.Min(_nextTrailPointIndex * spacing, _currentPath.TotalLength);

                AddTrailStamp(_currentPath.Evaluate(pointDistance), _currentStrokeColor);
                _nextTrailPointIndex++;
            }
        }

        private void AddTrailStamp(Vector2 localPosition, Color color)
        {
            TracingDotView stamp = RentTrailDot();

            stamp.RectTransform.anchoredPosition = localPosition;
            stamp.RectTransform.sizeDelta = new Vector2(_tracingShapeConfig.TrailWidth, _tracingShapeConfig.TrailWidth);

            color.a = 1f;
            stamp.Image.color = color;

            _activeTrailDots.Add(stamp);
        }

        private TracingDotView RentTrailDot()
        {
            TracingDotView stamp;

            if (_trailDotPool.Count > 0)
            {
                stamp = _trailDotPool.Pop();
            }
            else
            {
                stamp = Instantiate(_dotViewPrefab, _trailContainer);
            }

            stamp.RectTransform.SetParent(_trailContainer, worldPositionStays: false);

            stamp.RectTransform.localScale = Vector3.one;
            stamp.RectTransform.localRotation = Quaternion.identity;
            stamp.gameObject.SetActive(true);

            return stamp;
        }

        private void ReturnTrailDot(TracingDotView stamp)
        {
            if (stamp == null)
            {
                return;
            }

            stamp.gameObject.SetActive(false);
            _trailDotPool.Push(stamp);
        }

        private void ClearTrail()
        {
            foreach (TracingDotView stamp in _activeTrailDots)
            {
                ReturnTrailDot(stamp);
            }

            _activeTrailDots.Clear();
            _nextTrailPointIndex = 0;
        }

        #endregion

        #region Animation

        private async UniTask FadeImageAsync(Image image, float targetAlpha, float duration, CancellationToken cancellationToken)
        {
            if (image == null)
            {
                return;
            }

            if (duration <= 0f)
            {
                SetImageAlpha(image, targetAlpha);
                return;
            }

            float startAlpha = image.color.a;

            float elapsed = 0f;

            while (elapsed < duration)
            {
                cancellationToken.ThrowIfCancellationRequested();

                elapsed += Time.unscaledDeltaTime;

                float normalizedTime = Mathf.Clamp01(elapsed / duration);
                float alpha = Mathf.Lerp(startAlpha, targetAlpha, normalizedTime);

                SetImageAlpha(image, alpha);
                await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);
            }

            SetImageAlpha(image, targetAlpha);
        }

        private void SetImageAlpha(Image image, float alpha)
        {
            Color color = image.color;
            color.a = Mathf.Clamp01(alpha);
            image.color = color;
        }

        #endregion

        #region Home

        private void HandleHomeClicked()
        {
            HomeClicked?.Invoke();
        }

        #endregion

        #region Validation

        private void ValidateReferences()
        {
            if (_tracingRect == null)
            {
                throw new InvalidOperationException(
                    "Tracing Rect is not assigned " +
                    "in GameLevelView.");
            }

            if (_silhouetteImage == null)
            {
                throw new InvalidOperationException(
                    "Silhouette Image is not assigned " +
                    "in GameLevelView.");
            }

            if (_trailContainer == null)
            {
                throw new InvalidOperationException(
                    "Trail Container is not assigned " +
                    "in GameLevelView.");
            }

            if (_routeContainer == null)
            {
                throw new InvalidOperationException(
                    "Route Container is not assigned " +
                    "in GameLevelView.");
            }

            if (_dotViewPrefab == null)
            {
                throw new InvalidOperationException(
                    "Dot Prefab is not assigned " +
                    "in GameLevelView.");
            }

            if (_starImage == null)
            {
                throw new InvalidOperationException(
                    "Star Image is not assigned " +
                    "in GameLevelView.");
            }

            if (_mascotRect == null)
            {
                throw new InvalidOperationException(
                    "Mascot Rect is not assigned " +
                    "in GameLevelView.");
            }

            if (_homeButton == null)
            {
                throw new InvalidOperationException(
                    "Home Button is not assigned " +
                    "in GameLevelView.");
            }
        }

        #endregion

        public void Dispose()
        {
            if (_homeButton != null)
            {
                _homeButton.onClick.RemoveListener(HandleHomeClicked);
            }

            HomeClicked = null;
        }
    }
}
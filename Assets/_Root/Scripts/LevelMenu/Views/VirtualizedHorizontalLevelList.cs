using System;
using System.Collections.Generic;
using _Root.Scripts.Core;
using UnityEngine;

namespace _Root.Scripts.LevelMenu
{
    public sealed class VirtualizedHorizontalLevelList : MonoBehaviour, IDisposable
    {
        [Header("References")]
        [SerializeField]
        private NestedHorizontalScrollRect _scrollRect;

        [SerializeField]
        private RectTransform _viewport;

        [SerializeField]
        private RectTransform _content;
        
        [SerializeField]
        private GameObject _panelContainer;

        [Header("Layout")]
        [SerializeField, Min(0f)]
        private float _leftPadding = 32f;

        [SerializeField, Min(0f)]
        private float _rightPadding = 32f;

        [SerializeField, Min(0f)]
        private float _verticalPadding = 16f;

        [SerializeField, Min(0f)]
        private float _spacing = 24f;

        [Tooltip("Bottle width divided by bottle height.")]
        [SerializeField, Min(0.1f)]
        private float _itemAspectRatio = 0.65f;

        [SerializeField, Min(0)]
        private int _overscanItems = 1;

        private readonly Dictionary<int, LevelPanelView>
            _activeViews = new();

        private readonly List<int> _indicesToRelease = new();

        private IReadOnlyList<LevelModel> _levels;
        private ILevelPanelPoolService _poolService;
        private IReadOnlyDictionary<string, Sprite> _loadedSprites;
        private Action<LevelModel> _clickCallback;

        private float _itemWidth;
        private float _itemHeight;
        private float _itemStep;
        private float _contentWidth;

        private bool _initialized;
        private bool _verticallyVisible;
        private bool _dirty;

        public void Initialize
        (
            IReadOnlyList<LevelModel> levels,
            ILevelPanelPoolService poolService,
            IReadOnlyDictionary<string, Sprite> loadedSprites,
            Action<LevelModel> clickCallback
        )
        {
            _levels = levels ??
                throw new ArgumentNullException(nameof(levels));

            _poolService = poolService ??
                throw new ArgumentNullException(nameof(poolService));

            _loadedSprites = loadedSprites ??
                throw new ArgumentNullException(nameof(loadedSprites));                

            _clickCallback = clickCallback;

            ConfigureContentRect();

            _scrollRect.onValueChanged.AddListener(HandleScrollChanged);

            _initialized = true;
            _dirty = true;
        }
        

        public void SetVerticalVisibility(bool isVisible)
        {
            if (_verticallyVisible == isVisible)
            {
                return;
            }

            _verticallyVisible = isVisible;
            _panelContainer.SetActive(isVisible);

            if (!_verticallyVisible)
            {
                ReleaseAll();
                return;
            }

            _dirty = true;
        }

        public void ScrollToIndex(int index, bool center = true)
        {
            if (!_initialized || _levels.Count == 0)
            {
                return;
            }

            index = Mathf.Clamp(index, 0, _levels.Count - 1);

            RecalculateLayout();

            float itemStart = _leftPadding + index * _itemStep;

            float targetScroll;

            if (center)
            {
                float itemCenter = itemStart + _itemWidth * 0.5f;

                targetScroll = itemCenter - _viewport.rect.width * 0.5f;
            }
            else
            {
                targetScroll = itemStart;
            }

            float maxScroll = Mathf.Max(0f, _contentWidth - _viewport.rect.width);

            targetScroll = Mathf.Clamp(targetScroll, 0f, maxScroll);

            _scrollRect.StopMovement();

            Vector2 position = _content.anchoredPosition;
            position.x = -targetScroll;
            position.y = 0f;

            _content.anchoredPosition = position;
            _dirty = true;
        }

        private void LateUpdate()
        {
            if (!_dirty || !_initialized)
            {
                return;
            }

            _dirty = false;

            RecalculateLayout();

            if (_verticallyVisible)
            {
                RefreshVisibleItems();
            }
            else
            {
                ReleaseAll();
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_initialized)
            {
                _dirty = true;
            }
        }

        private void ConfigureContentRect()
        {
            _content.anchorMin = new Vector2(0f, 0.5f);
            _content.anchorMax = new Vector2(0f, 0.5f);
            _content.pivot = new Vector2(0f, 0.5f);

            Vector2 position = _content.anchoredPosition;
            position.y = 0f;
            _content.anchoredPosition = position;
        }

        private void RecalculateLayout()
        {
            float viewportHeight = Mathf.Max(1f, _viewport.rect.height);

            _itemHeight = Mathf.Max(1f, viewportHeight - _verticalPadding * 2f);

            _itemWidth = _itemHeight * _itemAspectRatio;

            _itemStep = _itemWidth + _spacing;

            int itemCount = _levels.Count;

            float itemsWidth = itemCount > 0
                ? itemCount * _itemWidth +
                  Mathf.Max(0, itemCount - 1) * _spacing : 0f;

            _contentWidth = _leftPadding + itemsWidth + _rightPadding;

            _content.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, _contentWidth);

            _content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, viewportHeight);

            ClampContentPosition();
        }

        private void ClampContentPosition()
        {
            float maxScroll = Mathf.Max(0f, _contentWidth - _viewport.rect.width);

            Vector2 position = _content.anchoredPosition;

            float scrollPosition = Mathf.Clamp(-position.x, 0f, maxScroll);

            position.x = -scrollPosition;
            position.y = 0f;

            _content.anchoredPosition = position;
        }

        private void RefreshVisibleItems()
        {
            if (_levels.Count == 0)
            {
                ReleaseAll();
                return;
            }

            float scrollX = Mathf.Max(0f, -_content.anchoredPosition.x);

            float viewportWidth = _viewport.rect.width;

            int firstVisibleIndex = Mathf.FloorToInt((scrollX - _leftPadding) / _itemStep);

            int lastVisibleIndex = Mathf.CeilToInt((scrollX + viewportWidth - _leftPadding) / _itemStep);

            firstVisibleIndex -= _overscanItems;
            lastVisibleIndex += _overscanItems;

            firstVisibleIndex = Mathf.Clamp(firstVisibleIndex, 0, _levels.Count - 1);

            lastVisibleIndex = Mathf.Clamp(lastVisibleIndex, 0, _levels.Count - 1);

            ReleaseOutsideRange(firstVisibleIndex, lastVisibleIndex);

            for (int index = firstVisibleIndex; index <= lastVisibleIndex; index++)
            {
                if (!_activeViews.TryGetValue(index, out LevelPanelView view))
                {
                    view = CreateView(index);
                    _activeViews.Add(index, view);
                }

                PositionView(index, view);
            }
        }

        private LevelPanelView CreateView(int index)
        {
            LevelModel level = _levels[index];

            LevelPanelView view = _poolService.Rent(_content);

            if (!_loadedSprites.TryGetValue(level.SpriteId, out Sprite sprite))
            {
                throw new InvalidOperationException($"Sprite '{level.SpriteId}' is not loaded.");
            }

            view.Bind(level, sprite, _clickCallback);

            return view;
        }

        private void PositionView(int index, LevelPanelView view)
        {
            RectTransform rect = view.RectTransform;

            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);

            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, _itemWidth);

            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, _itemHeight);

            float x = _leftPadding + index * _itemStep;

            rect.anchoredPosition = new Vector2(x, 0f);
        }

        private void ReleaseOutsideRange(int firstIndex, int lastIndex)
        {
            _indicesToRelease.Clear();

            foreach (KeyValuePair<int, LevelPanelView> pair in _activeViews)
            {
                if (pair.Key < firstIndex || pair.Key > lastIndex)
                {
                    _indicesToRelease.Add(pair.Key);
                }
            }

            foreach (int index in _indicesToRelease)
            {
                LevelPanelView view = _activeViews[index];

                _activeViews.Remove(index);
                _poolService.Return(view);
            }

            _indicesToRelease.Clear();
        }

        private void ReleaseAll()
        {
            if (_poolService == null)
            {
                _activeViews.Clear();
                return;
            }

            foreach (LevelPanelView view in _activeViews.Values)
            {
                _poolService.Return(view);
            }

            _activeViews.Clear();
        }

        private void HandleScrollChanged(Vector2 position)
        {
            _dirty = true;
        }

        public void Dispose()
        {
            if (_scrollRect != null)
            {
                _scrollRect.onValueChanged.RemoveListener(HandleScrollChanged);
            }

            ReleaseAll();

            _levels = null;
            _clickCallback = null;
            _initialized = false;
        }
    }
}
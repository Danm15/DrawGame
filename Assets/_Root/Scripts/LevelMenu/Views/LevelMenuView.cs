using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace _Root.Scripts.LevelMenu
{
    public sealed class LevelMenuView : MonoBehaviour
    {
        [Header("Vertical scroll")]
        [SerializeField]
        private ScrollRect _verticalScroll;

        [SerializeField]
        private RectTransform _verticalViewport;

        [SerializeField]
        private RectTransform _categoryContent;

        [SerializeField]
        private VerticalLayoutGroup _verticalLayout;

        [Header("Responsive layout")]
        [SerializeField]
        private float _tabletAspectThreshold = 1.6f;

        [SerializeField]
        private float _visibleRowsOnPhone = 2.2f;

        [SerializeField]
        private float _visibleRowsOnTablet = 3f;

        [SerializeField]
        private float _minimumRowHeight = 180f;

        [SerializeField]
        private float _maximumRowHeight = 420f;

        [Header("Virtualization")]
        [SerializeField, Min(0f)]
        private float _verticalOverscan = 40f;

        private readonly List<CategoryRowView> _rows = new();

        private Coroutine _refreshCoroutine;

        public ScrollRect VerticalScroll => _verticalScroll;

        public RectTransform CategoryContent => _categoryContent;

        private void OnEnable()
        {
            _verticalScroll.onValueChanged.AddListener(HandleVerticalScrollChanged);

            RequestLayoutRefresh();
        }

        private void OnDisable()
        {
            _verticalScroll.onValueChanged.RemoveListener(HandleVerticalScrollChanged);

            foreach (CategoryRowView row in _rows)
            {
                row.SetVerticalVisibility(false);
            }
        }

        public void AddCategory(CategoryRowView row)
        {
            row.transform.SetParent(_categoryContent, false);

            row.transform.SetAsLastSibling();

            _rows.Add(row);
            RequestLayoutRefresh();
        }

        public void RequestLayoutRefresh()
        {
            if (!isActiveAndEnabled)
            {
                return;
            }

            if (_refreshCoroutine != null)
            {
                return;
            }

            _refreshCoroutine = StartCoroutine(RefreshNextFrame());
        }

        public bool TryGetCategory(string categoryId, out CategoryRowView result)
        {
            foreach (CategoryRowView row in _rows)
            {
                if (row.CategoryId == categoryId)
                {
                    result = row;
                    return true;
                }
            }

            result = null;
            return false;
        }

        private IEnumerator RefreshNextFrame()
        {
            yield return null;

            Canvas.ForceUpdateCanvases();
            

            LayoutRebuilder.ForceRebuildLayoutImmediate(
                _categoryContent);

            Canvas.ForceUpdateCanvases();

            RefreshCategoryVisibility();

            _refreshCoroutine = null;
        }
        

        private void RefreshCategoryVisibility()
        {
            Rect viewportRect =
                _verticalViewport.rect;

            float minimumY =
                viewportRect.yMin - _verticalOverscan;

            float maximumY =
                viewportRect.yMax + _verticalOverscan;

            foreach (CategoryRowView row in _rows)
            {
                Bounds rowBounds =
                    RectTransformUtility
                        .CalculateRelativeRectTransformBounds(
                            _verticalViewport,
                            row.RectTransform);

                bool visible = rowBounds.max.y >= minimumY && rowBounds.min.y <= maximumY;

                row.SetVerticalVisibility(visible);
            }
        }

        private void HandleVerticalScrollChanged(
            Vector2 normalizedPosition)
        {
            RefreshCategoryVisibility();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (isActiveAndEnabled)
            {
                RequestLayoutRefresh();
            }
        }
    }
}
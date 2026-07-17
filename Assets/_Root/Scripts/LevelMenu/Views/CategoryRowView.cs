using System;
using System.Collections.Generic;
using _Root.Scripts.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace _Root.Scripts.LevelMenu
{
    public sealed class CategoryRowView : MonoBehaviour, IDisposable
    {
        [SerializeField]
        private RectTransform _rectTransform;

        [SerializeField]
        private TMP_Text _title;

        [SerializeField]
        private NestedHorizontalScrollRect _horizontalScroll;

        [SerializeField]
        private VirtualizedHorizontalLevelList _levelList;

        private ILevelPanelPoolService _poolService;

        public RectTransform RectTransform => _rectTransform;

        public string CategoryId { get; private set; }

        public NestedHorizontalScrollRect HorizontalScroll => _horizontalScroll;

        [Inject]
        private void Construct(ILevelPanelPoolService poolService)
        {
            _poolService = poolService;
        }

        public void Initialize
        (
            LevelCategoryModel category,
            IReadOnlyDictionary<string, Sprite> loadedSprites,
            ScrollRect parentVerticalScroll,
            Action<LevelModel> levelClickCallback
        )
        {
            CategoryId = category.Id;
            _title.text = category.Title;

            _horizontalScroll.SetParentVerticalScroll(parentVerticalScroll);

            _levelList.Initialize(category.Levels, _poolService, loadedSprites, levelClickCallback);
        }
        
        public void SetVerticalVisibility(bool isVisible)
        {
            _levelList.SetVerticalVisibility(isVisible);
        }

        public void ScrollToLevelIndex(int index)
        {
            _levelList.ScrollToIndex(index);
        }

        public void Dispose()
        {
            _levelList.Dispose();
        }

        public sealed class Factory : PlaceholderFactory<CategoryRowView> { }
    }
}
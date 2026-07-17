using System;
using _Root.Scripts.Core;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace _Root.Scripts.LevelMenu
{
    public sealed class LevelPanelView : MonoBehaviour
    {
        [SerializeField]
        private RectTransform _rectTransform;

        [SerializeField]
        private Image _levelIcon;

        [SerializeField]
        private Button _button;

        private LevelModel _model;
        private Action<LevelModel> _clickCallback;

        public RectTransform RectTransform => _rectTransform;
        
        [Inject]
        private void Construct()
        {
            if (_rectTransform == null)
            {
                _rectTransform = (RectTransform)transform;
            }

            _button.onClick.AddListener(HandleClick);
        }

        public void Bind(LevelModel model, Sprite icon, Action<LevelModel> clickCallback)
        {
            _model = model;
            _clickCallback = clickCallback;

            _levelIcon.color = model.Color;
            _levelIcon.sprite = icon;
            _levelIcon.enabled = icon != null;
            
            _button.interactable = true;
        }

        public void ResetView()
        {
            _model = null;
            _clickCallback = null;

            _levelIcon.sprite = null;
            _levelIcon.enabled = false;
            
            _levelIcon.color = Color.white;
            _button.interactable = false;
        }

        private void HandleClick()
        {
            if (_model != null)
            {
                _clickCallback?.Invoke(_model);
            }
        }

        private void OnDestroy()
        {
            if (_button != null)
            {
                _button.onClick.RemoveListener(HandleClick);
            }
        }

        public sealed class Pool : MonoMemoryPool<LevelPanelView>
        {
            protected override void OnDespawned(LevelPanelView item)
            {
                item.ResetView();
                base.OnDespawned(item);
            }
        }
    }
}
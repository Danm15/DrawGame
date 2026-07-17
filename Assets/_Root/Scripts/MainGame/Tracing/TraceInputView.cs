using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace _Root.Scripts.MainGame.Tracing
{
    public sealed class TraceInputView : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField]
        private RectTransform _tracingArea;

        [SerializeField]
        private Canvas _canvas;

        public event Action<Vector2> PointerDown;
        public event Action<Vector2> PointerDragged;
        public event Action PointerUp;
        public event Action ActivityDetected;

        public void OnPointerDown(PointerEventData eventData)
        {
            ActivityDetected?.Invoke();

            if (TryGetLocalPosition(eventData, out Vector2 position))
                PointerDown?.Invoke(position);
        }

        public void OnDrag(PointerEventData eventData)
        {
            ActivityDetected?.Invoke();

            if (TryGetLocalPosition(eventData, out Vector2 position))
                PointerDragged?.Invoke(position);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ActivityDetected?.Invoke();
            PointerUp?.Invoke();
        }

        private bool TryGetLocalPosition(PointerEventData eventData, out Vector2 localPosition)
        {
            Camera camera = null;

            if (_canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            {
                camera = _canvas.worldCamera;
            }

            return RectTransformUtility.ScreenPointToLocalPointInRectangle(_tracingArea, eventData.position,
                camera, out localPosition);
        }
    }
}
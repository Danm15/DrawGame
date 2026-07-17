using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace _Root.Scripts.LevelMenu
{
    public sealed class NestedHorizontalScrollRect : ScrollRect
    {
        private ScrollRect _parentVerticalScroll;
        private bool _routeToParent;

        public void SetParentVerticalScroll(ScrollRect parentVerticalScroll)
        {
            _parentVerticalScroll = parentVerticalScroll;
        }

        public override void OnInitializePotentialDrag(PointerEventData eventData)
        {
            base.OnInitializePotentialDrag(eventData);

            _parentVerticalScroll?.OnInitializePotentialDrag(eventData);
        }

        public override void OnBeginDrag(PointerEventData eventData)
        {
            Vector2 dragDelta = eventData.position - eventData.pressPosition;

            _routeToParent = Mathf.Abs(dragDelta.y) > Mathf.Abs(dragDelta.x);

            if (_routeToParent)
            {
                _parentVerticalScroll?.OnBeginDrag(eventData);
            }
            else
            {
                base.OnBeginDrag(eventData);
            }
        }

        public override void OnDrag(PointerEventData eventData)
        {
            if (_routeToParent)
            {
                _parentVerticalScroll?.OnDrag(eventData);
            }
            else
            {
                base.OnDrag(eventData);
            }
        }

        public override void OnEndDrag(PointerEventData eventData)
        {
            if (_routeToParent)
            {
                _parentVerticalScroll?.OnEndDrag(eventData);
            }
            else
            {
                base.OnEndDrag(eventData);
            }

            _routeToParent = false;
        }

        public override void OnScroll(PointerEventData eventData)
        {
            bool verticalInput = Mathf.Abs(eventData.scrollDelta.y) >= Mathf.Abs(eventData.scrollDelta.x);

            if (verticalInput && _parentVerticalScroll != null)
            {
                _parentVerticalScroll.OnScroll(eventData);
                return;
            }

            base.OnScroll(eventData);
        }
    }
}
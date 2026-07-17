using System;
using UnityEngine;

namespace _Root.Scripts.LevelMenu
{
    public interface ILevelPanelPoolService
    {
        LevelPanelView Rent(RectTransform parent);

        void Return(LevelPanelView view);
    }

    public sealed class LevelPanelPoolService : ILevelPanelPoolService
    {
        private readonly LevelPanelView.Pool _pool;

        public LevelPanelPoolService(LevelPanelView.Pool pool)
        {
            _pool = pool;
        }

        public LevelPanelView Rent(RectTransform parent)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            LevelPanelView view = _pool.Spawn();

            RectTransform rectTransform = view.RectTransform;

            rectTransform.SetParent(parent, false);
            rectTransform.localScale = Vector3.one;
            rectTransform.localRotation = Quaternion.identity;
            rectTransform.SetAsLastSibling();

            return view;
        }

        public void Return(LevelPanelView view)
        {
            if (view == null)
            {
                return;
            }

            _pool.Despawn(view);
        }
    }
}
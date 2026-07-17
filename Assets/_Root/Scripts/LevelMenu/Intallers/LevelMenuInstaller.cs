using _Root.Scripts.Core;
using UnityEngine;
using Zenject;

namespace _Root.Scripts.LevelMenu
{
    public sealed class LevelMenuInstaller : MonoInstaller
    {
        [Header("Scene")]
        [SerializeField]
        private LevelMenuView _levelMenuView;

        [Header("Prefabs")]
        [SerializeField]
        private CategoryRowView _categoryRowPrefab;

        [SerializeField]
        private LevelPanelView _levelPanelPrefab;

        [Header("Configuration")]
        [SerializeField]
        private TextAsset _levelMenuJson;

        [Header("Pool")]
        [SerializeField, Min(1)]
        private int _initialBottlePoolSize = 12;

        public override void InstallBindings()
        {
            BindConfiguration();
            BindModel();
            BindViews();
            BindPool();
            BindController();
        }

        private void BindConfiguration()
        {
            Container
                .BindInstance(_levelMenuJson)
                .WithId(LevelMenuDiIds.ConfigJson);

            Container
                .Bind<ILevelConfigProvider>()
                .To<JsonLeveConfigProvider>()
                .AsSingle();
        }

        private void BindModel()
        {
            Container
                .Bind<LevelMenuModel>()
                .AsSingle();
        }

        private void BindViews()
        {
            Container
                .BindInstance(_levelMenuView)
                .AsSingle();

            Container
                .BindFactory<CategoryRowView, CategoryRowView.Factory>()
                .FromComponentInNewPrefab(_categoryRowPrefab);
        }

        private void BindPool()
        {
            Container
                .BindMemoryPool<LevelPanelView, LevelPanelView.Pool>()
                .WithInitialSize(_initialBottlePoolSize)
                .ExpandByOneAtATime()
                .FromComponentInNewPrefab(_levelPanelPrefab)
                .UnderTransformGroup("LevelPanelsPool");

            Container
                .Bind<ILevelPanelPoolService>()
                .To<LevelPanelPoolService>()
                .AsSingle();
        }

        private void BindController()
        {
            Container
                .BindInterfacesTo<LevelMenuController>()
                .AsSingle()
                .NonLazy();
        }
    }
}
using _Root.Scripts.MainGame.Hints;
using _Root.Scripts.MainGame.Tracing;
using UnityEngine;
using Zenject;

namespace _Root.Scripts.MainGame
{
    public sealed class GameSceneInstaller : MonoInstaller
    {
        [Header("Views")]
        [SerializeField]
        private GameLevelView _gameLevelView;

        [SerializeField]
        private TraceInputView _traceInputView;

        [SerializeField]
        private FingerHintView _fingerHintView;

        [Header("Configs")]
        [SerializeField]
        private TracingRouteLibrary _routeLibrary;

        [SerializeField]
        private TracingSettings _tracingSettings;

        public override void InstallBindings()
        {
            BindViews();
            BindConfigs();
            BindControllers();
        }

        private void BindViews()
        {
            Container
                .BindInterfacesAndSelfTo<GameLevelView>()
                .FromInstance(_gameLevelView)
                .AsSingle();

            Container
                .Bind<TraceInputView>()
                .FromInstance(_traceInputView)
                .AsSingle();

            Container
                .Bind<FingerHintView>()
                .FromInstance(_fingerHintView)
                .AsSingle();
        }

        private void BindConfigs()
        {
            Container
                .Bind<TracingRouteLibrary>()
                .FromInstance(_routeLibrary)
                .AsSingle();

            Container
                .Bind<TracingSettings>()
                .FromInstance(_tracingSettings)
                .AsSingle();
        }

        private void BindControllers()
        {
            Container
                .BindInterfacesAndSelfTo<IdleHintController>()
                .AsSingle();

            Container
                .BindInterfacesAndSelfTo<GameLevelController>()
                .AsSingle();
        }
    }
}
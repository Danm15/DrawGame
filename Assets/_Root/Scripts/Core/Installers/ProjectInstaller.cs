using _Root.Scripts.LevelMenu;
using UnityEngine;
using Zenject;

namespace _Root.Scripts.Core
{
    public sealed class ProjectInstaller : MonoInstaller
    {
        [SerializeField]
        private SceneNavigationConfig _sceneNavigationConfig;
        
        [SerializeField]
        private AudioConfig _audioConfig;

        [SerializeField]
        private GlobalAudioPlayer _audioPlayer;

        public override void InstallBindings()
        {
            BindApplicationSettings();
            InstallSignalBus();

            BindAudio();
            BindSelectedLevel();
            BindSpriteProvider();
            BindNavigation();
        }

        private void InstallSignalBus()
        {
            SignalBusInstaller.Install(Container);

            Container.DeclareSignal<LevelSelectedSignal>();
        }
        
        private void BindApplicationSettings()
        {
            Container
                .BindInterfacesAndSelfTo<ApplicationSettingsController>()
                .AsSingle();
        }

        private void BindAudio()
        {
            Container
                .Bind<AudioConfig>()
                .FromInstance(_audioConfig)
                .AsSingle();

            Container
                .Bind<GlobalAudioPlayer>()
                .FromInstance(_audioPlayer)
                .AsSingle();

            Container
                .BindInterfacesAndSelfTo<AudioService>()
                .AsSingle();
        }

        private void BindSelectedLevel()
        {
            Container
                .BindInterfacesAndSelfTo<LevelSessionService>()
                .AsSingle();
        }

        private void BindSpriteProvider()
        {
            Container
                .BindInterfacesAndSelfTo<AddressableLevelSpriteProvider>()
                .AsSingle();
        }

        private void BindNavigation()
        {
            Container
                .Bind<SceneNavigationConfig>()
                .FromInstance(_sceneNavigationConfig)
                .AsSingle();
            
            Container
                .BindInterfacesAndSelfTo<SceneNavigationService>()
                .AsSingle();
        }
    }
}
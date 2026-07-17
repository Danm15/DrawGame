using UnityEngine;
using Zenject;

namespace _Root.Scripts.Core
{
    public sealed class ApplicationSettingsController : IInitializable
    {
        private const int TargetFrameRate = 60;

        public void Initialize()
        {
            ConfigureOrientation();
            ConfigureFrameRate();
        }

        private static void ConfigureOrientation()
        {
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;

            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;

            Screen.orientation = ScreenOrientation.AutoRotation;
        }

        private static void ConfigureFrameRate()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFrameRate;
        }
    }
}
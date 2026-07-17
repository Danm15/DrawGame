using System;
using UnityEngine;
using Zenject;

namespace _Root.Scripts.Core
{
    public static class LevelMenuDiIds
    {
        public const string ConfigJson = "LevelMenuConfigJson";
    }

    public interface ILevelConfigProvider
    {
        LevelMenuConfigDto Load();
    }

    public sealed class JsonLeveConfigProvider : ILevelConfigProvider
    {
        private readonly TextAsset _configAsset;

        public JsonLeveConfigProvider([Inject(Id = LevelMenuDiIds.ConfigJson)] TextAsset configAsset)
        {
            _configAsset = configAsset;
        }

        public LevelMenuConfigDto Load()
        {
            if (_configAsset == null)
            {
                throw new InvalidOperationException(
                    "Level menu JSON asset is not assigned.");
            }

            if (string.IsNullOrWhiteSpace(_configAsset.text))
            {
                throw new InvalidOperationException(
                    "Level menu JSON is empty.");
            }

            LevelMenuConfigDto config = JsonUtility.FromJson<LevelMenuConfigDto>(_configAsset.text);

            if (config == null || config.categories == null)
            {
                throw new InvalidOperationException(
                    "Cannot deserialize level menu JSON.");
            }

            return config;
        }
    }
}
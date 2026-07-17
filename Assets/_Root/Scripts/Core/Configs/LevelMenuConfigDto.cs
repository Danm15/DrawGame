using System;

namespace _Root.Scripts.Core
{
    [Serializable]
    public sealed class LevelMenuConfigDto
    {
        public LevelCategoryDto[] categories;
    }

    [Serializable]
    public sealed class LevelCategoryDto
    {
        public string id;
        public string title;
        public LevelConfigDto[] levels;
    }

    [Serializable]
    public sealed class LevelConfigDto
    {
        public string id;
        public int number;
        public string spriteId;
        public string color;
    }
}
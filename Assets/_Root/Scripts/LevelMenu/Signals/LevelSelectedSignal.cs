using _Root.Scripts.Core;

namespace _Root.Scripts.LevelMenu
{
    public readonly struct LevelSelectedSignal
    {
        public LevelSelectedSignal(LevelCategoryModel category, LevelModel level)
        {
            Category = category;
            Level = level;
        }

        public LevelCategoryModel Category { get; }

        public LevelModel Level { get; }
    }
}
using System.Collections.Generic;
using UnityEngine;

namespace _Root.Scripts.Core
{
    public sealed class LevelModel
    {
        public LevelModel
        (
            string id,
            string categoryId,
            int number,
            string spriteId,
            Color color
        )
        {
            Id = id;
            CategoryId = categoryId;
            Number = number;
            SpriteId = spriteId;
            Color = color;
        }

        public string Id { get; }

        public string CategoryId { get; }

        public int Number { get; }

        public string SpriteId { get; }

        public Color Color { get; }
    }

    public sealed class LevelCategoryModel
    {
        public LevelCategoryModel
        (
            string id,
            string title,
            IReadOnlyList<LevelModel> levels
        )
        {
            Id = id;
            Title = title;
            Levels = levels;
        }

        public string Id { get; }

        public string Title { get; }

        public IReadOnlyList<LevelModel> Levels { get; }
    }
}
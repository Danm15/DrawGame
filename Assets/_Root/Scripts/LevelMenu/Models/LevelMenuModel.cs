using System;
using System.Collections.Generic;
using _Root.Scripts.Core;
using UnityEngine;

namespace _Root.Scripts.LevelMenu
{
    public sealed class LevelMenuModel
    {
        private readonly ILevelConfigProvider _configProvider;

        private readonly List<LevelCategoryModel> _categories = new();
        private readonly Dictionary<string, LevelModel> _levelsById = new();

        private bool _isLoaded;

        public LevelMenuModel(ILevelConfigProvider configProvider)
        {
            _configProvider = configProvider;
        }

        public IReadOnlyList<LevelCategoryModel> Categories => _categories;

        public LevelModel SelectedLevel { get; private set; }

        public event Action<LevelModel> LevelSelected;

        public void Load()
        {
            if (_isLoaded)
            {
                return;
            }

            LevelMenuConfigDto config = _configProvider.Load();

            HashSet<string> categoryIds = new();
            HashSet<string> levelIds = new();

            foreach (LevelCategoryDto categoryDto in config.categories)
            {
                ValidateCategory(categoryDto, categoryIds);

                List<LevelModel> levels = new();

                if (categoryDto.levels != null)
                {
                    for (int i = 0; i < categoryDto.levels.Length; i++)
                    {
                        LevelConfigDto levelDto = categoryDto.levels[i];

                        LevelModel level = CreateLevel(categoryDto.id, levelDto, i, levelIds);

                        levels.Add(level);
                        _levelsById.Add(level.Id, level);
                    }
                }

                _categories.Add(new LevelCategoryModel(categoryDto.id, categoryDto.title, levels));
            }

            _isLoaded = true;
        }

        public void SelectLevel(LevelModel level)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            SelectedLevel = level;
            LevelSelected?.Invoke(level);
        }

        public bool TryGetLevel(string levelId, out LevelModel level)
        {
            return _levelsById.TryGetValue(levelId, out level);
        }

        private static LevelModel CreateLevel(string categoryId, LevelConfigDto dto, int index,
            ISet<string> levelIds)
        {
            if (dto == null)
            {
                throw new InvalidOperationException(
                    $"Null level in category '{categoryId}'.");
            }

            if (string.IsNullOrWhiteSpace(dto.id))
            {
                throw new InvalidOperationException(
                    $"Level ID is empty in category '{categoryId}'.");
            }

            if (!levelIds.Add(dto.id))
            {
                throw new InvalidOperationException(
                    $"Duplicate level ID: '{dto.id}'.");
            }

            if (string.IsNullOrWhiteSpace(dto.spriteId))
            {
                throw new InvalidOperationException(
                    $"Sprite is empty for level '{dto.id}'.");
            }

            if (!ColorUtility.TryParseHtmlString(dto.color, out Color color))
            {
                throw new InvalidOperationException(
                    $"Invalid color '{dto.color}' " +
                    $"for level '{dto.id}'.");
            }

            int number = dto.number > 0 ? dto.number : index + 1;

            return new LevelModel(dto.id, categoryId, number, dto.spriteId, color);
        }

        private static void ValidateCategory(LevelCategoryDto dto, ISet<string> categoryIds)
        {
            if (dto == null)
            {
                throw new InvalidOperationException(
                    "Null category in level menu JSON.");
            }

            if (string.IsNullOrWhiteSpace(dto.id))
            {
                throw new InvalidOperationException(
                    "Category ID is empty.");
            }

            if (!categoryIds.Add(dto.id))
            {
                throw new InvalidOperationException(
                    $"Duplicate category ID: '{dto.id}'.");
            }

            if (string.IsNullOrWhiteSpace(dto.title))
            {
                throw new InvalidOperationException(
                    $"Title is empty for category '{dto.id}'.");
            }
        }
    }
}
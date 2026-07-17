using System;
using System.Collections.Generic;
using Zenject;

namespace _Root.Scripts.Core
{
    public sealed class LevelSessionService : IInitializable, IDisposable
    {
        private IReadOnlyList<LevelModel> _levels;
        private int _currentIndex = -1;

        public bool HasActiveSession =>
            _levels != null &&
            _levels.Count > 0 &&
            _currentIndex >= 0;

        public IReadOnlyList<LevelModel> Levels =>
            _levels ??
            throw new InvalidOperationException(
                "Level session has not been started.");

        public LevelModel CurrentLevel
        {
            get
            {
                EnsureSessionStarted();
                return _levels[_currentIndex];
            }
        }

        public int CurrentIndex
        {
            get
            {
                EnsureSessionStarted();
                return _currentIndex;
            }
        }

        public void Initialize()
        {
            Clear();
        }

        public void Start(
            IReadOnlyList<LevelModel> categoryLevels,
            LevelModel selectedLevel)
        {
            if (categoryLevels == null)
            {
                throw new ArgumentNullException(
                    nameof(categoryLevels));
            }

            if (selectedLevel == null)
            {
                throw new ArgumentNullException(
                    nameof(selectedLevel));
            }

            if (categoryLevels.Count == 0)
            {
                throw new ArgumentException(
                    "Category must contain at least one level.",
                    nameof(categoryLevels));
            }

            int selectedIndex = FindLevelIndex(
                categoryLevels,
                selectedLevel.Id);

            if (selectedIndex < 0)
            {
                throw new InvalidOperationException(
                    $"Selected level '{selectedLevel.Id}' " +
                    "does not belong to the provided category.");
            }

            _levels = categoryLevels;
            _currentIndex = selectedIndex;
        }

        public LevelModel MoveNextCircular()
        {
            EnsureSessionStarted();

            _currentIndex =
                (_currentIndex + 1) % _levels.Count;

            return CurrentLevel;
        }

        public void Clear()
        {
            _levels = null;
            _currentIndex = -1;
        }

        public void Dispose()
        {
            Clear();
        }

        private void EnsureSessionStarted()
        {
            if (!HasActiveSession)
            {
                throw new InvalidOperationException(
                    "Level session has not been started.");
            }
        }

        private static int FindLevelIndex(
            IReadOnlyList<LevelModel> levels,
            string levelId)
        {
            for (int i = 0; i < levels.Count; i++)
            {
                if (string.Equals(
                        levels[i].Id,
                        levelId,
                        StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
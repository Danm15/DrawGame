using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using _Root.Scripts.Core;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Zenject;

namespace _Root.Scripts.LevelMenu
{
    public sealed class LevelMenuController : IInitializable, IDisposable
    {
        private readonly LevelMenuModel _model;
        private readonly LevelMenuView _view;
        private readonly CategoryRowView.Factory _rowFactory;
        private readonly ILevelSpriteProvider _spriteProvider;
        private readonly SignalBus _signalBus;

        private readonly Dictionary<string, Sprite> _loadedSprites = new(StringComparer.Ordinal);

        private readonly List<CategoryRowView> _createdRows = new();

        private readonly CancellationTokenSource _disposeCancellation = new();

        private bool _spritesAcquired;
        private bool _disposed;

        public LevelMenuController
        (
            LevelMenuModel model,
            LevelMenuView view,
            CategoryRowView.Factory rowFactory,
            ILevelSpriteProvider spriteProvider,
            SignalBus signalBus
        )
        {
            _model = model;
            _view = view;
            _rowFactory = rowFactory;
            _spriteProvider = spriteProvider;
            _signalBus = signalBus;
        }

        public void Initialize()
        {
            InitializeAsync(_disposeCancellation.Token).Forget();
        }

        private async UniTask InitializeAsync(CancellationToken cancellationToken)
        {
            try
            {
                _model.Load();

                string[] spriteIds = _model.Categories
                    .SelectMany(category => category.Levels)
                    .Select(level => level.SpriteId)
                    .Where(spriteId => !string.IsNullOrWhiteSpace(spriteId))
                    .Distinct(StringComparer.Ordinal)
                    .ToArray();

                await _spriteProvider.AcquireAsync(spriteIds, cancellationToken);
                
                _spritesAcquired = true;

                cancellationToken.ThrowIfCancellationRequested();

                CacheLoadedSprites(spriteIds);

                cancellationToken.ThrowIfCancellationRequested();

                BuildMenu();
            }
            catch (OperationCanceledException)
            {
                CleanupCreatedMenu();
                ReleaseSprites();
            }
            catch (Exception exception)
            {
                CleanupCreatedMenu();
                ReleaseSprites();

                Debug.LogException(exception);
            }
        }

        private void CacheLoadedSprites(IEnumerable<string> spriteIds)
        {
            foreach (string spriteId in spriteIds)
            {
                Sprite sprite = _spriteProvider.GetLoaded(spriteId);

                _loadedSprites.Add(spriteId, sprite);
            }
        }

        private void BuildMenu()
        {
            foreach (LevelCategoryModel category in _model.Categories)
            {
                CategoryRowView row = _rowFactory.Create();
                
                _createdRows.Add(row);

                _view.AddCategory(row);

                row.Initialize(category, _loadedSprites, _view.VerticalScroll, HandleLevelClicked);
            }

            _view.RequestLayoutRefresh();
            
            _model.LevelSelected += HandleModelLevelSelected;
        }

        private void HandleLevelClicked(LevelModel level)
        {
            _model.SelectLevel(level);
        }

        private void HandleModelLevelSelected(LevelModel level)
        {
            LevelCategoryModel category = _model.Categories.FirstOrDefault
                (item => string.Equals(item.Id, level.CategoryId, StringComparison.Ordinal));

            if (category == null)
            {
                throw new InvalidOperationException
                    ($"Category '{level.CategoryId}' for level '{level.Id}' was not found.");
            }

            _signalBus.Fire(new LevelSelectedSignal(category, level));
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            
            _disposed = true;

            _disposeCancellation.Cancel();

            CleanupCreatedMenu();
            ReleaseSprites();

            _disposeCancellation.Dispose();
        }

        private void CleanupCreatedMenu()
        {
            foreach (CategoryRowView row in _createdRows)
            {
                row.Dispose();
            }

            _createdRows.Clear();
            
            _model.LevelSelected -= HandleModelLevelSelected;
        }

        private void ReleaseSprites()
        {
            _loadedSprites.Clear();

            if (!_spritesAcquired)
                return;

            _spriteProvider.Release();
            _spritesAcquired = false;
        }
    }
}
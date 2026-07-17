using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.U2D;

namespace _Root.Scripts.Core
{
    public sealed class AddressableLevelSpriteProvider : ILevelSpriteProvider, IDisposable
    {
        private const string AtlasAddress = "level_sprites_atlas";

        private readonly Dictionary<string, Sprite> _sprites = new(StringComparer.Ordinal);

        private AsyncOperationHandle<SpriteAtlas> _atlasHandle;

        private bool _hasAtlasHandle;
        private int _referenceCount;
        private bool _disposed;

        public async UniTask AcquireAsync(IEnumerable<string> spriteIds, CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();

            if (spriteIds == null)
            {
                throw new ArgumentNullException(nameof(spriteIds));
            }

            _referenceCount++;

            try
            {
                await LoadAtlasAsync(cancellationToken);

                foreach (string spriteId in spriteIds.Where(id => 
                             !string.IsNullOrWhiteSpace(id)).Distinct(StringComparer.Ordinal))
                {
                    CacheSprite(spriteId);
                }
            }
            catch
            {
                Release();
                throw;
            }
        }

        public Sprite GetLoaded(string spriteId)
        {
            ThrowIfDisposed();

            if (!_sprites.TryGetValue(spriteId, out Sprite sprite))
            {
                throw new InvalidOperationException($"Sprite '{spriteId}' was not preloaded.");
            }

            return sprite;
        }

        public void Release()
        {
            if (_referenceCount <= 0)
            {
                return;
            }

            _referenceCount--;

            if (_referenceCount > 0)
            {
                return;
            }

            UnloadAtlas();
        }

        private async UniTask LoadAtlasAsync(CancellationToken cancellationToken)
        {
            if (!_hasAtlasHandle)
            {
                _atlasHandle = Addressables.LoadAssetAsync<SpriteAtlas>(AtlasAddress);

                _hasAtlasHandle = true;
            }

            if (!_atlasHandle.IsDone)
            {
                await _atlasHandle.ToUniTask(cancellationToken: cancellationToken);
            }

            if (_atlasHandle.Status != AsyncOperationStatus.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to load SpriteAtlas '{AtlasAddress}'.", _atlasHandle.OperationException);
            }

            if (_atlasHandle.Result == null)
            {
                throw new InvalidOperationException(
                    $"SpriteAtlas '{AtlasAddress}' returned null.");
            }
        }

        private void CacheSprite(string spriteId)
        {
            if (_sprites.ContainsKey(spriteId))
            {
                return;
            }

            Sprite sprite = _atlasHandle.Result.GetSprite(spriteId);

            if (sprite == null)
            {
                throw new InvalidOperationException(
                    $"Sprite '{spriteId}' was not found in atlas '{AtlasAddress}'.");
            }

            _sprites.Add(spriteId, sprite);
        }

        private void UnloadAtlas()
        {
            foreach (Sprite sprite in _sprites.Values)
            {
                if (sprite != null)
                {
                    UnityEngine.Object.Destroy(sprite);
                }
            }

            _sprites.Clear();

            if (_hasAtlasHandle && _atlasHandle.IsValid())
            {
                Addressables.Release(_atlasHandle);
            }

            _atlasHandle = default;
            _hasAtlasHandle = false;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _referenceCount = 0;

            UnloadAtlas();
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(AddressableLevelSpriteProvider));
            }
        }
    }
}
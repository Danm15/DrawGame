using System;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace _Root.Scripts.Core
{
    public sealed class AudioService : IDisposable
    {
        private readonly AudioConfig _config;
        private readonly GlobalAudioPlayer _player;

        private readonly CancellationTokenSource _disposeCancellation = new();

        private bool _disposed;

        public AudioService(AudioConfig config, GlobalAudioPlayer player)
        {
            _config = config ??
                throw new ArgumentNullException(nameof(config));

            _player = player ??
                throw new ArgumentNullException(nameof(player));
        }

        public async UniTask PlayAsync(SoundId soundId, CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();
            SoundConfigEntry sound = _config.GetSound(soundId);
            using CancellationTokenSource linkedCancellation = CreateLinkedCancellation(cancellationToken);
            await _player.PlaySfxAsync(sound.Clip, sound.Volume, linkedCancellation.Token);
        }

        public async UniTask PlayCategoryAsync(string categoryId, CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();

            CategorySoundConfigEntry sound = _config.GetCategorySound(categoryId);

            using CancellationTokenSource linkedCancellation = CreateLinkedCancellation(cancellationToken);

            await _player.PlayCategoryAsync(sound.Clip, sound.Volume, linkedCancellation.Token);
        }

        public async UniTask<bool> TryPlayCategoryAsync(string categoryId, CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();

            if (!_config.TryGetCategorySound(categoryId, out CategorySoundConfigEntry sound))
            {
                return false;
            }

            using CancellationTokenSource linkedCancellation = CreateLinkedCancellation(cancellationToken);
            
            await _player.PlayCategoryAsync(sound.Clip, sound.Volume, linkedCancellation.Token);
            
            return true;
        }

        public void StopCategory()
        {
            ThrowIfDisposed();
            _player.StopCategory();
        }

        public void StopAll()
        {
            ThrowIfDisposed();
            _player.StopAll();
        }

        private CancellationTokenSource CreateLinkedCancellation(CancellationToken cancellationToken)
        {
            return CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, _disposeCancellation.Token);
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            _disposeCancellation.Cancel();

            _player.StopAll();

            _disposeCancellation.Dispose();
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(
                    nameof(AudioService));
            }
        }
    }
}
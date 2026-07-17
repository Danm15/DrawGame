using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Root.Scripts.Core
{
    public sealed class GlobalAudioPlayer : MonoBehaviour
    {
        [SerializeField]
        private AudioSource _sfxSource;

        [SerializeField]
        private AudioSource _categorySource;

        public async UniTask PlaySfxAsync(AudioClip clip, float volume, CancellationToken cancellationToken = default)
        {
            if (clip == null)
            {
                throw new ArgumentNullException(nameof(clip));
            }

            cancellationToken.ThrowIfCancellationRequested();

            _sfxSource.PlayOneShot(clip, Mathf.Clamp01(volume));

            float pitch = Mathf.Max(Mathf.Abs(_sfxSource.pitch), 0.01f);

            float duration = clip.length / pitch;
            
            await UniTask.Delay(TimeSpan.FromSeconds(duration), ignoreTimeScale: true, cancellationToken: cancellationToken);
        }

        public async UniTask PlayCategoryAsync(AudioClip clip, float volume, CancellationToken cancellationToken = default)
        {
            if (clip == null)
            {
                throw new ArgumentNullException(nameof(clip));
            }

            cancellationToken.ThrowIfCancellationRequested();

            _categorySource.Stop();

            _categorySource.clip = clip;
            _categorySource.volume = Mathf.Clamp01(volume);

            _categorySource.loop = false;
            _categorySource.Play();

            try
            {
                await UniTask.WaitWhile(
                    () =>
                        _categorySource != null &&
                        _categorySource.isPlaying &&
                        _categorySource.clip == clip,
                    cancellationToken: cancellationToken);
            }
            catch (OperationCanceledException)
            {
                if (_categorySource != null && _categorySource.clip == clip)
                {
                    StopCategory();
                }

                throw;
            }
        }
        

        public void StopCategory()
        {
            _categorySource.Stop();
            _categorySource.clip = null;
        }
        

        public void StopAll()
        {
            _sfxSource.Stop();
            _categorySource.Stop();

            _categorySource.clip = null;
        }
    }
}
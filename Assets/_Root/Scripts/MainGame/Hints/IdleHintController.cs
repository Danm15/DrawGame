using System;
using _Root.Scripts.Core;
using _Root.Scripts.MainGame.Tracing;
using UnityEngine;
using Zenject;

namespace _Root.Scripts.MainGame.Hints
{
    public sealed class IdleHintController : ITickable, IDisposable
    {
        private readonly TracingSettings _settings;
        private readonly AudioService _audioService;
        private readonly FingerHintView _fingerHintView;

        private string _categoryId;
        private float _idleTime;
        private bool _voiceRepeated;
        private bool _fingerShown;
        private bool _enabled;

        public IdleHintController
        (
            TracingSettings settings,
            AudioService audioService,
            FingerHintView fingerHintView
        )
        {
            _settings = settings;
            _audioService = audioService;
            _fingerHintView = fingerHintView;
        }

        public void Start(string categoryId, PolylinePath activePath, float currentProgress)
        {
            _categoryId = categoryId;
            _idleTime = 0f;
            _voiceRepeated = false;
            _fingerShown = false;
            _enabled = true;

            _fingerHintView.SetPath(activePath, currentProgress);
        }

        public void RegisterActivity()
        {
            _idleTime = 0f;
            _voiceRepeated = false;
            _fingerShown = false;

            _fingerHintView.Hide();
        }

        public void UpdateProgress(float progress)
        {
            _fingerHintView.SetStartProgress(progress);
        }

        public void Tick()
        {
            if (!_enabled)
                return;

            _idleTime += Time.unscaledDeltaTime;

            if (!_voiceRepeated && _idleTime >= _settings.VoiceHintDelay)
            {
                _voiceRepeated = true;
                _audioService.PlayCategoryAsync(_categoryId);
            }

            if (!_fingerShown && _idleTime >= _settings.FingerHintDelay)
            {
                _fingerShown = true;
                _fingerHintView.ShowLoop();
            }
        }

        public void Stop()
        {
            _enabled = false;
            _fingerHintView.Hide();
        }

        public void Dispose()
        {
            Stop();
        }
    }
}
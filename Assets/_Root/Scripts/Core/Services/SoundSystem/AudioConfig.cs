using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Root.Scripts.Core
{
    [CreateAssetMenu(fileName = "AudioConfig", menuName = "Game/Configs/Audio Config")]
    public sealed class AudioConfig : ScriptableObject
    {
        [Header("Common sounds")]
        [SerializeField]
        private List<SoundConfigEntry> _sounds = new();

        [Header("Level category sounds")]
        [SerializeField]
        private List<CategorySoundConfigEntry> _categorySounds = new();

        private Dictionary<SoundId, SoundConfigEntry> _soundLookup;

        private Dictionary<string, CategorySoundConfigEntry> _categorySoundLookup;

        
        public SoundConfigEntry GetSound(SoundId soundId)
        {
            EnsureLookupCreated();

            if (!_soundLookup.TryGetValue(soundId, out SoundConfigEntry entry))
            {
                throw new InvalidOperationException(
                    $"Sound '{soundId}' is not registered in '{name}'.");
            }

            ValidateClip(entry.Clip, $"Sound '{soundId}'");

            return entry;
        }

        public CategorySoundConfigEntry GetCategorySound(string categoryId)
        {
            EnsureLookupCreated();

            if (string.IsNullOrWhiteSpace(categoryId))
            {
                throw new ArgumentException("Category ID cannot be empty.", nameof(categoryId));
            }

            if (!_categorySoundLookup.TryGetValue(categoryId, out CategorySoundConfigEntry entry))
            {
                throw new InvalidOperationException
                    ($"Category sound for '{categoryId}' is not registered in '{name}'.");
            }

            ValidateClip(entry.Clip, $"Category '{categoryId}'");

            return entry;
        }

        public bool TryGetCategorySound(string categoryId, out CategorySoundConfigEntry entry)
        {
            EnsureLookupCreated();

            if (string.IsNullOrWhiteSpace(categoryId))
            {
                entry = null;
                return false;
            }

            return _categorySoundLookup.TryGetValue(categoryId, out entry) && entry?.Clip != null;
        }

        private void EnsureLookupCreated()
        {
            if (_soundLookup != null &&
                _categorySoundLookup != null)
            {
                return;
            }

            BuildSoundLookup();
            BuildCategorySoundLookup();
        }

        private void BuildSoundLookup()
        {
            _soundLookup = new Dictionary<SoundId, SoundConfigEntry>();

            foreach (SoundConfigEntry entry in _sounds)
            {
                if (entry == null)
                {
                    continue;
                }

                if (!_soundLookup.TryAdd(entry.Id, entry))
                {
                    Debug.LogError($"Duplicate sound ID '{entry.Id}' in '{name}'.", this);
                }
            }
        }

        private void BuildCategorySoundLookup()
        {
            _categorySoundLookup =
                new Dictionary<string, CategorySoundConfigEntry>(StringComparer.Ordinal);

            foreach (CategorySoundConfigEntry entry in _categorySounds)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.CategoryId))
                {
                    continue;
                }

                if (!_categorySoundLookup.TryAdd(entry.CategoryId, entry))
                {
                    Debug.LogError(
                        $"Duplicate category sound ID '{entry.CategoryId}' in '{name}'.", this);
                }
            }
        }

        private static void ValidateClip(AudioClip clip, string owner)
        {
            if (clip == null)
            {
                throw new InvalidOperationException(
                    $"{owner} does not have an AudioClip.");
            }
        }

        private void OnEnable()
        {
            ClearLookup();
        }

        private void OnValidate()
        {
            ClearLookup();
        }

        private void ClearLookup()
        {
            _soundLookup = null;
            _categorySoundLookup = null;
        }
    }
}
using System;
using UnityEngine;

namespace _Root.Scripts.Core
{
    [Serializable]
    public sealed class CategorySoundConfigEntry
    {
        [SerializeField]
        private string _categoryId;

        [SerializeField]
        private AudioClip _clip;

        [SerializeField]
        [Range(0f, 1f)]
        private float _volume = 1f;

        public string CategoryId => _categoryId;

        public AudioClip Clip => _clip;

        public float Volume => _volume;
    }
}
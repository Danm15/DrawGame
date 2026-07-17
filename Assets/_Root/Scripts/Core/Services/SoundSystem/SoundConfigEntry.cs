using System;
using UnityEngine;

namespace _Root.Scripts.Core
{
    [Serializable]
    public sealed class SoundConfigEntry
    {
        [SerializeField]
        private SoundId _id;

        [SerializeField]
        private AudioClip _clip;

        [SerializeField]
        [Range(0f, 1f)]
        private float _volume = 1f;

        public SoundId Id => _id;

        public AudioClip Clip => _clip;

        public float Volume => _volume;
    }
}
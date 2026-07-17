using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Root.Scripts.MainGame.Tracing
{
    [CreateAssetMenu(fileName = "TracingRouteLibrary", menuName = "Game/Configs/Tracing Route Library")]
    public sealed class TracingRouteLibrary : ScriptableObject
    {
        [SerializeField]
        private List<TracingShapeConfig> _shapes = new();

        private Dictionary<string, TracingShapeConfig> _lookup;

        public TracingShapeConfig Get(string spriteId)
        {
            EnsureLookup();

            if (!_lookup.TryGetValue(spriteId, out TracingShapeConfig config))
            {
                throw new InvalidOperationException(
                    $"Tracing route for SpriteId " +
                    $"'{spriteId}' was not found.");
            }

            return config;
        }

        private void EnsureLookup()
        {
            if (_lookup != null)
                return;

            _lookup = new Dictionary<string, TracingShapeConfig>(StringComparer.Ordinal);

            foreach (TracingShapeConfig shape in _shapes)
            {
                if (shape == null || string.IsNullOrWhiteSpace(shape.SpriteId))
                {
                    continue;
                }

                if (!_lookup.TryAdd(shape.SpriteId, shape))
                {
                    Debug.LogError(
                        $"Duplicate tracing SpriteId " +
                        $"'{shape.SpriteId}'.", this);
                }
            }
        }

        private void OnValidate()
        {
            _lookup = null;
        }
    }
}
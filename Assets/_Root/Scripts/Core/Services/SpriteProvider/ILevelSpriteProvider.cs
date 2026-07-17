using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Root.Scripts.Core
{
    public interface ILevelSpriteProvider
    {
        UniTask AcquireAsync(IEnumerable<string> spriteIds, CancellationToken cancellationToken = default);

        Sprite GetLoaded(string spriteId);

        void Release();
    }
}
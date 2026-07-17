using UnityEngine;

namespace _Root.Scripts.Core
{
    [CreateAssetMenu(fileName = "SceneNavigationConfig", menuName = "Game/Configs/Scene Navigation")]
    public class SceneNavigationConfig : ScriptableObject
    {
        [field: SerializeField] 
        public string MenuSceneName { get; private set; }
        
        [field: SerializeField] 
        public string LevelSceneName { get; private set; }
    }
}
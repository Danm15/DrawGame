using UnityEngine;
using UnityEngine.UI;

namespace _Root.Scripts.MainGame
{
    public class TracingDotView : MonoBehaviour
    {
        [field: SerializeField] 
        public Image Image { get; private set; }
        
        [field: SerializeField] 
        public RectTransform RectTransform { get; private set; }
    }
}
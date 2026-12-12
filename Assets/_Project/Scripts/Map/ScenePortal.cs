using UnityEngine;
using RPG.Core;

namespace RPG.Map
{
    /// <summary>
    /// 踩上去就换场景的传送点。挂在方块上（Collider 勾 Is Trigger）。
    /// W2 用它从 Town 走到 Ending；以后 B（CZM）做正式地图时可以换成门/洞口。
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class ScenePortal : MonoBehaviour
    {
        [Tooltip("目标场景名，必须是 SceneLoader 里的常量之一：MainMenu / Town / Battle / Ending")]
        public string targetScene = "Ending";
        public bool useDestinationSpawn;
        public string destinationArrival;

        private void Reset()
        {
            Collider c = GetComponent<Collider>();
            if (c != null) c.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            if (useDestinationSpawn && GameManager.I != null)
            {
                GameManager.I.Travel(targetScene, destinationArrival);
                return;
            }
            SceneLoader.Go(targetScene);
        }
    }
}

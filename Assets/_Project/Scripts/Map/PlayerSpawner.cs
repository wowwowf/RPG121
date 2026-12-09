using UnityEngine;
using RPG.Core;

namespace RPG.Map
{
    /// <summary>
    /// 读档回到地图时，把玩家放到存档里的坐标。
    /// 挂法：挂在 Town / Field 场景里任意一个空物体上，player 拖玩家 Capsule。
    /// 新游戏时 hasPos = false，玩家留在场景里摆好的出生点，不会被移到 (0,0,0)。
    /// </summary>
    public class PlayerSpawner : MonoBehaviour
    {
        public Transform player;

        private void Start()
        {
            if (player == null)
            {
                Debug.LogError("[Spawn] 没拖 player 引用");
                return;
            }
            if (GameManager.I == null) return;

            SaveData s = GameManager.I.Save;
            if (!s.hasPos) return;

            CharacterController cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;   // 直接改 transform 时先关掉，避免被顶回去

            player.position = new Vector3(s.px, s.py, s.pz);

            if (cc != null) cc.enabled = true;
            Debug.Log("[Spawn] 已恢复到 " + player.position);
        }
    }
}

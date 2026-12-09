using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPG.Core
{
    /// <summary>
    /// 只有开发和验收时用的快捷键，正式版打包前可以删掉或禁用。
    ///   F5 = 立刻存档（记下当前场景和坐标）
    ///   F9 = 删档（测试「新游戏」和「继续」的区别）
    ///   F1 = 在 Console 打印当前进度
    /// 挂法：和 GameManager 挂在同一个空物体上即可。
    /// </summary>
    public class DebugHotkeys : MonoBehaviour
    {
        public KeyCode saveKey = KeyCode.F5;
        public KeyCode wipeKey = KeyCode.F9;
        public KeyCode infoKey = KeyCode.F1;

        private void Update()
        {
            if (GameManager.I == null) return;

            if (Input.GetKeyDown(saveKey))
            {
                GameManager.I.Save.sceneName = SceneManager.GetActiveScene().name;
                Transform player = FindPlayer();
                if (player != null)
                {
                    GameManager.I.Save.px = player.position.x;
                    GameManager.I.Save.py = player.position.y;
                    GameManager.I.Save.pz = player.position.z;
                    GameManager.I.Save.hasPos = true;
                }
                GameManager.I.SaveNow();
                Debug.Log("[Debug] 已存档 → " + RPG.Save.SaveSystem.DebugPath());
            }

            if (Input.GetKeyDown(wipeKey))
            {
                RPG.Save.SaveSystem.Delete();
                GameManager.I.NotifySaveDeleted();
                Debug.Log("[Debug] 存档已删除，主菜单的 CONTINUE 会重新变灰");
            }

            if (Input.GetKeyDown(infoKey))
            {
                SaveData s = GameManager.I.Save;
                Debug.Log("[Debug] 场景=" + SceneManager.GetActiveScene().name
                    + " Lv=" + s.level + " EXP=" + s.exp + " HP=" + s.hp
                    + " flags=[" + string.Join(",", s.flags) + "]");
            }
        }

        private Transform FindPlayer()
        {
            GameObject go = GameObject.FindGameObjectWithTag("Player");
            return go != null ? go.transform : null;
        }
    }
}

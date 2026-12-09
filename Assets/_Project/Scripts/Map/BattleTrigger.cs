using UnityEngine;
using RPG.Core;

namespace RPG.Map
{
    /// <summary>
    /// 踩上去就进战斗。挂在 Field 地图的一个 Block 上（勾 Is Trigger）。
    /// 进战斗前把「回到哪个场景、站在哪」写进存档，打完才能回到原位。
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class BattleTrigger : MonoBehaviour
    {
        [Tooltip("battles.json 里的 id，例如 field_guard / boss")]
        public string battleId = "field_guard";

        [Tooltip("打完回到哪个场景")]
        public string returnScene = "Town";

        private bool fired;

        private void Reset()
        {
            Collider c = GetComponent<Collider>();
            if (c != null) c.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (fired) return;
            if (!other.CompareTag("Player")) return;
            if (GameManager.I == null) return;

            fired = true;

            SaveData s = GameManager.I.Save;
            s.sceneName = returnScene;
            s.px = other.transform.position.x;
            s.py = other.transform.position.y;
            s.pz = other.transform.position.z;
            s.hasPos = true;
            GameManager.I.PendingBattleId = battleId;
            GameManager.I.SaveNow();

            SceneLoader.Go(SceneLoader.Battle);
        }
    }
}

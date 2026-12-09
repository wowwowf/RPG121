using UnityEngine;
using RPG.Core;
using RPG.UI;

namespace RPG.Map
{
    /// <summary>
    /// 通用交互点：挂到 NPC / 门 / 宝箱上，填一个 dialogueId 就能用。
    /// 挂法：
    ///   1. 物体上加一个 BoxCollider，勾上 Is Trigger，尺寸调大一点（要罩住角色）
    ///   2. 加这个脚本，dialogueId 填 dialogues.json 里的 id
    ///   3. 玩家物体的 Tag 必须是 Player
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class Interactable : MonoBehaviour
    {
        [Tooltip("dialogues.json 里的 id，例如 elder / merchant / kid")]
        public string dialogueId;

        private bool playerInRange;
        private bool warnedOnce;

        private void Reset()
        {
            Collider c = GetComponent<Collider>();
            if (c != null) c.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            playerInRange = true;
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            playerInRange = false;
        }

        private void Update()
        {
            if (!playerInRange) return;

            // 对话开着的时候不要重复触发
            if (DialogueRunner.I != null && DialogueRunner.I.IsOpen) return;

            if (!Input.GetKeyDown(KeyCode.E)) return;

            if (DialogueRunner.I == null)
            {
                if (!warnedOnce)
                {
                    Debug.LogWarning("[Interactable] 场景里没有 DialogueRunner，对话弹不出来");
                    warnedOnce = true;
                }
                return;
            }

            DialogueRunner.I.Show(dialogueId);
        }
    }
}

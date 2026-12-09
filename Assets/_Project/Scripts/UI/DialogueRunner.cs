using UnityEngine;
using UnityEngine.UI;
using RPG.Core;

namespace RPG.UI
{
    /// <summary>
    /// 读 dialogues.json 弹对话。按 E 或鼠标左键翻页，最后一行后关闭。
    /// 挂法：挂在 Canvas 下的 DialoguePanel（或 Canvas 本身）上，把 4 个引用拖进来。
    /// ⚠️ W2 阶段 Text 用默认 Arial，中文会显示成方块——这不是 bug，W5 由 CWG 换中文字体。
    /// </summary>
    public class DialogueRunner : MonoBehaviour
    {
        public static DialogueRunner I { get; private set; }

        [Header("拖引用（不拖就不显示）")]
        public GameObject panel;
        public Text nameText;
        public Text bodyText;
        public Text hintText;

        public bool IsOpen { get; private set; }

        private DialogueEntry current;
        private int index;
        private int openedFrame = -1;

        private void Awake()
        {
            I = this;
            if (panel != null) panel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (I == this) I = null;
        }

        public void Show(string dialogueId)
        {
            if (GameManager.I == null)
            {
                Debug.LogWarning("[Dialogue] GameManager 不在，无法读数据");
                return;
            }

            DialogueEntry entry = GameManager.I.FindDialogue(dialogueId);
            if (entry == null)
            {
                Debug.LogWarning("[Dialogue] dialogues.json 里没有 id = " + dialogueId);
                return;
            }

            current = entry;
            index = 0;
            IsOpen = true;
            openedFrame = Time.frameCount;   // 防止「按 E 打开」这一帧又被当成翻页
            if (panel != null) panel.SetActive(true);
            Render();
        }

        private void Update()
        {
            if (!IsOpen) return;
            if (Time.frameCount == openedFrame) return;
            if (Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(0)) Next();
        }

        public void Next()
        {
            if (!IsOpen || current == null) return;

            index++;
            int total = current.lines != null ? current.lines.Count : 0;

            if (index < total)
            {
                Render();
                return;
            }
            Close();
        }

        private void Render()
        {
            if (current == null) return;

            if (nameText != null) nameText.text = current.speaker;

            int total = current.lines != null ? current.lines.Count : 0;
            if (bodyText != null)
                bodyText.text = (index < total) ? current.lines[index] : "";

            if (hintText != null)
                hintText.text = (index < total - 1) ? "E / click : next" : "E / click : close";
        }

        private void Close()
        {
            if (current != null && GameManager.I != null)
            {
                if (!GameManager.I.Save.talkedNpcs.Contains(current.id))
                    GameManager.I.Save.talkedNpcs.Add(current.id);

                // W2 简化：有选项时自动采用第一个（选项 UI 留到 W5）
                if (current.choices != null && current.choices.Count > 0)
                    GameManager.I.SetFlag(current.choices[0].setFlag);

                GameManager.I.SaveNow();
            }

            current = null;
            IsOpen = false;
            if (panel != null) panel.SetActive(false);
        }
    }
}

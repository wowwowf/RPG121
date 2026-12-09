using System.Text;
using UnityEngine;
using UnityEngine.UI;
using RPG.Core;

namespace RPG.UI
{
    /// <summary>
    /// 读 quests.json 显示任务进度。按 Q 开关（或点标题栏的按钮）。
    /// 标记含义：[x] 已完成  [>] 现在该做这个  [ ] 还没轮到
    /// 挂法：挂在 Canvas 下的 QuestPanel 上，bodyText 拖面板里的 Text。
    /// </summary>
    public class QuestLog : MonoBehaviour
    {
        [Header("拖引用")]
        public GameObject panel;
        public Text bodyText;

        [Header("按键")]
        public KeyCode toggleKey = KeyCode.Q;

        private void Start()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void Update()
        {
            if (!Input.GetKeyDown(toggleKey)) return;

            if (panel != null)
            {
                bool show = !panel.activeSelf;
                panel.SetActive(show);
                if (show) Refresh();
            }
            else
            {
                // 没做面板时，直接在 Console 里看任务状态
                Refresh();
                Debug.Log(CurrentText());
            }
        }

        public void Refresh()
        {
            if (bodyText != null) bodyText.text = CurrentText();
        }

        public string CurrentText()
        {
            if (GameManager.I == null || GameManager.I.Quests == null)
                return "（没有任务数据）";

            StringBuilder sb = new StringBuilder();

            foreach (QuestEntry q in GameManager.I.Quests.quests)
            {
                bool finished = GameManager.I.HasFlag(q.endFlag);
                sb.AppendLine(finished ? q.title + "  ✔" : q.title);
                if (q.steps == null) continue;

                foreach (QuestStep s in q.steps)
                {
                    bool done = !string.IsNullOrEmpty(s.setFlag) && GameManager.I.HasFlag(s.setFlag);
                    bool available = string.IsNullOrEmpty(s.requireFlag) || GameManager.I.HasFlag(s.requireFlag);

                    string mark = done ? "[x] " : (available ? "[>] " : "[ ] ");
                    sb.AppendLine("   " + mark + s.description);
                }
                sb.AppendLine();
            }
            return sb.ToString();
        }
    }
}

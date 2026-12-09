using UnityEngine;
using UnityEngine.UI;
using RPG.Core;

namespace RPG.UI
{
    /// <summary>
    /// 结局画面占位。显示等级和经验，一个按钮回主菜单。
    /// 挂法：挂在 Ending 场景的 Canvas 上，backButton 拖按钮。
    /// </summary>
    public class EndingUI : MonoBehaviour
    {
        [Header("拖引用")]
        public Button backButton;
        public Text bodyText;

        private void Start()
        {
            if (backButton != null) backButton.onClick.AddListener(BackToMenu);

            if (bodyText != null && GameManager.I != null)
            {
                SaveData s = GameManager.I.Save;
                bodyText.text = "Ending (placeholder)\n\nLv." + s.level + "   EXP " + s.exp + "\nHP " + s.hp;
            }
        }

        private void BackToMenu()
        {
            SceneLoader.Go(SceneLoader.MainMenu);
        }
    }
}

using UnityEngine;
using UnityEngine.UI;
using RPG.Core;

namespace RPG.UI
{
    /// <summary>
    /// 主菜单三个按钮。挂法：挂在 Canvas 上，把 3 个 Button 拖进来。
    /// 「继续」按钮在没有存档时自动变灰，点不动——这是有意的。
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [Header("拖引用")]
        public Button newGameButton;
        public Button continueButton;
        public Button quitButton;
        public Text statusText;

        private void Start()
        {
            if (newGameButton != null) newGameButton.onClick.AddListener(OnNewGame);
            if (continueButton != null) continueButton.onClick.AddListener(OnContinue);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuit);

            if (GameManager.I != null) GameManager.I.RefreshSaveAvailability();
            bool hasSave = GameManager.I != null && GameManager.I.HasSave;
            if (continueButton != null) continueButton.interactable = hasSave;

            if (statusText != null)
                statusText.text = hasSave ? "save found" : "no save";
        }

        private void OnNewGame()
        {
            if (GameManager.I == null)
            {
                Debug.LogError("[Menu] GameManager 不存在，检查 MainMenu 场景里有没有挂它");
                return;
            }
            GameManager.I.StartNewGame();
        }

        private void OnContinue()
        {
            if (GameManager.I == null) return;
            GameManager.I.ContinueGame();
        }

        private void OnQuit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

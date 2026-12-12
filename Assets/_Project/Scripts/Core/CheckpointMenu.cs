using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPG.Core
{
    public sealed class CheckpointMenu : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        private CursorLockMode previousLock;
        private bool previousVisibility;
        private float previousTimeScale;
        private string status;
        private Font font;

        private void Update()
        {
            var scene = SceneManager.GetActiveScene().name;
            if (scene != SceneLoader.NorthGate && scene != SceneLoader.Town) return;
            if (!Input.GetKeyDown(KeyCode.Escape)) return;
            if (IsOpen) Close(true);
            else Open();
        }

        private void Open()
        {
            previousLock = Cursor.lockState;
            previousVisibility = Cursor.visible;
            previousTimeScale = Time.timeScale;
            IsOpen = true;
            Time.timeScale = 0;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            status = null;
        }

        private void Close(bool restoreCursor)
        {
            IsOpen = false;
            Time.timeScale = previousTimeScale;
            if (!restoreCursor) return;
            Cursor.lockState = previousLock;
            Cursor.visible = previousVisibility;
        }

        private void OnGUI()
        {
            if (!IsOpen) return;
            if (!font) font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei" }, 20);
            var button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 18 };
            var label = new GUIStyle(GUI.skin.label) { font = font, fontSize = 18 };
            var area = new Rect((Screen.width - 300) / 2f, (Screen.height - 208) / 2f, 300, 208);
            GUILayout.BeginArea(area, GUI.skin.box);
            GUILayout.Label("暂停", label);
            if (GUILayout.Button("继续游戏", button, GUILayout.Height(38))) Close(true);
            if (GUILayout.Button("保存进度", button, GUILayout.Height(38)))
            {
                var player = GameObject.FindGameObjectWithTag("Player");
                var controller = player ? player.GetComponent<CharacterController>() : null;
                if (controller && !controller.isGrounded)
                    status = "请落地后再保存";
                else
                    status = GameManager.I.SavePlayerCheckpoint(player ? player.transform : null)
                        ? "已保存进度"
                        : "保存失败";
            }
            if (GUILayout.Button("返回主菜单", button, GUILayout.Height(38)))
            {
                Close(false);
                SceneLoader.Go(SceneLoader.MainMenu);
            }
            if (!string.IsNullOrEmpty(status)) GUILayout.Label(status, label);
            GUILayout.EndArea();
        }

        private void OnDestroy()
        {
            if (IsOpen) Close(false);
            if (font) Destroy(font);
        }
    }
}

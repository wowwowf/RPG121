using UnityEngine;
using UnityEngine.SceneManagement;

namespace RPG.Core
{
    /// <summary>
    /// 场景名只在这里写一次，其他地方一律引用常量。
    /// 改场景名时只改这一个文件，不会漏。
    /// 注意：这 4 个场景必须都加进 Build Settings，否则打包后切不过去。
    /// </summary>
    public static class SceneLoader
    {
        public const string MainMenu = "MainMenu";
        public const string BorrowSpring = "BorrowSpring";
        public const string Town = "Town";
        public const string NorthGate = "NorthGate_Sanctum";
        public const string Battle = "Battle";
        public const string Ending = "Ending";

        public static bool CanLoad(string sceneName)
        {
            return !string.IsNullOrWhiteSpace(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName);
        }

        public static void Go(string sceneName)
        {
            if (!CanLoad(sceneName))
            {
                Debug.LogError("[Scene] 无法加载场景：" + sceneName);
                return;
            }
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }
    }
}

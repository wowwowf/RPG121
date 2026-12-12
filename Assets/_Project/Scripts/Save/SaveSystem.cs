using System;
using System.IO;
using UnityEngine;

namespace RPG.Save
{
    /// <summary>
    /// 单槽存档，写到 Application.persistentDataPath/save.json。
    /// 这个路径在 Windows 上是：
    /// C:\Users\&lt;用户名&gt;\AppData\LocalLow\&lt;公司名&gt;\&lt;产品名&gt;\save.json
    /// 读档失败不抛异常，只返回 null，避免坏档直接把游戏卡死。
    /// </summary>
    public static class SaveSystem
    {
        private static string FilePath
        {
                        get
            {
                string testPath = System.Environment.GetEnvironmentVariable("HUANZHOU_QA_SAVE_PATH");
                return string.IsNullOrEmpty(testPath)
                    ? Path.Combine(Application.persistentDataPath, "save.json")
                    : testPath;
            }
        }

        public static bool Exists()
        {
            return File.Exists(FilePath);
        }

        public static string DebugPath()
        {
            return FilePath;
        }

        public static bool Save(RPG.Core.SaveData data)
        {
            if (data == null) return false;
            string path = FilePath;
            string pending = path + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(pending, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) ReplaceCheckpoint(pending, path);
                else File.Move(pending, path);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[Save] 写入失败：" + e.Message);
                return false;
            }
        }

        private static void ReplaceCheckpoint(string pending, string path)
        {
            for (int attempt = 0; ; attempt++)
            {
                try
                {
                    File.Replace(pending, path, null);
                    return;
                }
                catch (IOException) when (attempt < 3)
                {
                    System.Threading.Thread.Sleep(35 * (attempt + 1));
                }
            }
        }

        public static RPG.Core.SaveData Load()
        {
            if (!Exists()) return null;
            try
            {
                using var stream = new FileStream(FilePath, FileMode.Open, FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete);
                using var reader = new StreamReader(stream);
                return JsonUtility.FromJson<RPG.Core.SaveData>(reader.ReadToEnd());
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Save] 读档失败（坏档？）：" + e.Message);
                return null;
            }
        }

        public static void Delete()
        {
            if (!Exists()) return;
            try { File.Delete(FilePath); }
            catch (Exception e) { Debug.LogWarning("[Save] 删除失败：" + e.Message); }
        }
    }
}

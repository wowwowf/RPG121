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
            get { return Path.Combine(Application.persistentDataPath, "save.json"); }
        }

        public static bool Exists()
        {
            return File.Exists(FilePath);
        }

        public static string DebugPath()
        {
            return FilePath;
        }

        public static void Save(RPG.Core.SaveData data)
        {
            if (data == null) return;
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
                Debug.Log("[Save] 已写入 " + FilePath);
            }
            catch (Exception e)
            {
                Debug.LogError("[Save] 写入失败：" + e.Message);
            }
        }

        public static RPG.Core.SaveData Load()
        {
            if (!Exists()) return null;
            try
            {
                return JsonUtility.FromJson<RPG.Core.SaveData>(File.ReadAllText(FilePath));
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

using System.Collections.Generic;
using UnityEngine;
using RPG.Save;

namespace RPG.Core
{
    /// <summary>
    /// 全局唯一、跨场景不销毁。
    /// 职责只有三件：读 JSON、管任务 flag、管存档。
    /// 挂法：挂在 MainMenu 场景的一个空物体上，名字叫 GameManager。
    /// ⚠️ 必须从 MainMenu 按 ▶ 开始游戏，单独打开 Town 按 ▶ 会找不到它。
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }

        public SaveData Save = new SaveData();
        public bool HasSave { get; private set; }

        /// <summary>从地图踩到战斗触发器时写这里，战斗场景读它。</summary>
        public string PendingBattleId = "field_guard";

        public DialogueFile Dialogues { get; private set; }
        public QuestFile Quests { get; private set; }
        public BattleFile Battles { get; private set; }
        public SkillFile Skills { get; private set; }

        private void Awake()
        {
            if (I != null && I != this)
            {
                Destroy(gameObject);
                return;
            }
            I = this;
            DontDestroyOnLoad(gameObject);

            Dialogues = LoadJson<DialogueFile>("Data/Dialogues/dialogues");
            Quests = LoadJson<QuestFile>("Data/Quests/quests");
            Battles = LoadJson<BattleFile>("Data/Battle/battles");
            Skills = LoadJson<SkillFile>("Data/Battle/skills");

            HasSave = SaveSystem.Exists();
            Debug.Log("[Game] 数据加载完成，存档存在 = " + HasSave);
        }

        private T LoadJson<T>(string resourcePath) where T : class
        {
            TextAsset asset = Resources.Load<TextAsset>(resourcePath);
            if (asset == null)
            {
                Debug.LogError("[Data] 找不到 Resources/" + resourcePath + ".json，检查文件是否在 Assets/_Project/Resources/ 下");
                return null;
            }
            try
            {
                return JsonUtility.FromJson<T>(asset.text);
            }
            catch (System.Exception e)
            {
                Debug.LogError("[Data] 解析失败 " + resourcePath + "：" + e.Message);
                return null;
            }
        }

        // ---------------- 任务 flag ----------------

        public bool HasFlag(string flag)
        {
            return !string.IsNullOrEmpty(flag) && Save.flags.Contains(flag);
        }

        public void SetFlag(string flag)
        {
            if (string.IsNullOrEmpty(flag)) return;
            if (Save.flags.Contains(flag)) return;
            Save.flags.Add(flag);
            Debug.Log("[Flag] +" + flag);
        }

        // ---------------- 存档 ----------------

        public void StartNewGame()
        {
            Save = new SaveData { sceneName = SceneLoader.NorthGate };
            SaveSystem.Delete();
            HasSave = false;
            PendingBattleId = "field_guard";
            SceneLoader.Go(Save.sceneName);
        }

        public void ContinueGame()
        {
            SaveData loaded = SaveSystem.Load();
            if (loaded == null)
            {
                Debug.LogWarning("[Game] 没有可用的存档，改为新游戏");
                StartNewGame();
                return;
            }
            Save = loaded;
            HasSave = true;
            if (Save.flags == null) Save.flags = new List<string>();
            if (Save.talkedNpcs == null) Save.talkedNpcs = new List<string>();
            if (Save.hp <= 0) Save.hp = 20;
            SceneLoader.Go(string.IsNullOrEmpty(Save.sceneName) ? SceneLoader.Town : Save.sceneName);
        }

        public void SaveNow()
        {
            SaveSystem.Save(Save);
            HasSave = true;
        }

        /// <summary>供调试快捷键用：手动删档后同步状态。</summary>
        public void NotifySaveDeleted()
        {
            HasSave = false;
        }

        // ---------------- 查表 ----------------

        public DialogueEntry FindDialogue(string id)
        {
            if (Dialogues == null || Dialogues.dialogues == null) return null;
            for (int i = 0; i < Dialogues.dialogues.Count; i++)
                if (Dialogues.dialogues[i].id == id) return Dialogues.dialogues[i];
            return null;
        }

        public QuestEntry FindQuest(string id)
        {
            if (Quests == null || Quests.quests == null) return null;
            for (int i = 0; i < Quests.quests.Count; i++)
                if (Quests.quests[i].id == id) return Quests.quests[i];
            return null;
        }

        public BattleEntry FindBattle(string id)
        {
            if (Battles == null || Battles.battles == null) return null;
            for (int i = 0; i < Battles.battles.Count; i++)
                if (Battles.battles[i].id == id) return Battles.battles[i];
            return null;
        }

        public List<SkillEntry> SkillsUnlockedAt(int level)
        {
            List<SkillEntry> result = new List<SkillEntry>();
            if (Skills == null || Skills.skills == null) return result;
            for (int i = 0; i < Skills.skills.Count; i++)
                if (Skills.skills[i].unlockLevel <= level) result.Add(Skills.skills[i]);
            return result;
        }
    }
}

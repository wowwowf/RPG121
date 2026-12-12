using System;
using System.Collections.Generic;

namespace RPG.Core
{
    // ============================================================
    // JSON 数据类。字段名必须和 json 里的键完全一致，否则读不出来。
    // JsonUtility 要求「顶层是对象」，所以每份 json 都用 xxxFile 包一层。
    // ============================================================

    [Serializable]
    public class DialogueChoice
    {
        public string text;
        public string setFlag;
        public string nextId;
    }

    [Serializable]
    public class DialogueEntry
    {
        public string id;
        public string speaker;
        public List<string> lines = new List<string>();
        public List<DialogueChoice> choices = new List<DialogueChoice>();
    }

    [Serializable]
    public class DialogueFile
    {
        public List<DialogueEntry> dialogues = new List<DialogueEntry>();
    }

    [Serializable]
    public class QuestStep
    {
        public int order;
        public string description;
        public string requireFlag;
        public string setFlag;
    }

    [Serializable]
    public class QuestEntry
    {
        public string id;
        public string title;
        public List<QuestStep> steps = new List<QuestStep>();
        public string endFlag;
    }

    [Serializable]
    public class QuestFile
    {
        public List<QuestEntry> quests = new List<QuestEntry>();
    }

    [Serializable]
    public class Stats
    {
        public int hp;
        public int atk;
        public int def;
        public int potions;
    }

    [Serializable]
    public class BattleEntry
    {
        public string id;
        public string name;
        public Stats player;
        public Stats enemy;
        public List<string> enemyPattern = new List<string>();
        public int potionHeal;
        public string winFlag;
        public string modelKey;
    }

    [Serializable]
    public class BattleFile
    {
        public List<BattleEntry> battles = new List<BattleEntry>();
    }

    [Serializable]
    public class SkillEffect
    {
        public string kind;      // damage / heal
        public float power;      // 伤害倍率
        public int value;        // 回复量
        public int hits;         // 段数，0 或 1 都按 1 段处理
    }

    [Serializable]
    public class SkillEntry
    {
        public string id;
        public string name;
        public int unlockLevel;
        public int mpCost;
        public List<SkillEffect> effects = new List<SkillEffect>();
    }

    [Serializable]
    public class SkillFile
    {
        public List<SkillEntry> skills = new List<SkillEntry>();
    }

    // ============================================================
    // 存档。只放玩家进度，不放战斗中间态。
    // level / exp 现在就必须留出来——W5 再加会触发旧档迁移。
    // ============================================================
    [Serializable]
    public class SaveData
    {
        public int version = 1;

        public string sceneName = "Town";
        public bool hasPos = false;
        public float px;
        public float py;
        public float pz;
        public float facing;
        public string arrivalId;

        public int level = 1;
        public int exp = 0;
        public int hp = 20;
        public int potions = 1;

        public List<string> flags = new List<string>();
        public List<string> talkedNpcs = new List<string>();
    }
}

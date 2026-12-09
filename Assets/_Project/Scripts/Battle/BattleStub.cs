using System.Text;
using UnityEngine;
using UnityEngine.UI;
using RPG.Core;

namespace RPG.Battle
{
    /// <summary>
    /// W2 的战斗占位：能进、能打、能赢能输、能回地图。
    /// 只有「攻击 / 防御」两个按钮，没有技能、没有 MP、没有升级动画——
    /// 完整版 BattleSystem（等级 + MP + 技能）在 W5 替换本文件，界面不用重建。
    ///
    /// 挂法：挂在 Battle 场景的 Canvas 上，拖 3 个按钮 + 1 个 Text。
    /// </summary>
    public class BattleStub : MonoBehaviour
    {
        [Header("拖引用")]
        public Text infoText;
        public Button attackButton;
        public Button defendButton;
        public Button leaveButton;

        private BattleEntry cfg;
        private int playerHp;
        private int playerAtk;
        private int playerDef;
        private int enemyHp;
        private int turn;
        private bool over;

        private StringBuilder log = new StringBuilder();

        private void Start()
        {
            if (GameManager.I == null)
            {
                Debug.LogError("[Battle] GameManager 不存在，请从 MainMenu 开始游戏");
                return;
            }

            cfg = GameManager.I.FindBattle(GameManager.I.PendingBattleId);
            if (cfg == null)
            {
                Debug.LogError("[Battle] battles.json 里找不到 id = " + GameManager.I.PendingBattleId);
                return;
            }

            playerHp = Mathf.Max(1, GameManager.I.Save.hp);
            playerAtk = cfg.player != null ? cfg.player.atk : 6;
            playerDef = cfg.player != null ? cfg.player.def : 2;
            enemyHp = cfg.enemy.hp;
            turn = 0;
            over = false;

            if (attackButton != null) attackButton.onClick.AddListener(OnAttack);
            if (defendButton != null) defendButton.onClick.AddListener(OnDefend);
            if (leaveButton != null)
            {
                leaveButton.onClick.AddListener(OnLeave);
                leaveButton.gameObject.SetActive(false);
            }

            Append("A wild " + cfg.name + " appears!");
            Refresh();
        }

        // ---------------- 玩家行动 ----------------

        private void OnAttack()
        {
            if (over || cfg == null) return;

            int dmg = Mathf.Max(1, playerAtk - cfg.enemy.def);
            enemyHp -= dmg;
            Append("You attack: -" + dmg);

            if (enemyHp <= 0) { enemyHp = 0; Win(); return; }

            EnemyTurn(false);
        }

        private void OnDefend()
        {
            if (over || cfg == null) return;
            Append("You defend.");
            EnemyTurn(true);
        }

        private void EnemyTurn(bool playerDefending)
        {
            turn++;

            string action = "attack";
            if (cfg.enemyPattern != null && cfg.enemyPattern.Count > 0)
                action = cfg.enemyPattern[(turn - 1) % cfg.enemyPattern.Count];

            if (action == "defend")
            {
                Append(cfg.name + " defends.");
            }
            else
            {
                int dmg = Mathf.Max(1, cfg.enemy.atk - playerDef);
                if (playerDefending) dmg = Mathf.Max(1, dmg / 2);
                playerHp -= dmg;
                Append(cfg.name + " attacks: -" + dmg);
            }

            if (playerHp <= 0) { playerHp = 0; Lose(); return; }

            Refresh();
        }

        // ---------------- 结算 ----------------

        private void Win()
        {
            over = true;
            GameManager.I.SetFlag(cfg.winFlag);
            GameManager.I.Save.exp += 30;
            GameManager.I.Save.hp = playerHp;
            GameManager.I.SaveNow();

            Append("Victory!  EXP +30");
            EndTurnButtons();
        }

        private void Lose()
        {
            over = true;
            GameManager.I.Save.hp = 20;      // W2 简化：失败不惩罚，回满血
            GameManager.I.SaveNow();

            Append("Defeat...");
            EndTurnButtons();
        }

        private void EndTurnButtons()
        {
            if (attackButton != null) attackButton.interactable = false;
            if (defendButton != null) defendButton.interactable = false;
            if (leaveButton != null) leaveButton.gameObject.SetActive(true);
            Refresh();
        }

        private void OnLeave()
        {
            string back = (GameManager.I != null && !string.IsNullOrEmpty(GameManager.I.Save.sceneName))
                ? GameManager.I.Save.sceneName
                : SceneLoader.Town;
            SceneLoader.Go(back);
        }

        // ---------------- 显示 ----------------

        private void Append(string line)
        {
            log.AppendLine(line);
            // 只留最近 6 行，避免文字框爆掉
            string[] all = log.ToString().Split('\n');
            if (all.Length > 8)
            {
                log.Length = 0;
                for (int i = all.Length - 6; i < all.Length; i++)
                {
                    if (string.IsNullOrEmpty(all[i])) continue;
                    log.AppendLine(all[i]);
                }
            }
        }

        private void Refresh()
        {
            if (infoText == null) return;

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("YOU  HP " + playerHp);
            sb.AppendLine("ENEMY " + cfg.name + "  HP " + enemyHp);
            sb.AppendLine("turn " + turn);
            sb.AppendLine();
            sb.Append(log.ToString());
            infoText.text = sb.ToString();
        }
    }
}

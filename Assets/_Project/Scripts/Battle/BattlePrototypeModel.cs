using System;
using System.Collections.Generic;
using System.Linq;

namespace RPG.Battle
{
    public enum BattleAction { Attack, Defend, HeavyStrike, GuardAlly, StaffSweep, PreciseShot, HealthPotion, PowerPotion }
    public sealed class Combatant
    {
        public string Name; public bool Enemy, Rear, Elite; public int MaxHP, HP, MaxPP, PP, Attack, Defense, Speed;
        public bool Guarding; public Combatant ProtectedBy; public int BreakTurns;
        public bool Alive => HP > 0;
        public Combatant(string name, bool enemy, bool rear, int hp, int pp, int attack, int defense, int speed, bool elite=false)
        { Name=name; Enemy=enemy; Rear=rear; MaxHP=HP=hp; MaxPP=PP=pp; Attack=attack; Defense=defense; Speed=speed; Elite=elite; }
    }
    public sealed class BattlePrototypeModel
    {
        public readonly List<Combatant> Allies = new List<Combatant>(), Enemies = new List<Combatant>();
        public readonly List<string> Log = new List<string>();
        readonly List<Combatant> order = new List<Combatant>();
        int index; public int Round{get;private set;} public int HealthPotions{get;private set;}=3; public int PowerPotions{get;private set;}=2;
        public Combatant Active {get;private set;} public bool Finished => Allies.All(x=>!x.Alive)||Enemies.All(x=>!x.Alive); public bool Victory=>Enemies.All(x=>!x.Alive);
        public BattlePrototypeModel(bool solo=false,bool elite=true)
        {
            Allies.Add(new Combatant("迦尔",false,false,65,12,15,5,10));
            if(!solo){Allies.Add(new Combatant("苇岚",false,false,72,12,10,8,8));Allies.Add(new Combatant("维柯（远程测试定位）",false,true,48,14,13,3,12));}
            Enemies.Add(new Combatant("山兽",true,false,solo?37:42,0,solo?11:13,3,7));
            if(!solo)Enemies.Add(new Combatant("山兽斥候",true,false,34,0,11,2,11));
            if(!solo&&elite)Enemies.Add(new Combatant("精英山兽",true,true,86,0,19,5,6,true));
            BeginRound();Advance();
        }
        void Add(string s){Log.Add(s);if(Log.Count>15)Log.RemoveAt(0);}
        void BeginRound(){Round++;order.Clear();order.AddRange(Allies.Concat(Enemies).Where(x=>x.Alive).OrderByDescending(x=>x.Speed));index=0;Add("第 "+Round+" 回合");}
        public string EnemyIntent(Combatant e){var t=EnemyTarget(e);return !e.Alive?"已倒下":e.Elite&&Round%2==0?"重扑 → "+t?.Name:"扑击 → "+t?.Name;}
        Combatant EnemyTarget(Combatant e){var live=Allies.Where(x=>x.Alive);if(e.Elite&&Round%2==0)return live.OrderBy(x=>x.HP).FirstOrDefault();return live.OrderBy(x=>x.Rear).ThenBy(x=>x.HP).FirstOrDefault();}
        public IReadOnlyList<Combatant> TurnOrder=>order.Skip(Math.Max(0,index-1)).Where(x=>x.Alive).ToList();
        void Advance(){while(!Finished){if(index>=order.Count)BeginRound();var a=order[index++];if(!a.Alive)continue;a.Guarding=false;foreach(var ally in Allies)if(ally.ProtectedBy==a)ally.ProtectedBy=null;if(a.BreakTurns>0){a.BreakTurns--;Add(a.Name+" 被打断，失去行动");continue;}if(!a.Enemy){Active=a;return;}var target=EnemyTarget(a);if(target!=null)Hit(a,target,a.Elite&&Round%2==0?1.65f:1f); }Active=null;Add(Victory?"战斗胜利！":"战斗失败。可重新挑战。");}
        void Hit(Combatant a, Combatant t,float multi){if(t.ProtectedBy!=null&&t.ProtectedBy.Alive){Add(t.ProtectedBy.Name+" 掩护 "+t.Name);t=t.ProtectedBy;}int damage=Math.Max(1,(int)Math.Round(a.Attack*multi)-t.Defense);if(t.Guarding)damage=Math.Max(1,(damage+1)/2);t.HP=Math.Max(0,t.HP-damage);Add(a.Name+" 攻击 "+t.Name+"，"+damage+" 伤害"+(t.Alive?"":"，倒下"));}
        public int Cost(BattleAction a)=>a==BattleAction.HeavyStrike?3:a==BattleAction.GuardAlly?3:a==BattleAction.StaffSweep?4:a==BattleAction.PreciseShot?3:0;
        public IEnumerable<BattleAction> Actions(){if(Active==null)yield break;yield return BattleAction.Attack;yield return BattleAction.Defend;if(Active==Allies[0])yield return BattleAction.HeavyStrike;else if(Active.Name=="苇岚"){yield return BattleAction.GuardAlly;yield return BattleAction.StaffSweep;}else yield return BattleAction.PreciseShot;yield return BattleAction.HealthPotion;yield return BattleAction.PowerPotion;}
        public bool CanUse(BattleAction a,Combatant t){if(Finished||Active==null||!Actions().Contains(a)||Active.PP<Cost(a))return false;if(a==BattleAction.Defend)return true;if(t==null||!t.Alive)return false;if(a==BattleAction.HealthPotion)return !t.Enemy&&HealthPotions>0&&t.HP<t.MaxHP;if(a==BattleAction.PowerPotion)return !t.Enemy&&PowerPotions>0&&t.PP<t.MaxPP;if(a==BattleAction.GuardAlly)return !t.Enemy&&t!=Active;if(!t.Enemy)return false;return Active.Rear||!t.Rear||!Enemies.Any(x=>x.Alive&&!x.Rear);}
        public bool Act(BattleAction a,Combatant t){if(!CanUse(a,t))return false;var c=Active;c.PP-=Cost(a);switch(a){case BattleAction.Attack:Hit(c,t,1);break;case BattleAction.HeavyStrike:Hit(c,t,1.85f);break;case BattleAction.PreciseShot:Hit(c,t,1.65f);break;case BattleAction.StaffSweep:Hit(c,t,1.15f);if(t.Alive){t.BreakTurns=1;Add(t.Name+" 的下次行动被打断");}break;case BattleAction.GuardAlly:t.ProtectedBy=c;c.Guarding=true;Add(c.Name+" 将护住 "+t.Name);break;case BattleAction.Defend:c.Guarding=true;Add(c.Name+" 防御");break;case BattleAction.HealthPotion:HealthPotions--;t.HP=Math.Min(t.MaxHP,t.HP+28);Add(t.Name+" 使用血药");break;case BattleAction.PowerPotion:PowerPotions--;t.PP=Math.Min(t.MaxPP,t.PP+8);Add(t.Name+" 使用蓝药");break;}Advance();return true;}
    }
}

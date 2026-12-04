using System;
using System.Linq;
using UnityEngine;

namespace BossRush {
    [Serializable] public sealed class HeroDefinition {
        public string id, name, color;
        public float hpStep, attackDamageStep, critChance, cooldownGenerate, attackSpeed, moveSpeed, killDamage;
        public int baseExp, expStep;
    }
    [Serializable] public sealed class BossDefinition {
        public int stage, visualId;
        public float health, attackDamage, attackSpeed, requireDefeatTime, healthStep, damageStep;
    }
    [Serializable] public sealed class BalanceDefinition {
        public string id;
        public float interval, duration, value;
    }
    [CreateAssetMenu(menuName = "Boss Rush/Game Database")]
    public sealed class GameDatabase : ScriptableObject {
        public HeroDefinition[] heroes;
        public BossDefinition[] bosses;
        public BalanceDefinition[] balance;
        public HeroDefinition Hero(string id) => heroes.First(h => h.id == id);
        public BalanceDefinition Balance(string id) => balance.First(b => b.id == id);
        public BossDefinition Boss(int stage) {
            stage = Mathf.Clamp(stage, 1, 40);
            var b = bosses[Mathf.Min(stage, 10) - 1];
            return new BossDefinition { stage = stage, visualId = b.visualId,
                health = b.health + Mathf.Max(0, stage - 10) * b.healthStep,
                attackDamage = b.attackDamage + Mathf.Max(0, stage - 10) * b.damageStep,
                attackSpeed = b.attackSpeed, requireDefeatTime = b.requireDefeatTime };
        }
    }
    [Serializable] public sealed class HeroInstance {
        public string uid, heroId;
        public int level = 1, xp;
    }
    public static class ProgressionRules {
        public static int RequiredXp(HeroDefinition hero, int level) => checked(hero.expStep * level);
        public static int SacrificeXp(HeroDefinition hero, HeroInstance source) {
            long spent = (long)hero.expStep * source.level * (source.level - 1) / 2 + source.xp;
            return checked((int)(spent / 2 + hero.baseExp));
        }
        public static void AddXp(HeroDefinition definition, HeroInstance target, int xp) {
            if (xp < 0) throw new ArgumentOutOfRangeException(nameof(xp));
            target.xp = checked(target.xp + xp);
            while (target.level < 100 && target.xp >= RequiredXp(definition, target.level)) {
                target.xp -= RequiredXp(definition, target.level);
                target.level++;
            }
        }
        public static float Damage(float attack, float critChance, float roll) => attack * (roll < critChance ? 2 : 1);
    }
}

using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;

namespace BossRush {
    [Serializable] public sealed class HeroDefinition {
        public string id, name, color;
        public float hpStep, attackDamageStep, critChance, cooldownGenerate, attackSpeed, moveSpeed, killDamage;
        public int baseExp, expStep, level;
    }
    [Serializable] public sealed class BossDefinition {
        public int stage, visualId;
        public float health, attackDamage, attackSpeed, requireDefeatTime, healthStep, damageStep;
    }
    [Serializable] public sealed class BalanceDefinition {
        public string id;
        public float interval, duration, value;
    }
    [Serializable] public sealed class BossVisualDefinition {
        public int id;
        public string prefab, shape, color;
    }
    [CreateAssetMenu(menuName = "Boss Rush/Game Database")]
    public sealed class GameDatabase : ScriptableObject {
        public HeroDefinition[] heroes;
        public BossDefinition[] bosses;
        public BalanceDefinition[] balance;
        public BossVisualDefinition[] visuals;
        private Dictionary<string, BalanceDefinition> _balance;
        private void OnEnable() { _balance = null; }
        public void RebuildLookups() { _balance = balance.ToDictionary(b => b.id); }
        public HeroDefinition Hero(string id) => heroes.First(h => h.id == id);
        public BalanceDefinition Balance(string id) {
            if (_balance == null) RebuildLookups();
            if (!_balance.TryGetValue(id, out var value)) throw new InvalidOperationException("Missing CSV setting: " + id);
            return value;
        }
        public float Value(string id) => Balance(id).value;
        public int Int(string id) => checked((int)Value(id));
        public BossVisualDefinition Visual(int id) => visuals.First(v => v.id == id);
        public BossDefinition Boss(int stage) {
            stage = Mathf.Clamp(stage, 1, Int("stage_count"));
            int authoredCount = bosses.Length;
            var b = bosses[Mathf.Min(stage, authoredCount) - 1];
            return new BossDefinition { stage = stage, visualId = b.visualId,
                health = b.health + Mathf.Max(0, stage - authoredCount) * b.healthStep,
                attackDamage = b.attackDamage + Mathf.Max(0, stage - authoredCount) * b.damageStep,
                attackSpeed = b.attackSpeed, requireDefeatTime = b.requireDefeatTime };
        }
    }
    [Serializable] public sealed class HeroInstance {
        public string uid, heroId;
        public int level = 1, xp;
    }
    public static class ProgressionRules {
        public static int RequiredXp(HeroDefinition hero, int level) => hero.expStep;
        public static int SacrificeXp(HeroDefinition hero, HeroInstance source) {
            long spent = (long)hero.expStep * (source.level - 1);
            return checked((int)(spent / 2 + hero.baseExp));
        }
        public static void AddXp(HeroDefinition definition, HeroInstance target, int xp, int maxLevel = int.MaxValue) {
            if (xp < 0) throw new ArgumentOutOfRangeException(nameof(xp));
            if (definition.expStep <= 0) throw new ArgumentException("Exp Step must be positive.");
            target.xp = checked(target.xp + xp);
            while (target.level < maxLevel && target.xp >= RequiredXp(definition, target.level)) {
                target.xp -= RequiredXp(definition, target.level);
                target.level++;
            }
        }
        public static float Damage(float attack, float critChance, float roll) => attack * (roll < critChance ? 2 : 1);
    }
}

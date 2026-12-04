using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace BossRush.Tests {
    public sealed class GameRulesTests {
        [Test] public void CritDoublesAttackOnlyBelowChance() {
            Assert.AreEqual(20, ProgressionRules.Damage(10, .2f, .1f));
            Assert.AreEqual(10, ProgressionRules.Damage(10, .2f, .2f));
        }
        [Test] public void SacrificeIncludesPreviouslySpentAndUnspentExperience() {
            var data = new HeroDefinition { baseExp = 40, expStep = 60 };
            Assert.AreEqual(40, ProgressionRules.SacrificeXp(data, new HeroInstance()));
            Assert.AreEqual(140, ProgressionRules.SacrificeXp(data, new HeroInstance { level = 3, xp = 20 }));
        }
        [Test] public void UpgradeCarriesRemainderAcrossSeveralLevels() {
            var hero = new HeroInstance();
            ProgressionRules.AddXp(new HeroDefinition { expStep = 60 }, hero, 200);
            Assert.AreEqual(3, hero.level); Assert.AreEqual(20, hero.xp);
        }
        [Test] public void NegativeExperienceCannotDowngradeHero() {
            Assert.Throws<ArgumentOutOfRangeException>(() => ProgressionRules.AddXp(new HeroDefinition { expStep = 60 }, new HeroInstance(), -1));
        }
        [Test] public void CsvDatabaseContainsSixHeroesTenAuthoredBossesAndFortyStages() {
            var db = Resources.Load<GameDatabase>("GameDatabase");
            Assert.NotNull(db); Assert.AreEqual(6, db.heroes.Length); Assert.AreEqual(10, db.bosses.Length);
            Assert.AreEqual(db.bosses[9].health + 30 * db.bosses[9].healthStep, db.Boss(40).health);
            Assert.AreEqual(db.bosses[9].attackDamage + 30 * db.bosses[9].damageStep, db.Boss(40).attackDamage);
            Assert.AreEqual(db.Boss(40).health, db.Boss(41).health);
            foreach (var hero in db.heroes) { Assert.Greater(hero.hpStep, 0); Assert.Greater(hero.cooldownGenerate, 0); Assert.Greater(hero.attackSpeed, 0); }
        }
        [Test] public void SaveRecoversLastValidBackupWhenPrimaryIsCorrupt() {
            var db = Resources.Load<GameDatabase>("GameDatabase");
            string folder = Path.Combine(Application.temporaryCachePath, "BossRushTest-" + Guid.NewGuid().ToString("N"));
            try {
                var save = new LocalSave(folder); var data = save.Load(db); data.coins = 123; save.Write(data);
                data.coins = 456; save.Write(data);
                File.WriteAllText(Path.Combine(folder, "boss-rush-save.json"), "broken");
                Assert.AreEqual(123, save.Load(db).coins);
            } finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace BossRush {
    [Serializable] public sealed class SaveData {
        public int version = 2, stage = 1, coins;
        public List<HeroInstance> heroes = new();
        public List<string> equipped = new();
    }
    public sealed class LocalSave {
        private readonly string _path;
        public LocalSave(string directory) { _path = Path.Combine(directory, "boss-rush-save.json"); }
        public SaveData Load(GameDatabase database) {
            foreach (string path in new[] { _path, _path + ".bak" }) {
                try {
                    if (!File.Exists(path)) continue;
                    return Decode(File.ReadAllText(path), database);
                } catch (Exception e) when (e is IOException || e is ArgumentException || e is InvalidDataException) { }
            }
            var fresh = new SaveData { coins = database.Int("starter_coins") };
            for (int i = 0; i < database.Int("starter_heroes"); i++) {
                var definition = database.heroes[i % database.heroes.Length];
                var hero = new HeroInstance { uid = Guid.NewGuid().ToString("N"), heroId = definition.id, level = definition.level };
                fresh.heroes.Add(hero);
                if (i < database.Int("max_squad")) fresh.equipped.Add(hero.uid);
            }
            return fresh;
        }
        public void Write(SaveData data) {
            Directory.CreateDirectory(Path.GetDirectoryName(_path));
            string temp = _path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(data, true));
            if (File.Exists(_path)) File.Replace(temp, _path, _path + ".bak");
            else File.Move(temp, _path);
        }
        public static SaveData Decode(string json, GameDatabase database) {
            var data = JsonUtility.FromJson<SaveData>(json);
            Validate(data, database);
            if (data.version == 1) {
                foreach (var hero in data.heroes) {
                    var definition = database.Hero(hero.heroId);
                    int invested = checked((int)((long)definition.expStep * hero.level * (hero.level - 1) / 2 + hero.xp));
                    hero.level = 1; hero.xp = 0;
                    ProgressionRules.AddXp(definition, hero, invested, database.Int("max_level"));
                }
                data.version = 2;
            }
            return data;
        }
        private static void Validate(SaveData data, GameDatabase database) {
            if (data == null || (data.version != 1 && data.version != 2) || data.heroes == null || data.equipped == null ||
                data.heroes.Count == 0 || data.heroes.Count > database.Int("inventory_limit") || data.coins < 0 || data.stage < 1 || data.stage > database.Int("stage_count"))
                throw new InvalidDataException("Invalid local save.");
            var ids = new HashSet<string>();
            foreach (var h in data.heroes) {
                if (h == null || string.IsNullOrEmpty(h.uid) || !ids.Add(h.uid) || h.level < 1 || h.level > database.Int("max_level") || h.xp < 0 ||
                    !database.heroes.Any(d => d.id == h.heroId)) throw new InvalidDataException("Invalid hero.");
                long threshold = (long)database.Hero(h.heroId).expStep * (data.version == 1 ? h.level : 1);
                if (h.level < database.Int("max_level") && h.xp >= threshold) throw new InvalidDataException("Invalid hero XP.");
            }
            if (data.equipped.Count > database.Int("max_squad") || data.equipped.Distinct().Count() != data.equipped.Count ||
                data.equipped.Any(id => !ids.Contains(id))) throw new InvalidDataException("Invalid squad.");
        }
    }
}

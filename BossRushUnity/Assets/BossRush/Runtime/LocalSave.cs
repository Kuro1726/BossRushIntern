using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace BossRush {
    [Serializable] public sealed class SaveData {
        public int version = 1, stage = 1, coins = 300;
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
                    var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                    Validate(data, database);
                    return data;
                } catch (Exception e) when (e is IOException || e is ArgumentException || e is InvalidDataException) { }
            }
            var fresh = new SaveData();
            for (int i = 0; i < 8; i++) {
                var hero = new HeroInstance { uid = Guid.NewGuid().ToString("N"), heroId = database.heroes[i % database.heroes.Length].id };
                fresh.heroes.Add(hero);
                if (i < 5) fresh.equipped.Add(hero.uid);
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
        private static void Validate(SaveData data, GameDatabase database) {
            if (data == null || data.version != 1 || data.heroes == null || data.equipped == null ||
                data.heroes.Count == 0 || data.heroes.Count > 500 || data.coins < 0 || data.stage < 1 || data.stage > 40)
                throw new InvalidDataException("Invalid local save.");
            var ids = new HashSet<string>();
            foreach (var h in data.heroes) {
                if (h == null || string.IsNullOrEmpty(h.uid) || !ids.Add(h.uid) || h.level < 1 || h.level > 100 || h.xp < 0 ||
                    !database.heroes.Any(d => d.id == h.heroId)) throw new InvalidDataException("Invalid hero.");
            }
            if (data.equipped.Count > 5 || data.equipped.Distinct().Count() != data.equipped.Count ||
                data.equipped.Any(id => !ids.Contains(id))) throw new InvalidDataException("Invalid squad.");
        }
    }
}

using System;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine;
using ZBase.Foundation.PubSub;
using ZBase.UnityScreenNavigator.Core.Screens;
using ZBase.UnityScreenNavigator.Core;
using ZBase.UnityScreenNavigator.Core.Windows;

namespace BossRush {
    public sealed class GameApp : MonoBehaviour {
        [SerializeField] private BattleSimulation _battle;
        [SerializeField] private ScreenContainer _screens;
        [SerializeField] private WindowContainerManager _windowManager;
        [SerializeField] private UnityScreenNavigatorSettings _navigatorSettings;
        [SerializeField] private GamePreview _preview;
        public GamePreview Preview => _preview;
        public string SelectedHeroId { get; set; }
        private LocalSave _save;
        private ISubscription _ended;
        private bool _navigating;
        private SaveData _pendingCloud;
        public FirebaseCloud Cloud { get; private set; }
        public bool HasPendingCloud => _pendingCloud != null;
        public static GameApp Instance { get; private set; }
        public readonly Messenger Bus = new();
        public GameDatabase Database { get; private set; }
        public SaveData State { get; private set; }
        public bool LastWon { get; private set; }
        public bool Ready { get; private set; }
        public string Status { get; private set; } = "Choose your squad. Break the siege.";
        public BattleSimulation Battle => _battle;
        private async void Start() {
            Instance = this;
            Database = Resources.Load<GameDatabase>("GameDatabase");
            Application.targetFrameRate = Database.Int("target_fps");
            _save = new LocalSave(Environment.GetEnvironmentVariable("BOSSRUSH_SAVE_DIRECTORY") ?? Application.persistentDataPath);
            State = _save.Load(Database);
            SelectedHeroId = State.heroes[0].uid;
            Cloud = new FirebaseCloud();
            UnityScreenNavigatorSettings.DefaultSettings = _navigatorSettings;
            _screens.Initialize(new WindowContainerConfig { name = "MainScreens", containerType = WindowContainerType.Screen }, _windowManager, _navigatorSettings);
            _ended = Bus.MessageSubscriber.Subscribe<BattleEnded>(OnBattleEnded);
            await _battle.Initialize(Database, Bus);
            await Show("Home");
            Ready = true;
        }
        public async UniTask Show(string screen) {
            if (_navigating) return;
            _navigating = true;
            try { await _screens.PushAsync(new ScreenOptions("Screens/" + screen, playAnimation: false, loadAsync: false, stack: false)); }
            finally { _navigating = false; }
        }
        public void Open(string screen) { Show(screen).Forget(); }
        public async void Play() {
            if (_navigating || _battle.Running) return;
            var squad = State.equipped.Select(id => State.heroes.First(h => h.uid == id)).ToArray();
            if (squad.Length == 0) { Status = "Equip at least one hero first."; Open("Roster"); return; }
            await Show("Battle");
            _battle.Begin(Database.Boss(State.stage), squad);
        }
        public void ToggleEquip(string uid) {
            if (State.equipped.Contains(uid)) State.equipped.Remove(uid);
            else if (State.equipped.Count < Database.Int("max_squad")) State.equipped.Add(uid);
            else { Status = "Five slots filled. Unequip a hero first."; return; }
            Persist();
        }
        public bool Upgrade(string targetId, string materialId) {
            var target = State.heroes.FirstOrDefault(h => h.uid == targetId);
            var material = State.heroes.FirstOrDefault(h => h.uid == materialId);
            if (target == null || material == null || target == material || State.equipped.Contains(materialId) || target.level >= Database.Int("max_level")) {
                Status = "Choose another unequipped hero as material."; return false;
            }
            int xp = ProgressionRules.SacrificeXp(Database.Hero(material.heroId), material);
            ProgressionRules.AddXp(Database.Hero(target.heroId), target, xp, Database.Int("max_level"));
            State.heroes.Remove(material);
            Status = $"Upgrade complete: +{xp} XP.";
            Persist(); return true;
        }
        public void Recruit() {
            int cost = (int)Database.Balance("recruit").value;
            if (State.coins < cost || State.heroes.Count >= Database.Int("inventory_limit")) { Status = "Not enough coins, or roster is full."; return; }
            State.coins -= cost;
            var definition = Database.heroes[UnityEngine.Random.Range(0, Database.heroes.Length)];
            State.heroes.Add(new HeroInstance { uid = Guid.NewGuid().ToString("N"), heroId = definition.id, level = definition.level });
            Status = "Recruited " + definition.name + "."; Persist();
        }
        public void Abandon() { _battle.Stop(); Open("Home"); }
        public void GoHome() { _battle.Stop(); Open("Home"); }
        public void Continue() { _battle.Stop(); Play(); }
        public void Persist() {
            try { _save.Write(State); }
            catch (Exception e) { Status = "Could not save locally: " + e.Message; }
        }
        public async UniTask LoadCloud() {
            _pendingCloud = null;
            string payload = await Cloud.Load();
            if (payload == null) return;
            try { _pendingCloud = LocalSave.Decode(payload, Database); }
            catch (Exception) { Status = "Cloud data is invalid. Local progress was kept."; }
        }
        public void ApplyCloud() {
            if (_pendingCloud == null || Cloud.Busy || !Cloud.SignedIn) return;
            try {
                _save.Write(_pendingCloud);
                State = _pendingCloud; _pendingCloud = null;
                SelectedHeroId = State.heroes[0].uid;
                Status = "Cloud progress loaded. The previous local save is backed up.";
                Cloud.CompleteLoad(true);
            } catch (Exception) { Status = "Could not store cloud progress locally. Current progress was kept."; }
        }
        public void CancelCloud() { _pendingCloud = null; Cloud.CompleteLoad(false); }
        public void Logout() { _pendingCloud = null; Cloud.Logout(); }
        private void OnBattleEnded(BattleEnded result) {
            LastWon = result.won;
            if (result.won) { State.coins += (int)Database.Balance("victory_reward").value; State.stage = Mathf.Min(Database.Int("stage_count"), State.stage + 1); }
            Persist(); Open("Result");
        }
        private void OnApplicationQuit() { if (State != null) Persist(); }
        private void OnDestroy() { Cloud?.Dispose(); _ended?.Dispose(); if (Instance == this) Instance = null; }
    }
}

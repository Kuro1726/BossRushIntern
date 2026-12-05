using System;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using ZBase.Foundation.PubSub;
using ZBase.UnityScreenNavigator.Core.Screens;

namespace BossRush {
    public sealed class GameScreen : ZBase.UnityScreenNavigator.Core.Screens.Screen {
        [SerializeField] private string _kind;
        [SerializeField] private Text[] _labels;
        [SerializeField] private Button[] _buttons;
        [SerializeField] private Button[] _navigation;
        [SerializeField] private Image[] _bars;
        private ISubscription _snapshot;
        private bool _bound;
        private int _page;
        private string _upgradeTarget;
        public void Configure(string kind, Text[] labels, Button[] buttons, Button[] navigation, Image[] bars) {
            _kind = kind; _labels = labels; _buttons = buttons; _navigation = navigation; _bars = bars;
        }
        public override UniTask Initialize(Memory<object> args) {
            if (!_bound) { Bind(); _bound = true; }
            Refresh();
            return UniTask.CompletedTask;
        }
        public override void DidPushEnter(Memory<object> args) { Refresh(); }
        private void Bind() {
            var app = GameApp.Instance;
            string[] destinations = { "Home", "Roster", "Recruit", "Settings" };
            for (int i = 0; i < _navigation.Length; i++) {
                string destination = destinations[i];
                _navigation[i].onClick.AddListener(() => app.Open(destination));
            }
            switch (_kind) {
                case "Home": _buttons[0].onClick.AddListener(app.Play); break;
                case "Roster":
                    for (int i = 0; i < 10; i++) {
                        int slot = i;
                        _buttons[i * 2].onClick.AddListener(() => {
                            var hero = HeroAt(slot); if (hero == null) return;
                            app.ToggleEquip(hero.uid); Refresh();
                        });
                        _buttons[i * 2 + 1].onClick.AddListener(() => {
                            var hero = HeroAt(slot); if (hero == null) return;
                            if (_upgradeTarget == null) { _upgradeTarget = hero.uid; app.SelectedHeroId = hero.uid; }
                            else if (hero.uid == _upgradeTarget) _upgradeTarget = null;
                            else if (app.Upgrade(_upgradeTarget, hero.uid)) _upgradeTarget = null;
                            Refresh();
                        });
                    }
                    _buttons[20].onClick.AddListener(() => { _page = Mathf.Max(0, _page - 1); Refresh(); });
                    _buttons[21].onClick.AddListener(() => { _page = Mathf.Min((app.State.heroes.Count - 1) / 10, _page + 1); Refresh(); });
                    for (int i = 0; i < 10; i++) {
                        int slot = i;
                        _buttons[22 + i].onClick.AddListener(() => { var hero = HeroAt(slot); if (hero != null) app.SelectedHeroId = hero.uid; Refresh(); });
                    }
                    break;
                case "Recruit": _buttons[0].onClick.AddListener(() => { app.Recruit(); Refresh(); }); break;
                case "Settings":
                    _buttons[0].onClick.AddListener(() => { app.Persist(); Refresh(); });
                    _buttons[1].onClick.AddListener(() => { AudioListener.volume = AudioListener.volume > 0 ? 0 : 1; Refresh(); });
                    _buttons[2].onClick.AddListener(() => { app.Cloud.Login().Forget(); });
                    _buttons[3].onClick.AddListener(() => { app.Logout(); Refresh(); });
                    _buttons[4].onClick.AddListener(() => { SaveCloud().Forget(); });
                    _buttons[5].onClick.AddListener(() => { LoadCloud().Forget(); });
                    _buttons[6].onClick.AddListener(() => { app.ApplyCloud(); Refresh(); });
                    _buttons[7].onClick.AddListener(() => { app.CancelCloud(); Refresh(); });
                    _buttons[8].onClick.AddListener(app.Cloud.CancelLogin);
                    app.Cloud.Changed += Refresh;
                    break;
                case "Battle":
                    _buttons[0].onClick.AddListener(app.Abandon);
                    _snapshot = app.Bus.MessageSubscriber.Subscribe<BattleSnapshot>(OnSnapshot);
                    break;
                case "Result":
                    _buttons[0].onClick.AddListener(app.Continue);
                    _buttons[1].onClick.AddListener(app.GoHome);
                    break;
            }
        }
        private HeroInstance HeroAt(int slot) {
            var list = GameApp.Instance.State.heroes;
            int index = _page * 10 + slot;
            return index < list.Count ? list[index] : null;
        }
        public void Refresh() {
            var app = GameApp.Instance;
            if (app == null || app.State == null) return;
            switch (_kind) {
                case "Home":
                    var boss = app.Database.Boss(app.State.stage);
                    app.Preview.ShowBoss(boss.visualId);
                    _labels[0].text = $"STAGE {app.State.stage:00} / {app.Database.Int("stage_count")}     •     {app.State.coins} COINS";
                    _labels[1].text = $"Boss: {boss.health:0} HP • {boss.attackDamage:0} ATK • {boss.requireDefeatTime:0}s\n{app.Status}";
                    for (int i = 0; i < 5; i++) {
                        var hero = i < app.State.equipped.Count ? app.State.heroes.First(h => h.uid == app.State.equipped[i]) : null;
                        _labels[i + 2].text = hero == null ? "EMPTY SLOT" : $"{app.Database.Hero(hero.heroId).name}\nLEVEL {hero.level}";
                    }
                    _buttons[0].interactable = app.State.equipped.Count > 0;
                    break;
                case "Roster":
                    _page = Mathf.Clamp(_page, 0, (app.State.heroes.Count - 1) / 10);
                    for (int i = 0; i < 10; i++) {
                        var hero = HeroAt(i);
                        _labels[i].transform.parent.gameObject.SetActive(hero != null);
                        if (hero == null) continue;
                        var data = app.Database.Hero(hero.heroId);
                        bool equipped = app.State.equipped.Contains(hero.uid);
                        _labels[i].text = $"{data.name}  •  Lv {hero.level}\nHP {data.hpStep * hero.level:0}  ATK {data.attackDamageStep * hero.level:0}\nXP {hero.xp}/{ProgressionRules.RequiredXp(data, hero.level)}";
                        _buttons[i * 2].GetComponentInChildren<Text>().text = equipped ? "UNEQUIP" : "EQUIP";
                        _buttons[i * 2 + 1].GetComponentInChildren<Text>().text = _upgradeTarget == null ? "UPGRADE" : _upgradeTarget == hero.uid ? "CANCEL" : "USE AS XP";
                        _buttons[i * 2 + 1].interactable = _upgradeTarget == null || _upgradeTarget == hero.uid || !equipped;
                    }
                    _labels[10].text = _upgradeTarget == null ? $"{app.State.equipped.Count}/5 EQUIPPED    •    PAGE {_page + 1}    •    {app.Status}" : "Select USE AS XP on another unequipped hero. It will be consumed.";
                    _buttons[20].interactable = _page > 0;
                    _buttons[21].interactable = (_page + 1) * 10 < app.State.heroes.Count;
                    var selected = app.State.heroes.FirstOrDefault(h => h.uid == app.SelectedHeroId) ?? app.State.heroes[0];
                    app.SelectedHeroId = selected.uid;
                    var stats = app.Database.Hero(selected.heroId); app.Preview.ShowHero(stats);
                    _labels[11].text = $"{stats.name} • LEVEL {selected.level}\nHP {stats.hpStep * selected.level:0} (+{stats.hpStep}/Lv)\nATK {stats.attackDamageStep * selected.level:0} (+{stats.attackDamageStep}/Lv)\nCRIT {stats.critChance:P0}\nSPAWN {stats.cooldownGenerate:0.##}s\nATTACKS {stats.attackSpeed:0.##}/s\nMOVE {stats.moveSpeed:0.##}/s\nCONTACT {stats.killDamage:0}\nBASE XP {stats.baseExp} • STEP {stats.expStep}\nXP {selected.xp}/{stats.expStep}";
                    break;
                case "Recruit":
                    _labels[0].text = $"{app.State.coins} COINS  •  COST {(int)app.Database.Balance("recruit").value}";
                    _labels[1].text = app.Status;
                    _buttons[0].interactable = app.State.coins >= app.Database.Balance("recruit").value && app.State.heroes.Count < app.Database.Int("inventory_limit");
                    break;
                case "Settings":
                    var cloud = app.Cloud;
                    _labels[0].text = "USER ID: " + (cloud.UserId ?? "Guest (local only)") + "\n" + cloud.Status + "\n" + app.Status
                        + (app.HasPendingCloud ? "\nCloud save ready. CONFIRM LOAD replaces local progress; CANCEL keeps it." : "\nLocal progress saves automatically. Check LOAD CLOUD before uploading.");
                    _labels[1].text = AudioListener.volume > 0 ? "AUDIO ENABLED" : "AUDIO MUTED";
                    _buttons[2].interactable = !cloud.Busy && !cloud.SignedIn && cloud.Configured;
                    _buttons[3].interactable = !cloud.Busy && cloud.SignedIn;
                    _buttons[4].interactable = _buttons[5].interactable = !cloud.Busy && cloud.SignedIn && !app.HasPendingCloud;
                    _buttons[6].gameObject.SetActive(app.HasPendingCloud);
                    _buttons[7].gameObject.SetActive(app.HasPendingCloud);
                    _buttons[8].gameObject.SetActive(cloud.Busy && !cloud.SignedIn);
                    break;
                case "Battle":
                    _labels[0].text = "BOSS"; _labels[1].text = "PREPARING";
                    for (int i = 0; i < 5; i++) {
                        _labels[i + 3].text = i < app.State.equipped.Count ? app.Database.Hero(app.State.heroes.First(h => h.uid == app.State.equipped[i]).heroId).name : "EMPTY";
                    }
                    break;
                case "Result":
                    _labels[0].text = app.LastWon ? "BOSS DEFEATED" : "TIME RAN OUT";
                    _labels[1].text = app.LastWon ? $"+{app.Database.Balance("victory_reward").value:0} coins\nStage {app.State.stage:00} ready" : "Upgrade your heroes or try another squad.";
                    _buttons[0].GetComponentInChildren<Text>().text = app.LastWon ? "CONTINUE" : "TRY AGAIN";
                    break;
            }
        }
        private void OnSnapshot(BattleSnapshot value) {
            if (_kind != "Battle") return;
            _labels[0].text = $"BOSS   {value.hp:0} / {value.maxHp:0} HP";
            _labels[1].text = $"{Mathf.CeilToInt(value.remaining):00}s   •   {value.alive} UNITS";
            _labels[2].text = value.buff;
            _bars[0].fillAmount = value.hp / value.maxHp;
            for (int i = 0; i < 5; i++) {
                _bars[i + 1].fillAmount = i < value.cooldowns.Length ? value.cooldowns[i] : 0;
                var tower = _labels[i + 3].transform.parent as RectTransform;
                tower.gameObject.SetActive(i < value.cooldowns.Length);
                if (i >= value.cooldowns.Length) continue;
                RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,
                    GameApp.Instance.Battle.TowerScreenPosition(i), null, out var point);
                tower.anchoredPosition = point;
            }
        }
        private async UniTask SaveCloud() { await GameApp.Instance.Cloud.Save(JsonUtility.ToJson(GameApp.Instance.State)); Refresh(); }
        private async UniTask LoadCloud() { await GameApp.Instance.LoadCloud(); Refresh(); }
        protected override void OnDestroy() {
            if (_kind == "Settings" && GameApp.Instance?.Cloud != null) GameApp.Instance.Cloud.Changed -= Refresh;
            _snapshot?.Dispose(); base.OnDestroy();
        }
    }
}

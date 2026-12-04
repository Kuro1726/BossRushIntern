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
                            if (_upgradeTarget == null) _upgradeTarget = hero.uid;
                            else if (hero.uid == _upgradeTarget) _upgradeTarget = null;
                            else if (app.Upgrade(_upgradeTarget, hero.uid)) _upgradeTarget = null;
                            Refresh();
                        });
                    }
                    _buttons[20].onClick.AddListener(() => { _page = Mathf.Max(0, _page - 1); Refresh(); });
                    _buttons[21].onClick.AddListener(() => { _page = Mathf.Min((app.State.heroes.Count - 1) / 10, _page + 1); Refresh(); });
                    break;
                case "Recruit": _buttons[0].onClick.AddListener(() => { app.Recruit(); Refresh(); }); break;
                case "Settings":
                    _buttons[0].onClick.AddListener(() => { app.Persist(); Refresh(); });
                    _buttons[1].onClick.AddListener(() => { AudioListener.volume = AudioListener.volume > 0 ? 0 : 1; Refresh(); });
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
                    _labels[0].text = $"STAGE {app.State.stage:00} / 40     •     {app.State.coins} COINS";
                    _labels[1].text = app.Status;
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
                    break;
                case "Recruit":
                    _labels[0].text = $"{app.State.coins} COINS  •  COST {(int)app.Database.Balance("recruit").value}";
                    _labels[1].text = app.Status;
                    _buttons[0].interactable = app.State.coins >= app.Database.Balance("recruit").value && app.State.heroes.Count < 200;
                    break;
                case "Settings":
                    _labels[0].text = "LOCAL SAVE\nProgress saves automatically after squad changes, upgrades and battles.\n\nFIREBASE / LOGIN\nNot configured. A Firebase project is required for real cloud save and authentication.";
                    _labels[1].text = AudioListener.volume > 0 ? "AUDIO ENABLED" : "AUDIO MUTED";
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
            for (int i = 0; i < 5; i++) _bars[i + 1].fillAmount = i < value.cooldowns.Length ? value.cooldowns[i] : 0;
        }
        protected override void OnDestroy() { _snapshot?.Dispose(); base.OnDestroy(); }
    }
}

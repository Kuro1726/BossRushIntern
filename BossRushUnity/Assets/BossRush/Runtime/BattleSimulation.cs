using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using ZBase.Foundation.Pooling.UnityPools;
using ZBase.Foundation.PubSub;

namespace BossRush {
    public struct BattleSnapshot : IMessage {
        public float hp, maxHp, remaining;
        public int alive;
        public float[] cooldowns;
        public string buff;
    }
    public struct BattleEnded : IMessage { public bool won; }
    public sealed class BattleSimulation : MonoBehaviour {
        [SerializeField] private Transform _boss;
        [SerializeField] private Camera _camera;
        [SerializeField] private Transform[] _spawners;
        private readonly List<Unit> _units = new();
        private readonly List<Shot> _shots = new();
        private readonly List<FloatingDamage> _texts = new();
        private readonly List<Pickup> _pickups = new();
        private readonly Dictionary<string, GameObjectPool> _pools = new();
        private readonly Dictionary<GameObject, TextMesh> _textCache = new();
        private GameDatabase _database;
        private Messenger _bus;
        private BossDefinition _definition;
        private HeroInstance[] _squad;
        private float[] _spawnTimers;
        private float _remaining, _hp, _bossTimer, _buffTimer, _snapshotTimer;
        private float _attackBuff, _moveBuff, _silence;
        private bool _running;
        private int _epoch;
        private Transform _bossAnchor;
        private GameObject _bossVisual;
        private string _bossPool;
        public int ActiveVisualId { get; private set; } = -1;
        public Vector2 TowerScreenPosition(int slot) => _camera.WorldToScreenPoint(_spawners[slot].position + Vector3.up * 1.2f);
        public bool Running => _running;
        public float BossHp => _hp;
        public float Remaining => _remaining;
        private sealed class Unit {
            public GameObject go;
            public Transform hpBar;
            public HeroDefinition data;
            public float hp, maxHp, shotTimer, attack;
        }
        private sealed class Shot { public GameObject go; public float damage; }
        private sealed class FloatingDamage { public GameObject go; public float time; }
        private sealed class Pickup { public GameObject go; public string type; public float time; }

        public async UniTask Initialize(GameDatabase database, Messenger bus) {
            _database = database;
            _bus = bus;
            _bossAnchor = _boss;
            foreach (var kind in new[] { "Unit", "Shot", "Damage", "Buff" }) {
                var prefab = Resources.Load<GameObject>("Battle/" + kind);
                if (!prefab) throw new InvalidOperationException("Missing pooled prefab " + kind);
                var pool = new GameObjectPool(new GameObjectPrefab { Source = prefab, Parent = transform });
                _pools.Add(kind, pool);
                var warm = new List<GameObject>();
                int count = database.Int(kind == "Unit" ? "warm_units" : kind == "Shot" ? "warm_shots" : kind == "Damage" ? "warm_damage" : "warm_buffs");
                for (int i = 0; i < count; i++) {
                    var go = await pool.Rent();
                    go.SetActive(false);
                    if (kind == "Damage") _textCache.Add(go, go.GetComponent<TextMesh>());
                    warm.Add(go);
                }
                foreach (var go in warm) pool.Return(go);
            }
            foreach (var visual in database.visuals) {
                var prefab = Resources.Load<GameObject>(visual.prefab);
                if (!prefab) throw new InvalidOperationException("Missing boss visual " + visual.prefab);
                var pool = new GameObjectPool(new GameObjectPrefab { Source = prefab, Parent = transform });
                _pools.Add("Boss/" + visual.id, pool);
                var go = await pool.Rent(); go.SetActive(false); pool.Return(go);
            }
        }
        public void Begin(BossDefinition definition, HeroInstance[] squad) {
            Stop();
            _definition = definition;
            _squad = squad;
            _spawnTimers = new float[squad.Length];
            _hp = definition.health;
            _remaining = definition.requireDefeatTime;
            _bossTimer = 1 / definition.attackSpeed;
            _buffTimer = _database.Balance("attack_speed").interval;
            _attackBuff = _moveBuff = _silence = _snapshotTimer = 0;
            _bossPool = "Boss/" + _database.Visual(definition.visualId).id;
            // Boss pools are prewarmed, so Rent completes synchronously here.
            _bossVisual = _pools[_bossPool].Rent().GetAwaiter().GetResult();
            _boss = _bossVisual.transform;
            _boss.SetPositionAndRotation(_bossAnchor.position, Quaternion.identity);
            _bossVisual.SetActive(true);
            ActiveVisualId = definition.visualId;
            for (int i = 0; i < _spawners.Length; i++) _spawners[i].gameObject.SetActive(i < squad.Length);
            _running = true;
            PublishSnapshot();
        }
        public void Stop() {
            _running = false;
            _epoch++;
            if (_bossVisual) { _pools[_bossPool].Return(_bossVisual); _bossVisual = null; _boss = _bossAnchor; }
            ActiveVisualId = -1;
            foreach (var u in _units) _pools["Unit"].Return(u.go);
            foreach (var s in _shots) _pools["Shot"].Return(s.go);
            foreach (var t in _texts) _pools["Damage"].Return(t.go);
            foreach (var p in _pickups) _pools["Buff"].Return(p.go);
            _units.Clear(); _shots.Clear(); _texts.Clear(); _pickups.Clear();
        }
        private void Update() {
            if (!_running) return;
            // Deadline is checked before this frame's combat: damage after expiry cannot win.
            float dt = Mathf.Min(Time.deltaTime, _remaining);
            if (_remaining <= Time.deltaTime) { _remaining = 0; Finish(false); return; }
            _remaining -= dt;
            _attackBuff = Mathf.Max(0, _attackBuff - dt);
            _moveBuff = Mathf.Max(0, _moveBuff - dt);
            _silence = Mathf.Max(0, _silence - dt);
            for (int i = 0; i < _squad.Length; i++) {
                _spawnTimers[i] -= dt;
                if (_spawnTimers[i] > 0) continue;
                var data = _database.Hero(_squad[i].heroId);
                _spawnTimers[i] = data.cooldownGenerate;
                if (_units.Count < _database.Int("unit_limit")) SpawnUnit(i, _epoch).Forget();
            }
            for (int i = _units.Count - 1; i >= 0 && _running; i--) {
                var u = _units[i];
                u.go.transform.position = Vector3.MoveTowards(u.go.transform.position, new Vector3(0, .5f, 0),
                    u.data.moveSpeed * (_moveBuff > 0 ? _database.Balance("move_speed").value : 1) * dt);
                u.shotTimer -= dt;
                if (u.shotTimer <= 0) {
                    u.shotTimer = 1 / (u.data.attackSpeed * (_attackBuff > 0 ? _database.Balance("attack_speed").value : 1));
                    SpawnShot(u, _epoch).Forget();
                }
                if (Vector3.Distance(u.go.transform.position, _boss.position) < _database.Value("contact_radius")) {
                    float contactDamage = u.data.killDamage;
                    RemoveUnit(i);
                    HurtBoss(contactDamage);
                }
            }
            if (!_running) return;
            for (int i = _shots.Count - 1; i >= 0 && _running; i--) {
                var shot = _shots[i];
                shot.go.transform.position = Vector3.MoveTowards(shot.go.transform.position, _boss.position, dt * _database.Value("projectile_speed"));
                if (Vector3.Distance(shot.go.transform.position, _boss.position) >= _database.Value("projectile_hit_radius")) continue;
                _pools["Shot"].Return(shot.go);
                _shots.RemoveAt(i);
                HurtBoss(shot.damage);
            }
            if (!_running) return;
            if (_silence <= 0) {
                _bossTimer -= dt;
                if (_bossTimer <= 0) {
                    _bossTimer = 1 / _definition.attackSpeed;
                    for (int i = _units.Count - 1; i >= 0; i--) {
                        var u = _units[i];
                        if (u.go.transform.position.magnitude > _database.Value("boss_attack_radius")) continue;
                        u.hp -= _definition.attackDamage;
                        SpawnDamage(_definition.attackDamage, u.go.transform.position + Vector3.up, true, _epoch).Forget();
                        u.hpBar.parent.gameObject.SetActive(true);
                        u.hpBar.localScale = new Vector3(Mathf.Clamp01(u.hp / u.maxHp), 1, 1);
                        if (u.hp <= 0) RemoveUnit(i);
                    }
                }
            }
            _buffTimer -= dt;
            if (_buffTimer <= 0) { _buffTimer = _database.Balance("attack_speed").interval; if (_pickups.Count < _database.Int("buff_limit")) SpawnBuff(_epoch).Forget(); }
            UpdatePickups(dt);
            for (int i = _texts.Count - 1; i >= 0; i--) {
                var t = _texts[i];
                t.time -= dt;
                t.go.transform.position += Vector3.up * dt * _database.Value("damage_float_speed");
                if (t.time > 0) continue;
                _pools["Damage"].Return(t.go); _texts.RemoveAt(i);
            }
            _snapshotTimer -= dt;
            if (_snapshotTimer <= 0) { _snapshotTimer = _database.Value("snapshot_interval"); PublishSnapshot(); }
        }
        private async UniTask SpawnUnit(int slot, int epoch) {
            var go = await _pools["Unit"].Rent();
            if (!_running || epoch != _epoch) { _pools["Unit"].Return(go); return; }
            var hero = _squad[slot]; var data = _database.Hero(hero.heroId);
            float jitter = _database.Value("spawn_jitter");
            go.transform.position = _spawners[slot].position + new Vector3(UnityEngine.Random.Range(-jitter, jitter), .5f, 0);
            ColorUtility.TryParseHtmlString("#" + data.color, out var color);
            var block = new MaterialPropertyBlock(); block.SetColor("_Color", color);
            go.GetComponent<Renderer>().SetPropertyBlock(block);
            var bar = go.transform.Find("Health/Fill"); bar.parent.gameObject.SetActive(false);
            _units.Add(new Unit { go = go, hpBar = bar, data = data, hp = data.hpStep * hero.level,
                maxHp = data.hpStep * hero.level, attack = data.attackDamageStep * hero.level, shotTimer = _database.Value("initial_shot_delay") });
            go.SetActive(true);
        }
        private async UniTask SpawnShot(Unit unit, int epoch) {
            if (_shots.Count >= _database.Int("shot_limit")) return;
            var go = await _pools["Shot"].Rent();
            if (!_running || epoch != _epoch) { _pools["Shot"].Return(go); return; }
            go.transform.position = unit.go.transform.position + Vector3.up * .3f;
            _shots.Add(new Shot { go = go, damage = ProgressionRules.Damage(unit.attack, unit.data.critChance, UnityEngine.Random.value) });
            go.SetActive(true);
        }
        private async UniTask SpawnDamage(float value, Vector3 position, bool enemy, int epoch) {
            if (_texts.Count >= _database.Int("damage_limit")) return;
            var go = await _pools["Damage"].Rent();
            if (!_running || epoch != _epoch) { _pools["Damage"].Return(go); return; }
            if (!_textCache.TryGetValue(go, out var text)) { text = go.GetComponent<TextMesh>(); _textCache.Add(go, text); }
            text.text = Mathf.CeilToInt(value).ToString(); text.color = enemy ? new Color(1, .45f, .4f) : new Color(1, .9f, .5f);
            go.transform.SetPositionAndRotation(position + UnityEngine.Random.insideUnitSphere * .2f, _camera.transform.rotation);
            _texts.Add(new FloatingDamage { go = go, time = _database.Value("damage_lifetime") }); go.SetActive(true);
        }
        private async UniTask SpawnBuff(int epoch) {
            var go = await _pools["Buff"].Rent();
            if (!_running || epoch != _epoch) { _pools["Buff"].Return(go); return; }
            string type = new[] { "attack_speed", "silence", "move_speed" }[UnityEngine.Random.Range(0, 3)];
            go.transform.position = new Vector3(UnityEngine.Random.Range(_database.Value("buff_min_x"), _database.Value("buff_max_x")),
                _database.Value("buff_height"), UnityEngine.Random.Range(_database.Value("buff_min_z"), _database.Value("buff_max_z")));
            go.name = type;
            _pickups.Add(new Pickup { go = go, type = type, time = _database.Balance("buff_lifetime").duration }); go.SetActive(true);
        }
        private void UpdatePickups(float dt) {
            GameObject clicked = null;
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame &&
                (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject()) &&
                Physics.Raycast(_camera.ScreenPointToRay(Mouse.current.position.ReadValue()), out var hit)) clicked = hit.collider.gameObject;
            for (int i = _pickups.Count - 1; i >= 0; i--) {
                var p = _pickups[i]; p.time -= dt; p.go.transform.Rotate(0, dt * _database.Value("buff_rotation"), 0);
                if (clicked == p.go) {
                    float duration = _database.Balance(p.type).duration;
                    if (p.type == "attack_speed") _attackBuff = duration;
                    else if (p.type == "move_speed") _moveBuff = duration;
                    else _silence = duration;
                } else if (p.time > 0) continue;
                _pools["Buff"].Return(p.go); _pickups.RemoveAt(i);
            }
        }
        private void RemoveUnit(int index) { _pools["Unit"].Return(_units[index].go); _units.RemoveAt(index); }
        private void HurtBoss(float damage) {
            _hp = Mathf.Max(0, _hp - damage);
            SpawnDamage(damage, _boss.position + Vector3.up * 1.8f, false, _epoch).Forget();
            if (_hp <= 0) Finish(true);
        }
        private void Finish(bool won) {
            if (!_running) return;
            _running = false;
            PublishSnapshot();
            _bus.MessagePublisher.Publish(new BattleEnded { won = won });
        }
        private void PublishSnapshot() {
            var cooldowns = new float[_squad.Length];
            for (int i = 0; i < cooldowns.Length; i++) cooldowns[i] = Mathf.Clamp01(1 - _spawnTimers[i] / _database.Hero(_squad[i].heroId).cooldownGenerate);
            _bus.MessagePublisher.Publish(new BattleSnapshot { hp = _hp, maxHp = _definition.health,
                remaining = _remaining, alive = _units.Count, cooldowns = cooldowns,
                buff = $"HASTE {_attackBuff:0}s  /  SPEED {_moveBuff:0}s  /  SILENCE {_silence:0}s" });
        }
        private void OnDestroy() {
            Stop();
            foreach (var pool in _pools.Values) { pool.ReleaseInstances(0); pool.Dispose(); }
        }
    }
}

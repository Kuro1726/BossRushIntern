using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace BossRush.Tests {
    public sealed class BattleFlowTests {
        private string _directory, _oldDirectory;
        [UnitySetUp] public IEnumerator SetUp() {
            _oldDirectory = Environment.GetEnvironmentVariable("BOSSRUSH_SAVE_DIRECTORY");
            _directory = Path.Combine(Application.temporaryCachePath, "BossRushBattleTest-" + Guid.NewGuid().ToString("N"));
            Environment.SetEnvironmentVariable("BOSSRUSH_SAVE_DIRECTORY", _directory);
            yield return SceneManager.LoadSceneAsync("Main");
            float deadline = Time.realtimeSinceStartup + 30;
            while ((GameApp.Instance == null || !GameApp.Instance.Ready) && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsTrue(GameApp.Instance != null && GameApp.Instance.Ready, "App did not become ready.");
        }
        [UnityTest] public IEnumerator SpawnedSquadCanDefeatBossBeforeDeadline() {
            var app = GameApp.Instance; var state = app.State;
            var squad = state.equipped.Select(id => state.heroes.First(h => h.uid == id)).ToArray();
            app.Battle.Begin(app.Database.Boss(1), squad);
            float deadline = Time.realtimeSinceStartup + 70;
            while (app.Battle.Running && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.IsFalse(app.Battle.Running); Assert.IsTrue(app.LastWon); Assert.AreEqual(0, app.Battle.BossHp);
        }
        [UnityTest] public IEnumerator DeadlineLosesAndBattleCanRestartWithoutOldUnits() {
            var app = GameApp.Instance;
            app.Battle.Begin(new BossDefinition { health = 10000, attackSpeed = 1, requireDefeatTime = .05f }, Array.Empty<HeroInstance>());
            yield return new WaitForSeconds(.2f);
            Assert.IsFalse(app.Battle.Running); Assert.IsFalse(app.LastWon); Assert.AreEqual(0, app.Battle.Remaining);
            app.Battle.Begin(new BossDefinition { health = 9000, attackSpeed = 1, requireDefeatTime = 10 }, Array.Empty<HeroInstance>());
            Assert.IsTrue(app.Battle.Running); Assert.AreEqual(9000, app.Battle.BossHp); app.Battle.Stop();
        }
        [UnityTest] public IEnumerator BossVisualChangesByIdAndCooldownTracksTower() {
            var app = GameApp.Instance;
            app.Open("Battle"); yield return null;
            var squad = app.State.equipped.Select(id => app.State.heroes.First(h => h.uid == id)).ToArray();
            var definition = app.Database.Boss(1); definition.visualId = 1;
            app.Battle.Begin(definition, squad); yield return null;
            Assert.AreEqual(1, app.Battle.ActiveVisualId);
            var hud = UnityEngine.Object.FindObjectsByType<GameScreen>(FindObjectsSortMode.None).First(s => s.gameObject.activeInHierarchy && s.name.StartsWith("Battle"));
            var tower = hud.transform.Find("Cooldown 0") as RectTransform;
            Vector2 actual = RectTransformUtility.WorldToScreenPoint(null, tower.position);
            Assert.Less(Vector2.Distance(actual, app.Battle.TowerScreenPosition(0)), 2);
            app.Battle.Stop(); definition.visualId = 2;
            app.Battle.Begin(definition, squad); Assert.AreEqual(2, app.Battle.ActiveVisualId);
            app.Battle.Stop(); Assert.AreEqual(-1, app.Battle.ActiveVisualId);
        }
        [UnityTest] public IEnumerator CampaignCanProgressThroughAllFortyStagesUsingEarnedUpgrades() {
            var app = GameApp.Instance;
            float previousScale = Time.timeScale;
            var previousRandom = UnityEngine.Random.state;
            var report = new System.Text.StringBuilder("stage,hero_levels,elapsed_seconds,result\n");
            try {
                Time.timeScale = 6; UnityEngine.Random.InitState(1726);
                for (int stage = 1; stage <= app.Database.Int("stage_count"); stage++) {
                    while (app.State.coins >= app.Database.Int("recruit")) app.Recruit();
                    foreach (var material in app.State.heroes.Where(h => !app.State.equipped.Contains(h.uid)).ToArray()) {
                        var target = app.State.heroes.Where(h => app.State.equipped.Contains(h.uid))
                            .OrderBy(h => h.level + h.xp / (float)app.Database.Hero(h.heroId).expStep).First();
                        Assert.IsTrue(app.Upgrade(target.uid, material.uid));
                    }
                    Assert.AreEqual(stage, app.State.stage);
                    app.Open("Battle"); yield return null;
                    var squad = app.State.equipped.Select(id => app.State.heroes.First(h => h.uid == id)).ToArray();
                    var boss = app.Database.Boss(stage); app.Battle.Begin(boss, squad);
                    float deadline = Time.realtimeSinceStartup + 40;
                    while (app.Battle.Running && Time.realtimeSinceStartup < deadline) yield return null;
                    report.AppendLine($"{stage},{string.Join("/", squad.Select(h => h.level))},{boss.requireDefeatTime - app.Battle.Remaining:0.00},{app.LastWon}");
                    Assert.IsFalse(app.Battle.Running, "Stage " + stage + " stalled.");
                    Assert.IsTrue(app.LastWon, "Campaign stuck at stage " + stage + ".\n" + report);
                    app.Battle.Stop(); yield return null;
                }
            } finally {
                Time.timeScale = previousScale; UnityEngine.Random.state = previousRandom;
                File.WriteAllText(Path.Combine(Application.temporaryCachePath, "BossRushCampaign.csv"), report.ToString());
            }
        }
        [UnityTest] public IEnumerator SquadAndBattleButtonsOperateThroughNavigatorScreens() {
            var app = GameApp.Instance;
            app.Open("Roster"); yield return null;
            var roster = UnityEngine.Object.FindObjectsByType<GameScreen>(FindObjectsSortMode.None).First(s => s.gameObject.activeInHierarchy && s.name.StartsWith("Roster"));
            var equip = roster.transform.Find("Hero 0/EQUIP").GetComponent<Button>();
            ExecuteEvents.Execute(equip.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
            Assert.AreEqual(4, app.State.equipped.Count);
            app.Open("Home"); yield return null;
            var home = UnityEngine.Object.FindObjectsByType<GameScreen>(FindObjectsSortMode.None).First(s => s.gameObject.activeInHierarchy && s.name.StartsWith("Home"));
            var play = home.transform.Find("ENTER BATTLE").GetComponent<Button>();
            ExecuteEvents.Execute(play.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
            yield return null; Assert.IsTrue(app.Battle.Running);
            var hud = UnityEngine.Object.FindObjectsByType<GameScreen>(FindObjectsSortMode.None).First(s => s.gameObject.activeInHierarchy && s.name.StartsWith("Battle"));
            var leave = hud.transform.Find("LEAVE").GetComponent<Button>();
            ExecuteEvents.Execute(leave.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
            yield return null; Assert.IsFalse(app.Battle.Running);
        }
        [UnityTest] public IEnumerator MouseInputReachesPlayButtonThroughRaycastAndInputModule() {
            var app = GameApp.Instance;
            var home = UnityEngine.Object.FindObjectsByType<GameScreen>(FindObjectsSortMode.None)
                .First(s => s.gameObject.activeInHierarchy && s.name.StartsWith("Home"));
            var play = home.transform.Find("ENTER BATTLE").GetComponent<Button>();
            Canvas.ForceUpdateCanvases();
            var position = RectTransformUtility.WorldToScreenPoint(null, play.transform.position);
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, hits);
            Assert.IsTrue(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == play,
                "The visible Play button must be reachable by the EventSystem raycast.");
            var mouse = InputSystem.AddDevice<Mouse>("RegressionMouse");
            var previousBackground = InputSystem.settings.backgroundBehavior;
#if UNITY_EDITOR
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
#endif
            try {
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
                InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = position }.WithButton(MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
                yield return null;
                Assert.IsTrue(app.Battle.Running, "Mouse press/release must start combat through the input module, without invoking callbacks directly.");
            } finally {
                InputSystem.settings.backgroundBehavior = previousBackground;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
#endif
                InputSystem.RemoveDevice(mouse);
            }
            app.Battle.Stop();
        }
        [Test] public void DesktopEditorHasNativeMouseDevice() {
#if UNITY_EDITOR
            if (Application.isBatchMode) Assert.Ignore("A headless runner need not have a native mouse.");
            Assert.IsTrue(InputSystem.devices.Any(device => device is Mouse && device.native),
                "Editor has no native mouse. Restart Unity after changing Active Input Handling; callback-only tests cannot detect this startup problem.");
#endif
        }
        [UnityTearDown] public IEnumerator TearDown() {
            if (GameApp.Instance != null) UnityEngine.Object.Destroy(GameApp.Instance.gameObject);
            yield return null;
            Environment.SetEnvironmentVariable("BOSSRUSH_SAVE_DIRECTORY", _oldDirectory);
            if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
        }
    }
}

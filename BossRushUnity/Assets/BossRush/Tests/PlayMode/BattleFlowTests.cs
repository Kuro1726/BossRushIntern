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
        [UnityTearDown] public IEnumerator TearDown() {
            if (GameApp.Instance != null) UnityEngine.Object.Destroy(GameApp.Instance.gameObject);
            yield return null;
            Environment.SetEnvironmentVariable("BOSSRUSH_SAVE_DIRECTORY", _oldDirectory);
            if (Directory.Exists(_directory)) Directory.Delete(_directory, true);
        }
    }
}

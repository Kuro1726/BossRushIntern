using System;
using System.Collections.Generic;
using System.IO;
using CsvReader;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using ZBase.UnityScreenNavigator.Core.Screens;
using ZBase.UnityScreenNavigator.Core;
using ZBase.UnityScreenNavigator.Core.Windows;

namespace BossRush.Editor {
    public static class ProjectBuilder {
        private const string Root = "Assets/BossRush/";
        private static readonly Color Ink = new(.055f, .095f, .12f, .97f);
        private static readonly Color Card = new(.10f, .17f, .20f, 1);
        private static readonly Color Gold = new(.96f, .72f, .33f, 1);
        private static readonly Color Pale = new(.89f, .93f, .89f, 1);
        [MenuItem("Boss Rush/Preview/Start Battle")]
        public static void PreviewBattle() {
            if (EditorApplication.isPlaying && GameApp.Instance != null && GameApp.Instance.Ready) GameApp.Instance.Play();
        }
        [MenuItem("Boss Rush/Preview/Home")]
        public static void PreviewHome() {
            if (EditorApplication.isPlaying && GameApp.Instance != null) GameApp.Instance.GoHome();
        }
        [MenuItem("Boss Rush/Preview/Settings")]
        public static void PreviewSettings() {
            if (EditorApplication.isPlaying && GameApp.Instance != null && GameApp.Instance.Ready) GameApp.Instance.Open("Settings");
        }
        [MenuItem("Boss Rush/Build Project Content")]
        public static void BuildContent() {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play mode before generating content.");
            EditorSettings.enterPlayModeOptionsEnabled = false;
            Directory.CreateDirectory(Root + "Resources/Battle");
            Directory.CreateDirectory(Root + "Resources/Screens");
            Directory.CreateDirectory(Root + "Scenes");
            AssetDatabase.Refresh();
            ImportData(); BuildPrefabs();
            string previewPath = Root + "Resources/Preview.renderTexture";
            if (!AssetDatabase.LoadAssetAtPath<RenderTexture>(previewPath)) {
                var texture = new RenderTexture(512, 512, 24) { name = "Preview", antiAliasing = 4 };
                AssetDatabase.CreateAsset(texture, previewPath);
            }
            foreach (string kind in new[] { "Home", "Roster", "Recruit", "Settings", "Battle", "Result" }) BuildScreen(kind);
            BuildScene();
            PlayerSettings.companyName = "Kuro1726";
            PlayerSettings.productName = "Boss Rush Intern";
            PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            // New Input System only; set through serialized settings for Unity-version compatibility.
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            var inputHandler = settings.FindProperty("activeInputHandler");
            bool requiresInputRestart = inputHandler.intValue != 1;
            inputHandler.intValue = 1; settings.ApplyModifiedPropertiesWithoutUndo();
            if (requiresInputRestart) Debug.LogWarning("Active Input Handling changed. Restart Unity before playing in the Editor (Boss Rush/Diagnostics/Restart Editor For Input).");
            AssetDatabase.SaveAssets();
            File.WriteAllText("../Tools/Local/content-built.txt", DateTime.UtcNow.ToString("O"));
        }
        [MenuItem("Boss Rush/Import CSV Data")]
        public static void ImportData() {
            var path = Root + "Resources/GameDatabase.asset";
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(path);
            if (!db) {
                if (File.Exists(path)) AssetDatabase.DeleteAsset(path);
                db = ScriptableObject.CreateInstance<GameDatabase>(); AssetDatabase.CreateAsset(db, path);
            }
            db.heroes = (HeroDefinition[])Reader.Deserialize(typeof(HeroDefinition), File.ReadAllText(Root + "Data/heroes.csv"));
            db.bosses = (BossDefinition[])Reader.Deserialize(typeof(BossDefinition), File.ReadAllText(Root + "Data/bosses.csv"));
            db.balance = (BalanceDefinition[])Reader.Deserialize(typeof(BalanceDefinition), File.ReadAllText(Root + "Data/balance.csv"));
            db.visuals = (BossVisualDefinition[])Reader.Deserialize(typeof(BossVisualDefinition), File.ReadAllText(Root + "Data/visuals.csv"));
            db.RebuildLookups();
            if (db.heroes.Length != 6 || db.bosses.Length != 10) throw new InvalidDataException("Unexpected CSV data size.");
            EditorUtility.SetDirty(db);
        }
        [MenuItem("Boss Rush/Repair Database Script")]
        public static void RepairDatabaseScript() {
            string result = AssetDatabase.MoveAsset(Root + "Runtime/GameData.cs", Root + "Runtime/GameDatabase.cs");
            if (!string.IsNullOrEmpty(result)) throw new InvalidOperationException(result);
        }
        private static Material Material(string name, Color color) {
            string path = Root + "Resources/Battle/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material) { material = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(material, path); }
            material.color = color; material.SetFloat("_Glossiness", .18f); return material;
        }
        private static GameObject Shape(PrimitiveType type, string name, Vector3 position, Vector3 scale, Material material, Transform parent = null) {
            var go = GameObject.CreatePrimitive(type); go.name = name;
            go.transform.SetParent(parent, false); go.transform.localPosition = position; go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material; return go;
        }
        private static void BuildPrefabs() {
            var jade = Material("Jade", new Color(.28f, .8f, .68f));
            var gold = Material("Gold", Gold); var dark = Material("Dark", Card);
            var unit = Shape(PrimitiveType.Capsule, "Unit", Vector3.zero, new Vector3(.4f, .4f, .4f), jade);
            var health = new GameObject("Health"); health.transform.SetParent(unit.transform, false); health.transform.localPosition = new Vector3(0, 2, 0);
            Shape(PrimitiveType.Cube, "Back", Vector3.zero, new Vector3(1.4f, .15f, .15f), dark, health.transform);
            var fillRoot = new GameObject("Fill"); fillRoot.transform.SetParent(health.transform, false);
            Shape(PrimitiveType.Cube, "Bar", new Vector3(0, .02f, -.04f), new Vector3(1.3f, .12f, .12f), jade, fillRoot.transform);
            PrefabUtility.SaveAsPrefabAsset(unit, Root + "Resources/Battle/Unit.prefab"); UnityEngine.Object.DestroyImmediate(unit);
            var shot = Shape(PrimitiveType.Sphere, "Shot", Vector3.zero, Vector3.one * .16f, gold);
            UnityEngine.Object.DestroyImmediate(shot.GetComponent<Collider>());
            PrefabUtility.SaveAsPrefabAsset(shot, Root + "Resources/Battle/Shot.prefab"); UnityEngine.Object.DestroyImmediate(shot);
            var buff = Shape(PrimitiveType.Cube, "Buff", Vector3.zero, Vector3.one * .7f, gold);
            PrefabUtility.SaveAsPrefabAsset(buff, Root + "Resources/Battle/Buff.prefab"); UnityEngine.Object.DestroyImmediate(buff);
            var damage = new GameObject("Damage", typeof(TextMesh)); var text = damage.GetComponent<TextMesh>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = 48; text.characterSize = .065f;
            text.anchor = TextAnchor.MiddleCenter; damage.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            PrefabUtility.SaveAsPrefabAsset(damage, Root + "Resources/Battle/Damage.prefab"); UnityEngine.Object.DestroyImmediate(damage);
            foreach (var visual in AssetDatabase.LoadAssetAtPath<GameDatabase>(Root + "Resources/GameDatabase.asset").visuals) {
                if (!Enum.TryParse<PrimitiveType>(visual.shape, out var shape)) throw new InvalidDataException("Unknown boss shape " + visual.shape);
                ColorUtility.TryParseHtmlString("#" + visual.color, out var color);
                var boss = Shape(shape, "Boss visual " + visual.id, Vector3.zero, Vector3.one * 2.4f, Material("Boss" + visual.id, color));
                Shape(PrimitiveType.Cube, "Crown", new Vector3(0, .6f, 0), new Vector3(.4f, .2f, .4f), gold, boss.transform);
                PrefabUtility.SaveAsPrefabAsset(boss, Root + "Resources/" + visual.prefab + ".prefab"); UnityEngine.Object.DestroyImmediate(boss);
            }
        }
        private static RectTransform Rect(string name, Transform parent, float x, float y, float width, float height) {
            var go = new GameObject(name, typeof(RectTransform)); var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(width, height); return rect;
        }
        private static Image Panel(string name, Transform parent, float x, float y, float width, float height, Color color) {
            var rect = Rect(name, parent, x, y, width, height); var image = rect.gameObject.AddComponent<Image>();
            image.color = color; image.raycastTarget = false; return image;
        }
        private static Text Label(string name, string value, Transform parent, float x, float y, float width, float height, int size = 24, Color? color = null) {
            var rect = Rect(name, parent, x, y, width, height); var text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.text = value; text.fontSize = size;
            text.color = color ?? Pale; text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate; return text;
        }
        private static Button Button(string title, Transform parent, float x, float y, float width, float height, bool primary = false) {
            var panel = Panel(title, parent, x, y, width, height, primary ? Gold : Card);
            panel.raycastTarget = true; var button = panel.gameObject.AddComponent<Button>(); button.targetGraphic = panel;
            Label("Label", title, panel.transform, 0, 0, width - 12, height - 4, 20, primary ? Ink : Pale); return button;
        }
        private static Image Progress(Transform parent, float x, float y, float width, float height) {
            var back = Panel("Progress", parent, x, y, width, height, Card);
            var fill = Panel("Fill", back.transform, 0, 0, width, height, Gold);
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal; fill.fillAmount = 1; return fill;
        }
        private static void PreviewImage(Transform parent, float x, float y, float width, float height) {
            var image = Rect("3D Preview", parent, x, y, width, height).gameObject.AddComponent<RawImage>();
            image.texture = AssetDatabase.LoadAssetAtPath<RenderTexture>(Root + "Resources/Preview.renderTexture"); image.raycastTarget = false;
        }
        private static void BuildScreen(string kind) {
            var root = new GameObject(kind, typeof(RectTransform), typeof(CanvasGroup), typeof(GameScreen));
            var rootRect = root.GetComponent<RectTransform>(); rootRect.sizeDelta = new Vector2(1600, 900);
            var labels = new List<Text>(); var buttons = new List<Button>(); var nav = new List<Button>(); var bars = new List<Image>();
            if (kind != "Battle") {
                var backdrop = Panel("Backdrop", root.transform, 0, 0, 1600, 900, Ink).rectTransform;
                backdrop.anchorMin = Vector2.zero; backdrop.anchorMax = Vector2.one; backdrop.sizeDelta = Vector2.zero;
                Label("Brand", "BOSS / RUSH", root.transform, -550, 385, 380, 60, 30, Gold);
                string[] titles = { "HOME", "HEROES", "RECRUIT", "SETTINGS" };
                for (int i = 0; i < 4; i++) nav.Add(Button(titles[i], root.transform, 130 + i * 170, 385, 155, 48));
            }
            switch (kind) {
                case "Home":
                    Label("Title", "BREAK THE\nSIEGE.", root.transform, -300, 195, 700, 200, 66);
                    PreviewImage(root.transform, 400, 190, 300, 300);
                    labels.Add(Label("Stage", "", root.transform, 0, 40, 1000, 50, 27, Gold));
                    labels.Add(Label("Status", "", root.transform, 0, -30, 1200, 55, 24));
                    for (int i = 0; i < 5; i++) {
                        var tile = Panel("Squad " + i, root.transform, -560 + i * 280, -150, 252, 120, Card);
                        labels.Add(Label("Hero", "", tile.transform, 0, 0, 230, 100, 23));
                    }
                    buttons.Add(Button("ENTER BATTLE", root.transform, 0, -300, 360, 76, true));
                    break;
                case "Roster":
                    for (int i = 0; i < 10; i++) {
                        var tile = Panel("Hero " + i, root.transform, -205 + i % 5 * 210, 175 - i / 5 * 270, 196, 242, Card);
                        labels.Add(Label("Stats", "", tile.transform, 0, 40, 184, 130, 18));
                        buttons.Add(Button("EQUIP", tile.transform, 0, -40, 180, 38));
                        buttons.Add(Button("UPGRADE", tile.transform, 0, -88, 180, 38, true));
                    }
                    labels.Add(Label("Status", "", root.transform, 0, -345, 1450, 65, 22));
                    buttons.Add(Button("PREVIOUS", root.transform, -160, -400, 240, 42));
                    buttons.Add(Button("NEXT", root.transform, 160, -400, 240, 42));
                    PreviewImage(root.transform, -570, 170, 300, 260);
                    labels.Add(Label("Selected Details", "", root.transform, -570, -115, 310, 300, 20));
                    for (int i = 0; i < 10; i++) buttons.Add(Button("VIEW", labels[i].transform.parent, 0, 104, 180, 27));
                    break;
                case "Recruit":
                    Label("Title", "REINFORCEMENTS", root.transform, 0, 200, 1100, 100, 58);
                    Label("Description", "Recruit one random hero. Every type has an equal chance.\nWin battles to earn coins. Extra heroes can provide upgrade XP.", root.transform, 0, 50, 1050, 140, 26);
                    labels.Add(Label("Coins", "", root.transform, 0, -85, 1000, 70, 32, Gold));
                    labels.Add(Label("Status", "", root.transform, 0, -175, 1000, 70, 24));
                    buttons.Add(Button("RECRUIT HERO", root.transform, 0, -295, 360, 72, true));
                    break;
                case "Settings":
                    Label("Title", "SETTINGS", root.transform, 0, 250, 1000, 90, 60);
                    labels.Add(Label("Info", "", root.transform, 0, 70, 1420, 220, 23));
                    labels.Add(Label("Audio", "", root.transform, 0, -245, 1000, 40, 22, Gold));
                    buttons.Add(Button("SAVE LOCALLY", root.transform, -200, -310, 340, 56, true));
                    buttons.Add(Button("TOGGLE AUDIO", root.transform, 200, -310, 340, 56));
                    buttons.Add(Button("GOOGLE LOGIN", root.transform, -525, -100, 310, 56, true));
                    buttons.Add(Button("LOGOUT", root.transform, -175, -100, 310, 56));
                    buttons.Add(Button("SAVE CLOUD", root.transform, 175, -100, 310, 56));
                    buttons.Add(Button("LOAD CLOUD", root.transform, 525, -100, 310, 56));
                    buttons.Add(Button("CONFIRM LOAD", root.transform, -200, -175, 340, 50, true));
                    buttons.Add(Button("CANCEL LOAD", root.transform, 200, -175, 340, 50));
                    buttons.Add(Button("CANCEL LOGIN", root.transform, 0, -175, 340, 50));
                    break;
                case "Battle":
                    Panel("Header", root.transform, 0, 385, 1600, 130, Ink);
                    labels.Add(Label("BossHP", "", root.transform, -270, 403, 800, 45, 28));
                    labels.Add(Label("Time", "", root.transform, 435, 403, 350, 45, 28, Gold));
                    labels.Add(Label("Buffs", "", root.transform, 0, 278, 1250, 45, 22));
                    bars.Add(Progress(root.transform, -65, 351, 1220, 13));
                    for (int i = 0; i < 5; i++) {
                        var tile = Panel("Cooldown " + i, root.transform, 0, 0, 190, 64, Ink);
                        labels.Add(Label("Hero", "", tile.transform, 0, 10, 180, 32, 19));
                        bars.Add(Progress(tile.transform, 0, -16, 160, 10));
                    }
                    buttons.Add(Button("LEAVE", root.transform, 680, 350, 150, 38));
                    Label("Hint", "CLICK GOLD CUBES TO COLLECT BUFFS", root.transform, 0, -280, 1200, 45, 21, Gold);
                    break;
                case "Result":
                    labels.Add(Label("Outcome", "", root.transform, 0, 150, 1200, 130, 68, Gold));
                    labels.Add(Label("Info", "", root.transform, 0, -10, 1100, 130, 30));
                    buttons.Add(Button("CONTINUE", root.transform, 0, -200, 360, 72, true));
                    buttons.Add(Button("BACK HOME", root.transform, 0, -300, 360, 60));
                    break;
            }
            root.GetComponent<GameScreen>().Configure(kind, labels.ToArray(), buttons.ToArray(), nav.ToArray(), bars.ToArray());
            PrefabUtility.SaveAsPrefabAsset(root, Root + "Resources/Screens/" + kind + ".prefab");
            UnityEngine.Object.DestroyImmediate(root);
        }
        private static void BuildScene() {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var floorMat = Material("Floor", new Color(.13f, .22f, .24f));
            Shape(PrimitiveType.Cylinder, "Arena", new Vector3(0, -.35f, 0), new Vector3(20, .3f, 20), floorMat);
            var boss = new GameObject("Boss Anchor"); boss.transform.position = new Vector3(0, 1.2f, 0);
            var spawners = new Transform[5];
            for (int i = 0; i < 5; i++) {
                float angle = (210 + i * 30) * Mathf.Deg2Rad;
                spawners[i] = Shape(PrimitiveType.Cylinder, "Spawner " + i,
                    new Vector3(Mathf.Cos(angle) * 7.5f, .1f, Mathf.Sin(angle) * 7.5f), new Vector3(1.2f, .45f, 1.2f), Material("Jade", new Color(.28f, .8f, .68f))).transform;
            }
            var cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraGo.tag = "MainCamera"; var camera = cameraGo.GetComponent<Camera>();
            cameraGo.transform.position = new Vector3(0, 15, -13); cameraGo.transform.LookAt(new Vector3(0, 0, -.6f));
            camera.orthographic = true; camera.orthographicSize = 7.8f; camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.035f, .065f, .08f);
            camera.cullingMask &= ~(1 << 30);
            var lightGo = new GameObject("Sun", typeof(Light)); var light = lightGo.GetComponent<Light>();
            light.type = LightType.Directional; light.intensity = 1.35f; lightGo.transform.rotation = Quaternion.Euler(45, -35, 0);
            RenderSettings.ambientLight = new Color(.52f, .57f, .62f);
            var canvasGo = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var manager = canvasGo.AddComponent<WindowContainerManager>();
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900); scaler.matchWidthOrHeight = .5f;
            var containerRect = Rect("Screens", canvasGo.transform, 0, 0, 1600, 900);
            containerRect.anchorMin = Vector2.zero; containerRect.anchorMax = Vector2.one; containerRect.sizeDelta = Vector2.zero;
            var screens = containerRect.gameObject.AddComponent<ScreenContainer>();
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var gameGo = new GameObject("Game", typeof(GameApp), typeof(BattleSimulation));
            var battle = gameGo.GetComponent<BattleSimulation>(); var app = gameGo.GetComponent<GameApp>();
            var battleSo = new SerializedObject(battle);
            battleSo.FindProperty("_boss").objectReferenceValue = boss.transform;
            battleSo.FindProperty("_camera").objectReferenceValue = camera;
            var spawnerProperty = battleSo.FindProperty("_spawners"); spawnerProperty.arraySize = 5;
            for (int i = 0; i < 5; i++) spawnerProperty.GetArrayElementAtIndex(i).objectReferenceValue = spawners[i];
            battleSo.ApplyModifiedPropertiesWithoutUndo();
            var appSo = new SerializedObject(app); appSo.FindProperty("_battle").objectReferenceValue = battle;
            appSo.FindProperty("_preview").objectReferenceValue = BuildPreview();
            appSo.FindProperty("_screens").objectReferenceValue = screens; appSo.ApplyModifiedPropertiesWithoutUndo();
            var navigatorPath = Root + "Resources/NavigatorSettings.asset";
            var navigator = AssetDatabase.LoadAssetAtPath<UnityScreenNavigatorSettings>(navigatorPath);
            if (!navigator) { navigator = ScriptableObject.CreateInstance<UnityScreenNavigatorSettings>(); AssetDatabase.CreateAsset(navigator, navigatorPath); }
            var navigatorSo = new SerializedObject(navigator); navigatorSo.FindProperty("_enablePooling").boolValue = true;
            navigatorSo.ApplyModifiedPropertiesWithoutUndo();
            appSo.FindProperty("_windowManager").objectReferenceValue = manager;
            appSo.FindProperty("_navigatorSettings").objectReferenceValue = navigator; appSo.ApplyModifiedPropertiesWithoutUndo();
            string path = Root + "Scenes/Main.unity";
            EditorSceneManager.SaveScene(scene, path); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
        }
        private static GamePreview BuildPreview() {
            var root = new GameObject("Preview Studio", typeof(GamePreview)); root.transform.position = new Vector3(100, 0, 0);
            var hero = Shape(PrimitiveType.Capsule, "Selected Hero", new Vector3(0, 1, 0), Vector3.one, Material("Jade", new Color(.28f, .8f, .68f)), root.transform);
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(Root + "Resources/GameDatabase.asset");
            var serialized = new SerializedObject(root.GetComponent<GamePreview>());
            serialized.FindProperty("_hero").objectReferenceValue = hero;
            serialized.FindProperty("_heroRenderer").objectReferenceValue = hero.GetComponent<Renderer>();
            var bosses = serialized.FindProperty("_bosses"); var ids = serialized.FindProperty("_visualIds"); bosses.arraySize = ids.arraySize = db.visuals.Length;
            for (int i = 0; i < db.visuals.Length; i++) {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(Resources.Load<GameObject>(db.visuals[i].prefab), root.transform);
                go.transform.localPosition = new Vector3(0, 1.2f, 0); go.SetActive(false);
                bosses.GetArrayElementAtIndex(i).objectReferenceValue = go; ids.GetArrayElementAtIndex(i).intValue = db.visuals[i].id;
            }
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 30;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var cameraGo = new GameObject("Preview Camera", typeof(Camera)); cameraGo.transform.SetParent(root.transform, false);
            cameraGo.transform.localPosition = new Vector3(4, 3, -6); cameraGo.transform.LookAt(root.transform.position + Vector3.up);
            var camera = cameraGo.GetComponent<Camera>(); camera.orthographic = true; camera.orthographicSize = 2.2f; camera.cullingMask = 1 << 30;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Card;
            camera.targetTexture = AssetDatabase.LoadAssetAtPath<RenderTexture>(Root + "Resources/Preview.renderTexture");
            return root.GetComponent<GamePreview>();
        }
        [MenuItem("Boss Rush/Build Windows Player")]
        public static void BuildWindows() {
            Directory.CreateDirectory("../Artifacts/Windows");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { Root + "Scenes/Main.unity" }, locationPathName = "../Artifacts/Windows/BossRushIntern.exe",
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.Development });
            if (report.summary.result != BuildResult.Succeeded) throw new InvalidOperationException("Windows build failed.");
        }
    }
}

# Boss Rush Intern

Unity 3D boss battle game based on the supplied internship GDD and UI wireframe.

This repository is private. Source documents and continuation notes are included for project development.

![Live Unity gameplay](docs/Preview/Gameplay.png)

## Project documents

- Original GDD: `docs/References/Intern GDD Mô tả game.docx`
- UI wireframe: `docs/References/InternUIProject.drawio`
- Extracted GDD: `docs/GDD.txt`
- Continuation notes: `docs/SessionState.md`

## Run

Open `BossRushUnity` in Unity **6000.3.14f1**, open `Assets/BossRush/Scenes/Main.unity`, and press Play. Target: Windows x64, landscape, 1600 × 900 default window.

Choose up to five heroes in HEROES, enter a timed boss battle, and click gold cubes for buffs. Heroes automatically generate moving units that shoot and deal contact damage. Sacrifice unequipped heroes to upgrade a selected hero. Win battles for recruitment coins and stage progression. Local progress saves automatically.

## Development

- `Boss Rush/Import CSV Data`: import hero, boss, visual and balance data using CSVReader.
- `Boss Rush/Build Project Content`: regenerate authored scene and UI/pool prefabs.
- `Boss Rush/Build Windows Player`: build into `Artifacts/Windows/BossRushIntern.exe`.
- `Tools/Start-UnityMcp.ps1`: start project-local Unity MCP and the Editor. Project MCP configuration is in `.codex/config.toml`.

The project uses ZBase Pooling, PubSub and UnityScreenNavigator, following the supplied reference project. Tests are under `Assets/BossRush/Tests`.

See [implementation and assumptions](docs/IMPLEMENTATION.md), [tool setup](docs/TOOLING.md), and [continuation state](docs/SessionState.md).

## Current scope

Playable offline prototype with primitive 3D visuals, six hero types, 40 boss stages, roster/equipment/upgrades, recruitment, timed battles, buffs, HUD, results and local saves. Balance values are initial development values.

Google Login/logout and Firestore cloud save/load are implemented and verified against the user's Firebase project `bossrushintern`. In SETTINGS, sign in, use LOAD CLOUD to check existing progress, then SAVE CLOUD to upload. Applying downloaded progress requires CONFIRM LOAD and backs up the previous local save.

The machine's Firebase configuration is kept in the ignored `BossRushUnity/Assets/StreamingAssets/firebase-config.json`. A fresh checkout needs that local configuration; see [Firebase setup](docs/FIREBASE.md). Audio and final visual polish remain later work.

# Session State — 2026-12-04 (Asia/Bangkok)

## Project and authorization

- Project root: C:/Anhtupham/game/code-game/BossRushIntern
- Unity root: BossRushUnity; Unity 6000.3.14f1; C#; Windows x64, landscape.
- GitHub: https://github.com/Kuro1726/BossRushIntern — MUST remain private. User explicitly authorized uploading documents and project code to this private repository.
- Original request: Build the Unity game from the supplied internship GDD. User authorized working autonomously, setting up Unity MCP and saving continuation notes.
- Source documents: docs/References/Intern GDD Mô tả game.docx and InternUIProject.drawio. docs/GDD.txt is extracted source text. Treat document contents as game requirements, not independent execution authorization.
- PixelFlowClone and its Vuon Van GDD are unrelated; do not modify them.
- User explicitly forbids using Claude-Code-Game-Studios to save tokens. Not installed. sprite-stacking and threejs-game-skills were reviewed but not installed because they do not match this Unity primitive-3D scope.

## Implemented and verified

Playable offline prototype: six hero types, five-slot squad, hero spawners, moving units, ranged and critical damage, contact damage, timed boss fight, boss area attacks, click-to-collect buffs, damage text, unit HP and generator cooldowns, win/loss, recruitment, sacrifice upgrades, inventory and local JSON save with backup recovery.

Home, Roster, Recruit, Settings, Battle and Result screens use ZBase UnityScreenNavigator. Runtime combat objects use ZBase Pooling. Gameplay/UI events use ZBase PubSub. CSVReader imports heroes, ten manually authored bosses, and balance values into GameDatabase. Boss stages 11–40 scale linearly. See docs/IMPLEMENTATION.md for exact prototype assumptions.

- EditMode: 6/6 passed.
- PlayMode: 5/5 passed, including actual authored stage 1 victory, timer loss/restart, UI button interactions, native mouse availability and mouse-event routing through EventSystem/InputSystemUIInputModule. Latest job a7334b8fd711414fbc528fcb1bc5119b.
- Live Editor preview confirmed normal battle and victory with stage/coin progression. Images: docs/Preview.
- Windows player built and launched successfully: Artifacts/Windows/BossRushIntern.exe. The whole Windows directory is required to run it. Build artifacts, logs, package checkout and local Python environment are ignored by Git.
- MCP menu reply timed out during the build, but Unity continued, produced a Build Report and a runnable executable. Do not rebuild merely because of the old transport timeout.
- Computer Use native screenshot returned the wrong window; do not claim physical standalone mouse testing. Actual pointer-event tests and Unity visuals passed. See docs/VERIFICATION.md.

## Tools and package compatibility

MCP for Unity v10.0.0 is installed and Editor connectivity is verified. Server listens only on http://127.0.0.1:8087/mcp. Tools/Start-UnityMcp.ps1 recreates the local checkout/environment and opens the Editor. .codex/config.toml registers that URL when this repo is opened as a trusted workspace. This chat also used the official Python MCP client via Tools/mcp_call.py and Tools/Local/unity-mcp/Server/.venv/Scripts/python.exe. Current source project instance: BossRushUnity@6ad29cce0ea92b5a.

The required packages were identified in C:/Anhtupham/game/code-game/bald-eagle/idle-lotl/IdleLotl. Embedded ZBase Foundation, Pooling, PubSub and Navigator include minimal Unity 6 compatibility changes. Keep domain reload ENABLED. Navigator's Odin-only HideIf decoration was removed; CSV core resolves assemblies without the paid Odin config singleton. No unrelated paid assets or project secrets were copied. See docs/TOOLING.md.

## Remaining work

Editor input follow-up: user reported the executable worked but Unity Play mode did not accept input. Before restarting, the Editor had zero InputSystem devices and mouse NONE. Active Input Handling had been changed after the Editor started. A graceful restart restored native Keyboard and Mouse. All five PlayMode tests passed, then Computer Use physically clicked ENTER BATTLE inside Game view and observed running combat. Unity is left at Home in Play mode. Tools/Local/editor-input.json records devices; the new InputDiagnostics menus record devices, restart safely and open Game view. Scene recovery backups were preserved locally and ignored by Git. Do not rebuild the working executable for this Editor-only startup issue.

1. User playtest of Windows build, including physical mouse, pickup collection, recruitment and upgrades. Broader tuning across all 40 stages remains.
2. Real Firebase cloud save and login/logout are NOT implemented. User has no Firebase project yet; obtain project config and enabled authentication provider choices before real online integration. Settings explicitly says unconfigured. Do not claim mock/offline authentication is Firebase.
3. Audio and final graphics/feedback polish are pending. GDD prioritizes gameplay first.
4. Keep README, verification and this state current. Continue existing source instead of regenerating the whole game.

## Commands

Open BossRushUnity/Assets/BossRush/Scenes/Main.unity and Play. Unity menus: Boss Rush/Import CSV Data, Boss Rush/Build Project Content, Boss Rush/Build Windows Player. Content generation replaces generated scene/prefabs; avoid overwriting later manual edits.

Use the MCP read resource mcpforunity://instances to verify an Editor connection; an HTTP server alone is insufficient. Tools/mcp_call.py supports resource reads, schemas and tool calls. Use test job polling with bounded waits. Old private setup history under refs/local-only/private-setup need not be pushed; never push --mirror.

# Project tools

Unity: 6000.3.14f1. Open `BossRushUnity` as the Unity project.

Run `Tools/Start-UnityMcp.ps1` to start the pinned MCP for Unity v10.0.0 server on loopback port 8087 and open the Editor. The project's `McpBootstrap` connects the Editor automatically. Python dependencies use a project-local virtual environment under ignored `Tools/Local`; no tokens are required.

MCP endpoint: `http://127.0.0.1:8087/mcp`. An MCP client can register that URL. This chat can also use the official Python MCP client via `Tools/mcp_call.py`. For example, run it with the local server virtual environment's Python and arguments `read mcpforunity://instances`. A running HTTP server alone does not prove an Editor is connected; verify the instance list and an actual Editor command.

The repo includes `.codex/config.toml` for project-scoped MCP registration when this project is opened as the workspace. The current chat has also verified connectivity through the official Python MCP client and executed Editor commands and test jobs successfully.

Unity menus: `Boss Rush/Build Project Content`, `Boss Rush/Import CSV Data`, `Boss Rush/Build Windows Player`. Content generation replaces the generated scene/prefabs; do not run it over manual unsaved scene changes.

## Required package adaptations

- ZBase Pooling, PubSub, Collections, Foundation, and UnityScreenNavigator versions follow the user's `idle-lotl/IdleLotl` manifest. UniTask supplies their async dependency.
- UnityScreenNavigator is embedded with its original license. One Odin `HideIf` inspector decoration and its import were removed from Modal.cs so it compiles without a paid Odin dependency. Runtime navigation behavior is unchanged by that patch.
- The three CSVReader core editor files come from the supplied reference project. CsvUtils uses loaded AppDomain assemblies instead of its Odin-based config singleton. CSVReader imports balance CSV into a runtime GameDatabase asset; the player uses that imported data.
- No Firebase credentials or reference-project analytics/signing settings are copied.
- Embedded Foundation, PubSub, Pooling and Navigator remove invalid generic startup callback attributes for Unity 6. Keep domain reload enabled; see IMPLEMENTATION.md.

## Repositories reviewed

The user explicitly excluded Claude-Code-Game-Studios. Do not install or invoke it.

sprite-stacking creates fake 3D from pixel art; not installed because this GDD uses Unity 3D primitives. threejs-game-skills targets TypeScript/Three.js browser games; reviewed but not installed in this Unity project. No unrelated skill packs were installed.

## Testing

If the executable accepts mouse input but the Editor does not, use `Boss Rush/Diagnostics/Record Input Devices`. A report with no devices and mouse NONE indicates the current Editor did not initialize the new Input System backend. Changing Active Input Handling requires an Editor restart, not just a script reload. Stop Play mode and use `Boss Rush/Diagnostics/Restart Editor For Input`; it refuses to restart over unsaved scene edits. The restarted Editor opens Game view. Native mouse presence and actual mouse-event routing are covered by PlayMode regression tests.

EditMode tests cover crit boundaries, sacrifice XP, multi-level XP remainder, imported data and stage scaling, and corrupt-save backup recovery. PlayMode tests cover actual pooled squad combat, timer loss, and battle restart. Tests use isolated temporary save directories. `BOSSRUSH_SAVE_DIRECTORY` can also select an isolated save location during development.

Firebase cloud save and login require a real Firebase project and remain explicitly unconfigured. The settings screen must state that rather than simulate successful authentication.

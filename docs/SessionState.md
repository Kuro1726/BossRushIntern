# Session state — 2026-12-05, Asia/Bangkok

## Authorization

- Original task: fix all mismatches between Unity game and docs/GDD.txt. Latest instruction: create Firebase using anhtupham17.work@gmail.com; completed and integrated.
- Root C:/Anhtupham/game/code-game/BossRushIntern; Unity root BossRushUnity, Unity 6000.3.14f1, C#, Windows x64 landscape. PixelFlowClone/Vuon Van are unrelated.
- GitHub https://github.com/Kuro1726/BossRushIntern MUST remain private. User authorized pushing source/documents there. Never push --mirror.
- Do not use Claude-Code-Game-Studios. Sprite-stacking/threejs-game-skills were reviewed, not installed. No subagents unless explicitly requested.
- Current user AGENTS rules: recover tools before asking; inspect conflicts/scope when editing AGENTS; proactively set up helpful project tools. Older Guided-mode instructions are obsolete.

## Current implementation

Six hero types, eight starters, five-slot troop spawners, moving/ranged/critical/contact damage, timed boss fights, AoE boss attacks, clickable cube buffs, damage text, damaged-unit HP, win/lose, recruitment, sacrifice upgrades, local JSON/backup. Navigator manages/pools screens, PubSub connects HUD/results, ZBase pools combat objects including bosses. Preview geometry is preauthored.

GDD corrections this session: fixed expStep per level; sacrifice XP = half XP spent reaching material level + baseExp, excluding remainder. Save v1 migrates to v2 preserving invested XP. CSV covers initial levels, visual mapping and tuning/limits. visualId loads distinct Cube/Sphere/Cylinder prefabs. Cooldowns project above towers. Home has boss preview; Heroes has selected 3D preview/full stats. Settings has real login/logout/cloud controls.

Firebase bossrushintern, number 755317377409; Spark without billing upgrade; Firestore (default), Standard, asia-southeast1. Google provider enabled, desktop OAuth client BossRush Windows. Official REST APIs, browser PKCE/state/loopback login, session tokens in memory. Local ignored config: BossRushUnity/Assets/StreamingAssets/firebase-config.json; never commit it, its .meta, downloaded OAuth secrets or service-account keys. See FIREBASE.md and config/rules templates.

Cloud load checks own players/{UID}; missing save permits first upload. Downloaded JSON validates before user confirmation. Confirm writes locally with backup. Upload uses last-read updateTime or exists=false to prevent concurrent overwrite; no silent merge. Logout retains local game progress.

## Verified

- EditMode 8/8, job 0aa995f5bcc44e93a7657d9376f2a076.
- PlayMode 7/7, job 5a1169190518458b95b9f506783a4e55, 105.326 seconds. Includes real 40-stage campaign using only starting/reward-funded recruitment and upgrades, no injected levels/coins and no collected buffs. docs/CampaignVerification.csv records all victories; stage 40 took 14.66 simulated seconds with levels 8/7/7/7/7.
- Physical Unity clicks verified Google Login real UID, missing cloud save, upload, download, confirmed local replacement/backup and logout. Anonymous production Firestore reads/listing return 403. No mock auth.
- Settings and Heroes preview/details visually inspected. Earlier native mouse issue was fixed by restarting Editor after input-handler change; regression tests pass.
- Windows rebuild succeeded 2026-12-05 at 15:28 +07:00. LastBuild.buildreport and BossRush.Runtime.dll timestamps verified; StreamingAssets config is present in the output. Artifacts/Windows is ignored.

## Tools and continuation

Tools/Start-UnityMcp.ps1 starts official local server http://127.0.0.1:8087/mcp and Editor. Instance BossRushUnity@6ad29cce0ea92b5a. Client: Tools/Local/unity-mcp/Server/.venv/Scripts/python.exe Tools/mcp_call.py. Helper has a 65-second bound and activates testing tools only for test requests. A menu timeout does not mean Unity stopped building: check logs/report/executable timestamp.

Embedded ZBase packages have minimal Unity-6 generic-initializer fixes. Keep domain reload ENABLED. Tests may temporarily change Enter Play Mode Options; content builder disables them afterward. Build Project Content regenerates Main scene/data/prefabs/screens; inspect later manual scene edits before regenerating. Build Windows Player writes the whole Artifacts/Windows folder.

Do not copy unrelated paid assets from idle-lotl. Reviewed its base/temp-stat separation and duration-refresh speed status; documented in IMPLEMENTATION.md.

Remaining later work: human playtesting/difficulty tuning, audio and final visual polish; end-to-end token-expiry refresh, simultaneous-device conflicts and authenticated cross-account tests. Do not claim these are verified. Keep docs current and verify repo private plus staged secret exclusions before push.

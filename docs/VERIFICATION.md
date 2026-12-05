# Verification — 2026-12-05

Unity 6000.3.14f1, Windows x64. Editor commands/tests used project-local MCP for Unity v10.0.0 over loopback HTTP.

## Automated checks

- EditMode: 8 passed, 0 failed, job 0aa995f5bcc44e93a7657d9376f2a076. Critical-hit boundaries, fixed-step EXP, negative XP rejection, CSV stage scaling, backup recovery, save migration preserving invested XP, and visual prefab resolution for every stage.
- PlayMode: 7 passed, 0 failed, job 5a1169190518458b95b9f506783a4e55, 105.326 seconds. Stage-1 victory, deadline loss/restart, distinct boss visuals, cooldown position above its tower, Navigator button interaction, native mouse availability, input-event routing, and full campaign progression.
- The campaign runs real BattleSimulation at timeScale 6 with seeded randomness. Starting coins and victory rewards fund recruitment; unequipped heroes upgrade the least-advanced equipped hero. No buffs collected, no coins or levels injected. All 40 stages won. Stage 40: levels 8/7/7/7/7, 14.66 simulated seconds. See CampaignVerification.csv. This proves a viable progression path, not final difficulty tuning.
- Tools/check_firebase_access.py: anonymous player document read, collection listing and unrelated-path read each returned HTTP 403 against production Firestore.

## Real Firebase workflow

Computer Use physically clicked GOOGLE LOGIN in Unity Game view, selected the user-authorized account and completed basic Google identity consent. Unity displayed a real Firebase UID. Then clicked LOAD CLOUD (missing save), SAVE CLOUD (success), LOAD CLOUD (downloaded), CONFIRM LOAD (local replacement with backup), and LOGOUT (Guest, cloud controls disabled). No service account or mock auth. See FIREBASE.md.

## Visual and input checks

Live Unity screenshots verified Settings states and Heroes: selected 3D primitive preview, full GDD stats, equipped markers and material controls. Boss/tower runtime behavior also has PlayMode coverage.

Earlier Editor input regression came from changing Active Input Handling without restarting. A full restart restored native Keyboard/Mouse and physical ENTER BATTLE worked. Current input tests pass. Keep domain reload enabled for embedded Unity-6 package adaptations; content generation disables Enter Play Mode Options after tests.

## Build and limits

Windows output: Artifacts/Windows/BossRushIntern.exe plus its data/runtime files. Rebuild succeeded 2026-12-05 at 15:28 +07:00; Build Report and runtime assembly timestamps verified. Unity Console had zero errors. Local StreamingAssets Firebase config is included in local builds and ignored by Git.

Audio/final visual feedback and human difficulty tuning remain later work. Token refresh after expiry, simultaneous devices and authenticated cross-account denial have not been tested end-to-end. Code uses refresh tokens, updateTime/exists preconditions and per-UID rules for these cases.

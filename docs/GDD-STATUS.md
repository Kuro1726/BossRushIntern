# GDD reconciliation — 2026-12-05

Source: GDD.txt and References/InternUIProject.drawio. Implementation uses Windows PC/landscape as instructed by the user.

| Requirement | Implementation / evidence |
|---|---|
| Hero stat list, including Level | heroes.csv; GameDatabase; selected hero details in Roster |
| Five-slot troop generation, movement, ranged attacks, double crit, contact damage | GameApp equipment; BattleSimulation; native/input UI and battle tests |
| Central timed boss, win before deadline / lose at deadline | BattleSimulation; victory and expiry/restart tests |
| Ten manually balanced bosses, next thirty linear HP/attack | bosses.csv; Boss(stage); EditMode scaling plus full campaign |
| Visual loaded by visualId | visuals.csv maps IDs to three distinct primitive prefabs; pooled during battle; all-stage lookup and runtime ID-switch tests |
| HP and attack = step × level | SpawnUnit; hero detail display |
| Random clickable buff cubes, configurable timing/duration | balance.csv; pooled pickups; attack-speed/move-speed multipliers and boss silence |
| Cooldown UI on each tower | Battle screen widgets projected to spawner positions; runtime alignment test |
| Damaged troop HP and damage numbers on both sides | Unit prefab Health/Fill; pooled Damage TextMesh; BattleSimulation |
| Sacrifice another hero outside gameplay; expStep level thresholds; half material's invested XP + base | ProgressionRules and Roster material selection; fixed-step/migration tests; equipped materials protected |
| Unity primitive graphics only | Generated primitive prefabs and preauthored primitive previews; no imported 3D artwork |
| Home, hero details/preview/equip/upgrade/materials, gacha, Settings, Win/Lose | Six Navigator screens, selected 3D previews, Recruit screen, real cloud/account controls |
| Local and Firebase cloud save, login/logout | LocalSave + FirebaseCloud; production Google login/save/download/confirmation/logout physically tested in Unity |
| Pooling package for spawned objects | ZBase pools bosses/units/shots/buffs/damage; Navigator pools screens; static preview geometry authored before runtime |
| UIScreenNavigator for UI | GameScreen and ScreenContainer; cooldown UI stays within Battle screen |
| CSVReader for game data | ProjectBuilder imports heroes/bosses/balance/visuals into GameDatabase |
| Message Pub/Sub gameplay/UI | BattleSnapshot and BattleEnded through ZBase Messenger |
| Learn stat patterns from existing game | Supplied idle-lotl stat/status code reviewed; adaptation documented in IMPLEMENTATION.md |
| Gameplay before graphics | Gameplay, persistence and required package wiring implemented; final art/audio/feedback remain later polish |

Validation: 8 EditMode + 7 PlayMode checks passed; all 40 campaign stages completed using earned progression. See VERIFICATION.md and CampaignVerification.csv. Balance remains generous and needs human difficulty tuning. Online token-expiry, concurrent-device and cross-account scenarios remain additional test coverage, not claimed as already exercised.

# Implementation decisions

The user's target is Windows PC in landscape orientation. The project uses Unity 6000.3.14f1, C#, built-in rendering, UGUI and the required ZBase packages. Graphics consist of Unity primitives.

## Playable offline scope

Six hero types with eight starter instances, five equipment slots, automatic unit generation, moving ranged units, critical hits, contact damage, a timed central boss, clickable buff cubes, damage numbers, unit health bars and generator cooldown bars. Hero sacrifices grant experience and can advance multiple levels. Local progress includes inventory, equipped instance IDs, stage and coins.

Screens: Home, Heroes, Recruit, Settings, Battle and Result. UIScreenNavigator manages and pools screen instances, including tower cooldown widgets positioned through the combat camera. Gameplay publishes HUD state and battle results through ZBase PubSub. ZBase Pooling supplies boss visuals, units, shots, pickups and floating damage text. Scene objects and UI prefab hierarchies are authored ahead of runtime by ProjectBuilder. Home displays a 3D boss preview; Heroes displays a selected 3D hero and all GDD stats. Preview geometry is authored in the scene and rendered into a shared RenderTexture.

CSVReader imports hero, ten authored boss, visual mapping and balance CSVs into GameDatabase. Stages 11–40 add linear health and attack increments to boss 10. Boss visual IDs resolve to distinct Cube, Sphere and Cylinder prefabs. Hero health and attack equal the definition's step multiplied by instance level. Attack speed means attacks per second; generation cooldown means seconds. Spawn limits, projectile speed, radii, buff positions, starting inventory, economy and progression limits are CSV settings.

## Prototype assumptions that can be changed

- Boss attacks all units within radius 5 every attack interval. Silence pauses its attack timer. This is the proposed default because the GDD does not specify boss targeting.
- Unit contact damage consumes the unit. Each projectile rolls critical chance at fire time.
- A buff refreshes its own duration; matching buffs do not multiply repeatedly. The gold cube's type is random.
- Each level requires expStep XP. Material XP equals half the XP spent reaching its current level, rounded down, plus its type's baseExp; unspent remainder is excluded. Equipped material cannot be consumed. Version-1 saves migrate by preserving total invested XP under the new thresholds, with the previous file retained as backup after the next write.
- Recruitment is uniform across six types, costs 100 local coins, and each win awards 120. These prototype economy values fill the wireframe's gacha/recruit screen; they are not prescribed by the GDD.
- A new save has 300 coins and eight level-1 heroes. Inventory has a 200-instance recruitment cap; hero level is capped at 100.
- Reaching the timer deadline loses before any further combat damage is processed. Completing stage 40 allows replaying stage 40.

Initial balance remains for development. The runtime campaign test completed all 40 stages using only recruitment and sacrifice upgrades funded by starting coins and victory rewards; see CampaignVerification.csv. This establishes a viable progression path, not final difficulty tuning. Audio, advanced feedback and visual polish remain later work.

## Firebase

Project `bossrushintern` was created in the user's account on 2026-12-05. Windows uses the official Firebase REST APIs and a desktop OAuth client with system-browser login, PKCE, random state and a loopback callback. Only openid/email/profile scopes are requested. ID and refresh tokens stay in memory. Authentication, save, download, confirmed local replacement and logout were verified from the running Unity game. See FIREBASE.md for setup, conflict handling and limits.

Stat reference review: the supplied idle-lotl project's BattleObjectBridge.Stats.cs separates base and temporary stat values; BattleStatus_AttackSpeedUp.cs expires temporary speed modifiers and refreshes matching status duration. This game follows the same separation of immutable definitions and temporary battle state, and refreshes matching buff durations. It keeps the GDD's simpler level-step formulas rather than importing that project's equipment/percentage-stat system. No reference art or unrelated code was copied for this review.

## Unity 6 compatibility

The reference ZBase revisions contain RuntimeInitializeOnLoadMethod decorations inside generic types, which Unity rejects. The embedded Foundation, Pooling, PubSub and Navigator packages remove only those invalid decorations and retain their normal static initialization. Domain reload stays enabled, which is required for this adaptation. Do not enable Enter Play Mode without domain reload until generic state reset has been designed and tested.

The Navigator fork requires explicit container manager, settings and container initialization; GameApp supplies these before opening any screen. UI resource loads are synchronous for the small local prefabs so a result screen cannot finish loading after its owning game has already been disposed.

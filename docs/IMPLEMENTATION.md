# Implementation decisions

The user's target is Windows PC in landscape orientation. The project uses Unity 6000.3.14f1, C#, built-in rendering, UGUI and the required ZBase packages. Graphics consist of Unity primitives.

## Playable offline scope

Six hero types with eight starter instances, five equipment slots, automatic unit generation, moving ranged units, critical hits, contact damage, a timed central boss, clickable buff cubes, damage numbers, unit health bars and generator cooldown bars. Hero sacrifices grant experience and can advance multiple levels. Local progress includes inventory, equipped instance IDs, stage and coins.

Screens: Home, Heroes, Recruit, Settings, Battle and Result. UIScreenNavigator manages and pools screen instances. Gameplay publishes HUD state and battle results through ZBase PubSub. ZBase Pooling supplies units, shots, pickups and floating damage text. Scene objects and UI prefab hierarchies are authored ahead of runtime by ProjectBuilder.

CSVReader imports the hero, ten authored boss and balance CSVs into GameDatabase. Stages 11–40 add linear health and attack increments to boss 10. Hero health and attack equal the definition's step multiplied by instance level. Attack speed means attacks per second; generation cooldown means seconds.

## Prototype assumptions that can be changed

- Boss attacks all units within radius 5 every attack interval. Silence pauses its attack timer. This is the proposed default because the GDD does not specify boss targeting.
- Unit contact damage consumes the unit. Each projectile rolls critical chance at fire time.
- A buff refreshes its own duration; matching buffs do not multiply repeatedly. The gold cube's type is random.
- The XP needed for the next level is expStep × current level. Material XP equals half its accumulated spent and unspent XP, rounded down, plus that material type's baseExp. Equipped material cannot be consumed.
- Recruitment is uniform across six types, costs 100 local coins, and each win awards 120. These prototype economy values fill the wireframe's gacha/recruit screen; they are not prescribed by the GDD.
- A new save has 300 coins and eight level-1 heroes. Inventory has a 200-instance recruitment cap; hero level is capped at 100.
- Reaching the timer deadline loses before any further combat damage is processed. Completing stage 40 allows replaying stage 40.

Initial balance is for development and has not been tuned across all 40 stages. Audio, advanced feedback and visual polish remain later work.

## Firebase work remaining

There is no configured Firebase project yet. Real login/logout, account linking, Firestore/cloud save conflict resolution and online integration tests are not implemented. Settings explicitly displays that state. No placeholder login is presented as successful authentication. Integrating Firebase next requires the user's Firebase project configuration and enabled authentication providers.

## Unity 6 compatibility

The reference ZBase revisions contain RuntimeInitializeOnLoadMethod decorations inside generic types, which Unity rejects. The embedded Foundation, Pooling, PubSub and Navigator packages remove only those invalid decorations and retain their normal static initialization. Domain reload stays enabled, which is required for this adaptation. Do not enable Enter Play Mode without domain reload until generic state reset has been designed and tested.

The Navigator fork requires explicit container manager, settings and container initialization; GameApp supplies these before opening any screen. UI resource loads are synchronous for the small local prefabs so a result screen cannot finish loading after its owning game has already been disposed.

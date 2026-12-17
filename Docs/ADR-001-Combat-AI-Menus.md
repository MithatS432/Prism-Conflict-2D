# ADR-001: Combat, Legion Armies, Menus and Super Powers

**Status:** Accepted
**Date:** 2026-12-16
**Deciders:** Project owner

## Context

The match already has legions, stats and capture zones. The next layer needs:

- a pause menu (Esc), an options menu (master volume, SFX volume, visual effects) and a trophies screen;
- player weapons (1/2/3: pistol, shotgun, SMG) and throwables (Z/X/C: grenade, flash, smoke) that shoot toward the mouse;
- 15 soldiers and 3 tanks per legion that spawn at their legion base, navigate around obstacles, fight and capture zones;
- majority based capture (5 green, 3 orange, 2 yellow: green captures, slower than alone);
- weapon and tank audio, effect slots the designer fills in;
- a legion specific super power charged by kills, and a death and respawn flow.

Forces: about 110 units at once, one scene, a 66 x 62 unit arena with static obstacles. Each legion already has its own physics layer, and same layer collisions are disabled in the project settings.

## Decisions

### 1. Friendly collision uses physics layers

Own units and own bullets pass through allies; enemies and enemy bullets are blocked. This is already true through the per legion layers (Red x Red ignored, Red x Blue collides). Projectiles take the shooter's layer and sweep with a `ContactFilter2D` built from `Physics2D.GetLayerCollisionMask(layer)` with triggers excluded, so they never hit allies, capture zones or other bullets. Explosions check `CombatRules.AreEnemies` because overlap queries ignore the matrix.

### 2. Data driven combat

`WeaponDefinition`, `ThrowableDefinition` (abstract, one subclass per effect), `UnitDefinition` and `SuperPowerDefinition` (abstract, one subclass per legion power) are ScriptableObjects. Balance changes are asset edits. New weapons or powers are new assets or subclasses, with no changes to the code that uses them (Open/Closed).

Runtime state lives in plain C# classes (`WeaponState` for ammo and reload, `CaptureProgress`, `GridPathfinder`), so MonoBehaviours only connect Unity to the logic.

### 3. Swept projectiles with pooling

Projectiles move in `Update` and cast a circle over the distance travelled each frame, so fast bullets cannot tunnel through 1 unit walls. They are recycled through a per prefab stack pool. Each projectile has a lifetime and is released on its first solid hit. The shotgun fires 5 pellets spread evenly across its cone.

### 4. Grid navigation: A*, clearance map, scheduled requests

Options considered:

| | Unity NavMesh (AI Navigation package) | Custom grid A* (chosen) |
|---|---|---|
| 2D support | Needs extra package and rotated surfaces | Native |
| Agent sizes | One mesh per agent type | One clearance map serves every size |
| Control over cost and budget | Low | Full |
| Complexity | Medium | Medium |

- `NavigationGrid` bakes a 0.5 unit grid from static colliders once at start, then a brushfire BFS distance transform gives each cell its clearance. Soldiers need 1 cell, tanks 2 to 3, all from the same data.
- `GridPathfinder` runs A* with octile heuristic, no corner cutting, a binary heap open list and generation stamped arrays, so it allocates nothing per search. It has a node budget, and when the target is unreachable it returns the path to the closest node.
- Paths are shortened with line of sight string pulling.
- Requests go through a queue capped at a few searches per frame, and one pending request per unit.
- `SpawnPlacer` spreads a legion around its base with a BFS ring search that respects clearance, keeps spacing between units and skips cells taken by live units.
- Enemy lookup uses `UnitSpatialIndex`, a uniform grid rebuilt once per frame in compressed sparse row form (counting sort), so a lookup touches only nearby cells.

### 5. Legion commander allocation

Every few seconds, and whenever a zone changes owner, each legion scores the zones:

- capture targets are worth more than zones it already holds;
- a partial capture of its own adds value.

The legion splits its units across zones in proportion to those scores, using the largest remainder method, then assigns units to zones greedily by distance. Each unit keeps its current zone unless another one is clearly better, so units don't keep switching. Units follow a small state machine: advance, hold (patrol inside the zone), engage.

### 6. Majority capture

`ZoneOccupancy` counts each legion's capable units. The legion with the most units fills the ring at:

`normal rate * (leader - runner-up) / total`

With 5 / 3 / 2 that is (5 - 3) / 10 = 20% of the speed green would have alone. If two legions tie for the lead, the ring does not move.

### 7. Audio and effects

- **Master volume:** `AudioListener.volume`.
- **SFX volume:** one pooled `SoundEffectPlayer` applies it to every gameplay sound. It caps the number of voices, steals the oldest voice when all are busy, and throttles repeats of the same clip.
- **Pause:** `AudioListener.pause`. Music keeps playing (`ignoreListenerPause`).
- **Visual effects:** every effect goes through `VisualEffects.Spawn`, which respects the options toggle and returns the instance to a per-prefab pool when its particles finish, so repeated effects are not created and destroyed each time. Effect slots are left empty for the designer. Smoke clouds are gameplay and always show.

### 8. Super powers (proposal)

Each power fills from kills (soldier 10%, tank 25%, scaled by the Ability Cooldown stat) and is used with Q.

| Legion | Power | Why it fits |
|---|---|---|
| Crimson | Artillery Strike: 8 shells around the cursor | Offense and fire |
| Azure | Bulwark: +80% armor, -50% explosive damage to allies nearby | Defense |
| Emerald | Combat Drone that orbits and shoots | Drone and tech traits |
| Solaris | Blitz: speed, free sprint, faster reload for allies nearby | Mobility |
| Violet | Phantom Cloak: invisible to enemies, +50% critical damage | Stealth and crits |
| Amber Forge | Forge Turret: an auto turret with heavy shells | Turret and vehicle traits |

### 9. Death and respawn

`UnitLifecycle` hides a dead unit (renderers, colliders, behaviours), waits, asks a spawn locator for a free spot near the legion base, revives it with full health and stamina and shows it again. The same component serves the player (3 s, Death panel countdown) and AI units (soldiers 8 s, tanks 20 s), so armies keep their size during a 20 minute match.

## Consequences

**Easier:**
- Balancing (asset edits).
- Adding weapons, throwables, unit types or powers.
- Changing friendly fire rules in one place.

**Harder:**
- Moving obstacles at runtime need a grid re-bake (`NavigationGrid.Bake`).
- AI is tactical, not strategic: no flanking or retreat yet.

**Revisit:**
- Player versus player when multiplayer arrives.
- AI use of throwables.
- Pooling for AI units if the counts grow.

## Action Items

1. [x] Core services: pause, settings, audio, effects
2. [x] Weapons, projectiles, throwables, explosions
3. [x] Navigation grid, A*, spawn placement, spatial index
4. [x] Unit AI, commanders, force spawner, majority capture
5. [x] Super powers, death and respawn, HUD
6. [ ] Designer: assign effect prefabs in the weapon, throwable, unit and power assets

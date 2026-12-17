# 🌈 Prism Conflict 2D

**Real-time 2D top-down war game** — 6 colour legions, 5 capture zones, one battlefield. Pick your legion, fight alongside your army of soldiers and tanks, and hold the most ground when the clock runs out!

![Unity](https://img.shields.io/badge/Unity-6000.3.30f1-black?logo=unity)
![Platform](https://img.shields.io/badge/Platform-Windows-blue)
![Render](https://img.shields.io/badge/Render-URP%202D-orange)
![Status](https://img.shields.io/badge/Status-Core%20Complete-brightgreen)

---

## 🎯 Core Gameplay Loop

- Choose one of 6 legions, each with its own strengths, trade-offs and super power  
- Fight alongside your AI army: 27–33 soldiers (Assault, Shotgun, SMG) and 3 tanks (Light, Battle, Heavy) per legion  
- Capture zones A–E; every zone you hold makes your whole legion stronger  
- Kill enemy soldiers and tanks to charge your super power  
- Switch between 3 weapons and 3 throwables  
- When the 20-minute match ends, the legion holding the most zones wins  

---

## 🧠 Core Systems Overview

### 🎮 Match Flow (MatchFlow / MatchState / MatchScoreboard)

- Match starts only after every army is deployed, so nobody moves early  
- 20-minute match timer  
- Kill tracking per legion (enemy soldiers and enemy tanks)  
- Game freezes on time-up and a results board fades in  
- Standings: most zones first, then most kills  
- Play Again reloads straight into legion selection  

---

### 🏳️ Legion System (LegionDefinition / LegionRoster / LegionEffectBoard)

- 6 legions, each defined as a ScriptableObject  
- Passive stat modifiers per legion (bonuses and penalties)  
- Legion-wide effects from captured zones applied to every member  
- Allied units and bullets pass through each other, enemies collide  

| Legion | Motto | Strengths | Trade-off | Super Power |
|--------|-------|-----------|-----------|-------------|
| **Crimson** | Power Through Fire | +15% weapon damage, faster sprint after taking damage | Lower max health | Artillery Strike |
| **Azure** | Stand Your Ground | +20% armor, less explosive damage, more max health | Slightly slower | Bulwark |
| **Emerald** | Technology Wins Wars | Faster reload, shorter cooldowns, stronger drones | — | Combat Drone |
| **Solaris** | Speed Is Survival | +20% movement speed, faster weapon handling, longer sprint | — | Blitz |
| **Violet** | Strike From The Shadows | Stealthier movement, stronger smoke, more critical damage | Shorter sight range | Phantom Cloak |
| **Amber Forge** | Machines Never Tire | Tougher vehicles, faster repair, stronger turrets and heavy weapons | — | Forge Turret |

---

### 🗺️ Capture Zone System (CaptureZone / ZoneOccupancy / CaptureZoneReward)

- 5 zones (A–E) with their own rewards  
- Majority-based capture: the legion with the most units in a zone takes it  
- Capture speed grows with unit count and dominance  
- Zone ownership broadcast through events (HUD, minimap, announcer, AI)  

---

### 🤖 AI System (BattleDirector / LegionCommander / UnitBrain / UnitMotor)

- One commander per legion that values zones and assigns units to them  
- Instant re-planning when a zone changes owner or the match starts  
- Vision-based target selection with engage / disengage hysteresis  
- Path following with separation so units don't stack up  
- Soldiers and tanks respawn at their legion base after a delay  

---

### 🧭 Navigation System (NavigationGrid / GridPathfinder / PathService)

- Grid-based A* pathfinding with a binary heap  
- Path requests queued and processed under a per-frame node budget  
- Spatial index (bucket grid) for fast nearby-unit queries  
- Spawn placement with reservations so units never spawn inside each other  

---

### 🔫 Combat System (WeaponFiring / Projectile / Explosion)

- 3 player weapons: Gun, Shotgun (5-pellet spread), SMG (automatic)  
- Ammo, reload and ammo rewards on kills  
- Projectiles with lifetime, destroyed on any collider hit  
- Area explosions with damage falloff  
- Destroyed tanks explode and damage everything nearby  
- Hit effects and blood for soldiers and players  

---

### 💣 Throwable System (FragGrenade / FlashGrenade / SmokeGrenade)

- **Grenade:** area explosion damage  
- **Flash Grenade:** blinds units in range  
- **Smoke Bomb:** blocks vision, units inside get dizzy (camera sway) until they leave  

---

### ⚡ Super Power System (SuperPowerDefinition / AbilityController)

- Charges with every enemy soldier and tank killed  
- "Power Ready" banner when full  

| Power | Legion | Effect |
|-------|--------|--------|
| **Artillery Strike** | Crimson | Calls 8 shells on the aimed area after a short warning |
| **Bulwark** | Azure | +80% armor and 50% less explosive damage for you and nearby allies (8 s) |
| **Combat Drone** | Emerald | A drone shoots the closest visible enemy (15 s) |
| **Blitz** | Solaris | 45% faster movement, 50% faster reloads and swaps, longer sprint (7 s) |
| **Phantom Cloak** | Violet | Enemies can't see you unless right next to you, +15% speed, stronger crits (7 s) |
| **Forge Turret** | Amber Forge | Builds a turret that guards the aimed spot (20 s) |

---

### 📈 Stat System (StatSheet / StatModifier / TemporaryModifiers)

- Every value (damage, armor, speed, vision, reload…) resolved through stats  
- Flat and percentage modifiers from legions, zones and powers  
- Timed boosts, cleared on respawn  

---

### 🖥️ UI & Feedback

- Neon health and stamina bars with a white damage trail  
- Floating damage numbers in the colour of the legion that was hit  
- Minimap markers, capture zone HUD and weapon HUD  
- Death screen with 3-second respawn countdown  
- Pause menu (ESC) with Trophies and Options (master volume, SFX, VFX toggle)  
- End-of-match results board  

---

### ⚙️ Architecture

#### 🧩 Design Patterns

- Data-driven design with ScriptableObjects (legions, units, weapons, throwables, powers, zones)  
- Event-driven communication (unit deaths, damage, zone ownership, match start)  
- Strategy pattern for throwables and super powers  
- Object pooling (projectiles, effects, damage numbers)  
- Interface-based decoupling (IDamageable, ILegionMember, IResourcePool)  
- Modular component-based design  

---

#### 🧠 Performance Strategy

- No per-frame allocations on hot paths  
- Pooled projectiles, effects and damage numbers  
- Pathfinding spread across frames with a node budget  
- Spatial index instead of scanning every unit  
- Event-driven AI re-planning instead of constant polling  
- Distance-based sound culling  

---

## 🎮 Controls

| Key | Action |
|-----|--------|
| **WASD** | Move |
| **Left Shift** | Sprint (uses stamina) |
| **Mouse** | Aim |
| **Left Click** | Shoot |
| **1 / 2 / 3** | Gun / Shotgun / SMG |
| **R** | Reload |
| **Z / X / C** | Select Grenade / Flash Grenade / Smoke Bomb |
| **G / Right Click** | Throw |
| **Q** | Super power (when charged) |
| **← / →** | Browse legions |
| **Enter** | Select legion |
| **ESC** | Pause |

---

## 🛠️ Tech Stack

- Engine: Unity **6000.3.30f1**  
- Language: C#  
- Rendering: Universal Render Pipeline (2D)  
- Input: Unity Input System + Input Manager  
- UI: Unity UI (uGUI) + TextMeshPro  
- Architecture: Modular + Component-based + Data-driven  
- Target Platform: Windows  

---

## 📸 Screenshots

<p align="center">
  <img src="Assets/Screenshots/1.png" width="400"/>
  <img src="Assets/Screenshots/2.png" width="400"/>
</p>

<p align="center">
  <img src="Assets/Screenshots/3.png" width="400"/>
  <img src="Assets/Screenshots/4.png" width="400"/>
</p>

<p align="center">
  <img src="Assets/Screenshots/5.png" width="400"/>
  <img src="Assets/Screenshots/6.png" width="400"/>
</p>

<p align="center">
  <img src="Assets/Screenshots/7.png" width="400"/>
  <img src="Assets/Screenshots/8.png" width="400"/>
</p>

---

## 🚀 Status

- Core gameplay loop complete  
- 6 legions with unique stats and super powers  
- Capture zone system with legion-wide rewards  
- Legion AI with zone planning and A* navigation  
- 3 weapons and 3 throwables  
- Tank death explosions, flash and smoke effects  
- Damage numbers and damage trail health bar  
- Match end results and restart flow  
- VFX and audio feedback implemented  

---

## 📂 Main Scripts

- GameStarter  
- ChooseLegion  
- MatchFlow  
- MatchTimer  
- BasePlayer  
- PlayerCombat  
- GrenadeController  
- AbilityController  
- BattleDirector  
- LegionCommander  
- UnitBrain  
- UnitMotor  
- PathService  
- GridPathfinder  
- CaptureZone  
- Health  
- StatSheet  
- WeaponFiring  
- Projectile  

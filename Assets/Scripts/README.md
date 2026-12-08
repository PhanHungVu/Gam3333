# Script architecture

Gameplay code is split into systems. Each system is its own assembly (`.asmdef`), so the
compiler enforces which systems may know about which. Dependencies only point **down**:

```
Sandbox ──────► everything below                    (test arenas: weapon bench, Zoo)
UI ───────────► Presentation, Mission, Player, Enemy, Weapons, Combat, Parts, Core
QuestBoard ───► Mission, Combat, Parts, Core
Presentation ─► Player, Enemy, Weapons, Combat, Parts, Core
Mission ──────► Player, Enemy, Spawning, Navigation, Weapons, Combat, Parts, Core
Player ───────► Weapons, Combat, Parts, Core        (Player and Enemy never reference each other)
Enemy ────────► Spawning, Navigation, Weapons, Combat, Parts, Core
Spawning ─────► Navigation, Combat, Parts, Core
Weapons ──────► Combat, Parts, Core
Combat ───────► Parts, Core
Parts ────────► Core
Navigation ───► Core
Core
Editor (all Editor/ folders) and Tests ──► everything
```

| Folder | Assembly | Owns |
| --- | --- | --- |
| `Core/` | `Lithomachia.Core` | `GameplayGate` (mission over / paused), `PlayerLocator` (the one way to find the player), `MathCheck`, `SceneManagerScript`. |
| `Parts/` | `Lithomachia.Parts` | What a mech is made of: `PartData` stats, `Part` items (ammo, cooldown, loot rolls), `EquipManager`, sockets, pickups. |
| `Combat/` | `Lithomachia.Combat` | Health and teams, hit resolution (`CombatBlast`), projectiles, accuracy maths, hitstop, damage modifiers, death ragdolls. |
| `Weapons/` | `Lithomachia.Weapons` | Turning a part into a weapon: `RangedAttack`, the module hooks and the weapon modules, the weapon rig animator. |
| `Navigation/` | `Lithomachia.Navigation` | Walkable grid and terrain height (`NavGrid`, `NavTerrain`) and the shared `FlowField` toward the player. |
| `Spawning/` | `Lithomachia.Spawning` | `SpawnDirector`, waves and budgets, spawn points, rings and roaming spawners. |
| `Player/` | `Lithomachia.Player` | The player mech: `MechCombat` (weapon user), melee, input, movement, camera, targeting, abilities, stats. |
| `Enemy/` | `Lithomachia.Enemy` | Enemy agents, attacks, Behavior Graph nodes, horde coordination, drops, enemy playtest tools. |
| `Mission/` | `Lithomachia.Mission` | Level generation and chunks, objectives (KOTH, escort, elimination, extract), mission flow and outcome, results screen. |
| `Presentation/` | `Lithomachia.Presentation` | Combat feedback (hit VFX/audio, trails, vignette), boost/movement presentation, upper-body animation. |
| `QuestBoard/` | `Lithomachia.QuestBoard` | The pre-mission stone board: quests, progression, starter torso, mission launch. |
| `UI/` | `Lithomachia.UI` | HUD (weapons, abilities, health, damage direction, objective markers), menus, part-swap UI, `MechPlayerRig`. |
| `Sandbox/` | `Lithomachia.Sandbox` | Test arenas: the greybox weapon bench and the Zoo pads and enemy waves. |
| `Editor/` + every `*/Editor/` | `Lithomachia.Editor` | Authoring tools (system `Editor/` folders join it through `Lithomachia.Editor.asmref`); shared helpers in `EditorAuthoring`. |
| `../Tests/Editor/` | `Lithomachia.Tests.Editor` | The batch `*Checks` suites. |

## How systems talk without referencing each other

A lower system publishes a small contract; a higher system implements it.

| Contract | Defined in | Implemented by | Used for |
| --- | --- | --- | --- |
| `IGameplayLock`, `IPauseMenu`, `GameplayGate` | Core | `MissionOutcomeController`, `MissionPauseMenu` | Stop combat/AI/input when the mission ends or the game is paused. |
| `PlayerLocator` | Core | (the object tagged Player) | Enemies, spawners, flow field and objectives find the player without a player type. |
| `IPartCarrier` | Parts | `CombatHealth` | Loose parts roll loot stats; carried ones don't. |
| `IWeaponRig` | Parts | `MechWeaponAnimator` | Per-rig socket attachment corrections. |
| `IPickupPromptView` | Parts | `PartSwapWorldHudPresenter` | World-space pickup prompt replaces the screen popups. |
| `ICharacterBody` | Combat | `MechMovementController`, `EnemyAgent` | Tell characters from scenery; corpse velocity. |
| `IKnockbackReceiver` | Combat | `MechMovementController`, `EnemyAgent` | Melee push on enemies, enemy charges on the player. |
| `IMeleeImpactSource` | Combat | `MechCombat` | Melee strikes that shove survivors and launch kills. |
| `IDeathDropHandler` | Combat | `EnemyPartDrop` | Drop loot before the ragdoll is built. |
| `IWeaponUser` | Weapons | `MechCombat` | Everything a weapon needs from whoever wields it. |
| `IWeaponCarrier`, `IWeaponIdleArbiter` | Weapons | `EnemyAttack`, `MechWeaponIdle` | Weapon rig animation ownership and idles. |
| `IHookPullReceiver` | Weapons | `MechMovementController` | Hook reels its wielder in. |

## Weapons: a part plus modules

A weapon is a `Part` (identity, `PartData` stats: damage, fire rate, range, ammo, splash) plus any
number of `WeaponModule` components. With no modules a part is a plain projectile, splash or melee
weapon driven only by its stats. Modules hook into the attack pipeline:

```
attack admitted ─► IWeaponAction? ── yes ─► module performs the whole attack
                       │ no
                       ├─ ranged ─► IShotPattern ─► RangedAttack.Fire ─► IProjectileModifier
                       │                                  └─ on impact ─► IProjectileImpactHandler
                       └─ melee ──► IMeleeProfile (hit box, strikes) ─► IDamageDealtHandler
aiming / crosshair also reads ISpreadProfile
```

| Module | Hook | Used by |
| --- | --- | --- |
| `ShotgunPattern` | `IShotPattern`, `ISpreadProfile` | Shotgun |
| `SalvoPattern` | `IShotPattern` | Katyusha |
| `SpreadProfile` | `ISpreadProfile` | Minigun |
| `ArcTrajectory` | `IProjectileModifier` | Mortar (works for enemies too) |
| `HookPull` | `IProjectileImpactHandler` | Hook |
| `MeleeHitboxProfile` | `IMeleeProfile` | Hammer, Spear, Supersword, Scythe, Punchy Arm (`strikes = 3`) |
| `Lifesteal` | `IDamageDealtHandler` | Scythe |
| `ShieldAction`, `RingSweepAction`, `TentacleStrikeAction`, `ChainLightningAction` | `IWeaponAction` (via `WeaponActionModule`) | Shield, Giant Rock, Tentacles, Tesla Coil |

To make a new weapon: create its `PartData`, put a `Part` on the prefab, and add the modules it needs.
A new behaviour is a new `WeaponModule` implementing one of the hooks; `MechCombat` never needs to
change. Action-style weapons derive from `WeaponActionModule`, which already handles cooldown/ammo
admission, target search, hitstop, timing and cancelling on drop or mission end.

`Weapons/Legacy/GreyboxArmWeapon` and `GreyboxShoulderWeapon` are inert data holders kept only so
prefabs from older branches can be converted with **Tools > Lithomachia > Migrate Legacy Greybox
Weapons** (batch: `-executeMethod LegacyWeaponMigration.RunBatch`). Delete them once every branch is migrated.

## Shared bases for repeated behaviour

| Base | Used by | Shares |
| --- | --- | --- |
| `WeaponActionModule` | Shield, ring, tentacle, chain lightning | Admission, timing, hitstop, cancel on drop. |
| `EquipmentHud` | `MechWeaponsHud`, `MechAbilitiesHud` | Finding the player and rebuilding when equipment changes. |
| `BoardPiece` | Board terrain, mission miniature, progress track | Board link, reduced motion, recovery after re-enable. |
| `ZooPad` | Zoo toggle, sound and menu pads | Step-on-and-press interaction and label. |
| `AudioVariation` | Player and enemy hit feedback | Random clip pick and pitch range. |

## Rules of thumb

- Put a class in the lowest system that can own it. If it needs a higher system, add a contract
  to the lower system instead of a reference upward.
- Presentation listens to gameplay events (`CombatVisualEvents`, `WeaponAttackStarted`, health events);
  gameplay never calls presentation.
- Behavior Graph nodes live in `Lithomachia.Enemy` (namespace `Lithomachia.EnemyBehavior`); their graph
  assets store that assembly name.
- Player details (controls, movement, camera, targeting): see [Player/README.md](Player/README.md).

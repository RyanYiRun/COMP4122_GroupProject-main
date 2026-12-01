# EVOTURE — COMP4122 Group Project

Survivor-like action roguelite for PC (Unity 2022.3.62f3c1, Windows, keyboard + mouse).

## Open the project

1. Unity Hub → **Add project from disk** → this folder.
2. Use editor **2022.3.62f3c1**.
3. Open `Assets/Scenes/SampleScene.unity` and press **Play**.
4. Select **Start Game** on the main menu to begin a run. Upgrade, Codex and Settings are placeholders.

Controls: **WASD** to move. Weapons fire automatically at the nearest enemy.

## What is playable now (combat vertical slice)

- One timed fight per node: 30 s on the first row of an act, then +15 s per row
  (capped at 120 s), driven by B's run flow; enemies spawn from the screen edges.
- Player: 100 HP, 0.5 s invulnerability after a hit, clamped to a 19.2 × 10.8 playfield.
- Three enemy types: **Grunt** (red, tanky), **Runner** (orange, fast and fragile),
  **Brute** (purple, slow and heavy, from wave 2).
- Automatic wand: fires a pooled projectile every 0.3 s at the nearest enemy in range;
  damage, knockback and hit flash.
- Enemies have soft volume: they push each other and the player apart without any
  Rigidbody2D / Collider2D. Walking into a pack slows the player but never traps them.
- Killing enemies drops coins; coins are magnetised and collected on contact.
- HUD (C's `HudPresenter`) is hidden on the main menu, shows health and coins after the run
  starts, and shows its countdown only during Battle, Elite and Boss combat.
- Death freezes the run (`Time.timeScale = 0`); the run-over screen offers **Back To Menu**.

## Folder ownership (do not cross-edit)

| Owner | Files |
|---|---|
| A (combat / integration) | `Assets/Scripts/Combat/`, `Assets/Sprites/Combat/`, `Assets/Prefabs/Combat/`, `Assets/Scenes/SampleScene.unity` |
| B (flow / data) | `Assets/Scripts/Flow/` (run state machine, node map, shop economy, evolution data, save) |
| C (presentation / UI) | `Assets/Scripts/UI/`, `Assets/Art/`, `Assets/Audio/`, `Assets/Prefabs/UI/` |

`Assets/Scripts/Combat/Editor/CombatSceneSetup.cs` is an editor-only tool that
recreates the placeholder sprites, the four prefabs and the main scene.
Menu: **Tools > Combat > Build Prototype Scene**. It never ships in a build.

## Key scripts

- `PlayerController` — WASD movement, playfield clamp, crowd push.
- `PlayerHealth` — health, damage, invulnerability, death event.
- `Enemy` / `EnemyStats` — pooled chase AI, contact damage, knockback, hit flash.
- `EnemySeparation` — allocation-free soft collision (enemy-enemy and enemy-player).
- `AutoWeapon` / `Projectile` — nearest-target auto attack with a fixed-size projectile pool.
- `OrbitalBlades` — second weapon: blades orbit the player and hit on contact with a per-enemy
  cooldown. Locked in act 1, unlocked from act 2 onward by the run flow.
- `ShockwaveWeapon` — third weapon: a ring expands from the player every 3.5 s and damages
  everything it passes. Unlocked from act 3 onward.
- `CharacterBob` — tutorial-style squash and stretch: breathing while idle, a bounce while
  moving, layered on top of the Animator's sprite clips.
- `WaveDirector` — one timed wave per node, longer the further the row sits in the act,
  weighted enemy table, coin drops, pools.
- `Coin` / `CoinWallet` — pooled drops, magnet pickup, run currency.
- `RunHudSource` / `HudBinder` — aggregate game state into `HudSnapshot` and bind C's HUD.
- `RunDeathHandler` — freezes the run on death.
- `ComponentPool<T>` — prewarmed component pool; no runtime Instantiate/Destroy.

## Run flow (B)

The scene's `RunFlow` object drives the whole run:
map → node → shop after every fight → map … → boss → evolution → next act.
3 acts × 6 rows + boss; a fight is 30 s on row 1 and grows to about 1.5 min on row 6.

- `RunFlowController`: state machine. Implements C's `IRunFlowUiEvents`/`IRunFlowUiCommands`
  (shop, evolution) and B's `IRunMapEvents`/`IRunMapCommands` (`RunMapContracts.cs`).
- `MainMenuPresenter`: starts the run from the main menu; Upgrade, Codex and Settings are not wired.
- `NodeMap`: generator for the branching act map (Battle, Elite, Event, Shop, Boss).
  The first row is always Battle, a shop never follows a shop, and every node leads to the boss.
- `ShopEconomy`: 4 random offers from the unlocked pool. Prices rise 30% per act.
  Healing and reroll buttons are display-only and currently disabled.
  Each offer sells once. B validates every purchase.
- `FlowData.cs`: all content as plain C# data (shop items, evolution tree, events, achievements).
- `PlayerStats`: base stats plus modifiers, pushed to A's weapon, movement and health.
- `MetaSave`: progress across runs, stored in `evoture_meta.json` under
  `Application.persistentDataPath`. It holds unlocks and a capped +20 max-HP track.
  The file is written atomically, and a corrupt file is backed up and reset.
- `RunOverGui`: temporary IMGUI run-over screen (Victory / Run Over, Back To Menu).
  `RunFlowController` adds it at runtime. Replace it with a C panel bound to `IRunMapEvents.RunEnded`.

Editor tools:
- **Tools > Flow > Add Run Flow To Scene** adds MainMenu, RunFlow, Shop and Evolution to the open scene.
  It turns off the preview harnesses and extra EventSystems. It is idempotent.
- **Tools > Flow > Run Self-Check** checks map, stat, shop, evolution-data and save logic.

Hooks B added to A's combat code (agreed exception to folder ownership):
- `WaveDirector`: `ExternallyDriven`, `StartWave(...)`, `SpawnExtra(stats)`, `ClearField()`,
  `WaveEnded`, `WaveActive`. With `ExternallyDriven` false it behaves exactly as before.
- `Enemy.Spawn(..., healthScale = 1)` and `Coin.CollectNow()`.
- `AutoWeapon`: public stat properties and `ProjectilesPerShot` (fan spread).
- `PlayerController.MoveSpeed`, `PlayerHealth.DamageTakenMultiplier` and `SetMaximumHealth`.

## Build

`File > Build Settings` already contains `SampleScene`.
Target **Windows x64**, output to `Builds/Windows/COMP4122.exe`.
The current build is in `Builds/Windows/` (not committed; share it separately).

## Notes

- Art and audio are CC0 Kenney packs (`Assets/Art`, `Assets/Audio`).
- Gameplay numbers live in plain C# classes and serialized fields — no ScriptableObjects,
  so three people can merge without asset conflicts.
- `Library/`, `Builds/`, `Logs/`, `Screenshots/` are git-ignored.

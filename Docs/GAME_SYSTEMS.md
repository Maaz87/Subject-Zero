# Subject Zero: game systems design

How the player systems added in the systems pass work: objectives, saving, inventory, the held-item HUD, the map, collectibles, trophies and the menus.
Everything new lives in `Assets/Scripts/Systems2` and starts by itself; no scene has to hold any of it.
`SZRuntime` creates one persistent object, `SZ Systems`, beside the existing `GameSystems` prefab.

## Controls

| Key | Action |
|---|---|
| WASD, Shift, mouse | Move, sprint, look |
| E | Interact |
| F / R | Flashlight on/off, swap battery |
| Left mouse | Throw the tin (when it is in hand) |
| Mouse wheel or 1 to 4 | Change the item in hand |
| I | Inventory (items) |
| Tab | Files (documents and tapes) |
| J | Objectives journal |
| M | Map |
| Esc or P | Pause menu |
| F5 / F9 | Quicksave / quickload |
| Q / E (in menus) | Previous / next tab |

## Objectives

Objectives follow the story flags the game already saves (`GameState.collected`), so they never get out of step with the world.
They are listed in order in `ObjectiveDatabase`.
The current objective is the first one that is not done. An objective also counts as done when any later objective is done, so starting a wing directly, or loading an old save, never shows a stale goal.

| # | Chapter | Objective | Done when |
|---|---|---|---|
| 1 | Prologue: The Hub | Find a light | Flashlight taken |
| 2 | | Find the REC. key | `HasRecKey` |
| 3 | | Find a fuse | `HasFuse` |
| 4 | | Restore the power | `PowerRestored` |
| 5 | | Get past the Ward C shutter | Ward visited |
| 6 | Chapter 1: Ward C | Find a way out of Ward C | `ward_keyring` |
| 7 | | Open the staff door in Records | Staff visited |
| 8 | Chapter 2: Staff wing | Find Dr. Vance's office | Doctor visited |
| 9 | | Find the archive key | `arch_key` |
| 10 | | Open drawer 14-C | `a2_8_read` |
| 11 | | Get down to the basement | Basement visited |
| 12 | | Collect the three fuses (0/3) | all `fuse_*` taken |
| 13 | | Restore the basement power | `basement_power` |
| 14 | Chapter 3: Treatment | Enter the Treatment wing | Treatment visited |
| 15 | | Piece together the sessions (0/5) | `a3_1` to `a3_5` |
| 16 | | Watch the control room footage | `a3_6` |
| 17 | Chapter 4: Procedure | Enter the Procedure wing | Procedure visited |
| 18 | | Go down to the procedure floor | `a3_8_done` |
| 19 | | Decide | (the ending) |

- **On screen:** a new objective shows as a banner at the top left and stays dim under the battery bar. J shows it again.
- **Hints:** if the objective has not changed for 4 minutes, the journal shows a hint line for it. Hints can be turned off in Options.
- **Map marker:** where an objective has a place in the current wing, the map marks it.

## Saving

- **Slots:** one autosave slot (checkpoints, scene changes), one quicksave slot (F5, loaded with F9) and three manual slots (pause menu, Save Game).
  - Files are `saves/auto.json` and `saves/slot1.json` to `slot3.json` under `Application.persistentDataPath`.
  - Each save also writes a 320×180 thumbnail (`.png`) taken from the player camera, so menus never appear in it.
- **Safe writes:** each file is written to `.tmp` first, the old file is kept as `.bak`, then the temp file is swapped in.
  - Reading falls back to `.bak` if the main file is missing or does not parse.
  - A broken file never crashes the menu; the slot just shows as damaged.
- **What is saved:**
  - Scene, position and facing.
  - Story flags and pickups.
  - Documents.
  - Flashlight, charge and batteries.
  - Corruption.
  - Difficulty.
  - Play time.
  - The chapter and objective (for the slot card).
  - The item in hand.
  - The explored map of each wing.
  - A version number, so later builds can migrate old saves.
- **Old saves:** the old single `save.json` is moved into the autosave slot the first time the new system runs.
- **Continue** loads the newest save of any slot. **Load Game** lists every slot. **Restart checkpoint** (pause menu) reloads the autosave.
- **Trophies:** progress across all saves (trophies, the best marble count, endings seen) is kept separately in `profile.json`.

## Inventory and the item in hand

- **One source of truth:** the inventory is read from the systems that already own each item. Examples:
  - The flashlight comes from `FlashlightController`.
  - The keys come from `GameState` and story flags.
  - The tin comes from `ThrowableDecoy`.

  Saving and loading therefore cannot duplicate or lose an item.
- **Item list:** every item is described once in `ItemDatabase`, with its name, description, category and icon.
- **Icons:** rendered in Blender from the same models used in the game.
- **In hand:** the "In hand" card at the bottom right shows the selected item, its icon, name and the key to use it.
  - Picking something up puts it in hand.
  - The mouse wheel or keys 1 to 4 change it.

## Map

- **How each map is made:** the map of each wing is generated from the level's colliders, so it always matches the real layout.
  - It is drawn as a teal blueprint on the case-file panel.
  - Each image comes with its world bounds, in `Resources/SZ/Maps`.
- **What it shows:**
  - The player as an arrow.
  - Exits with the wing they lead to.
  - The objective marker.
- **Fog:** rooms you have not been near stay dark. What you have explored is saved per wing.

## Collectibles: the Lost Marbles

- **Where they are:** twelve glass marbles, two in each wing. They are hidden under beds, on high shelves and behind desks, and each has a faint glint (an Animator clip).
- **Tracking:**
  - Each marble is remembered like any other pickup, so it stays taken after a reload.
  - The Collection tab and the main menu's Extras screen show which ones were found.
- **Models:** the marbles are modelled in Blender in four glass colours.

## Trophies

Trophies are stored in the profile, so they stay earned across new games. A medal pops up at the top right when one is earned.

| Trophy | Tier | For |
|---|---|---|
| Lights On | Bronze | Restore the Hub's power |
| Visiting Hours | Bronze | Get out of Ward C |
| Case 14-C | Bronze | Read the court record |
| Wired | Bronze | Solve the basement fuse puzzle |
| Closed Circuit | Silver | Watch the control room footage |
| Out of Sight | Bronze | Hide in a locker |
| Lost and Found | Bronze | Find a marble |
| Full Set | Gold | Find all twelve marbles |
| Paper Trail | Silver | Collect 20 documents |
| It Was His | Gold | Ending: take it back |
| No One Called Him Cal | Gold | Ending: break it |
| Walk Out | Gold | Ending: walk out |
| Nightmare | Gold | Finish on Hard |

## Menus

- **Style:** all new screens use the existing look:
  - Liberation Sans, a bold italic title in `#00FFD2`.
  - A dark teal panel `(0.11, 0.24, 0.26, 0.61)`.
  - Teal outline buttons `(0.53, 0.85, 0.83)` that fill solid when selected.
  - Hospital-corridor background art behind full-screen menus.
- **Pause menu:**
  - Items: Resume, Save Game, Load Game, Restart Checkpoint, Inventory, Map, Options, Controls, Main Menu and Quit to Desktop.
  - A side card shows the chapter, the objective, the play time and the difficulty.
  - Restart Checkpoint, Main Menu and Quit ask for confirmation, and warn about anything not yet saved.
- **Options (main menu and pause):**
  - **Gameplay:** difficulty, subtitles, subtitle size, objective hints, crosshair.
  - **Controls:** mouse sensitivity, invert Y, and a key reference.
  - **Video:** quality preset, display mode, resolution, V-sync, field of view, brightness.
  - **Audio:** master and music volume.
- **Main menu:** adds Load Game and Extras (trophies and marbles) beside the existing buttons.

## Tests

`Assets/Tests/Editor` holds edit-mode tests for every system, run by Unity Test Runner (Window > General > Test Runner > EditMode):
- Save round trips, slots, backups and damaged files.
- Objective order and the done-if-later rule.
- Inventory derivation.
- Trophies and the profile.
- Map coordinates and the fog.
- Collectibles.
- Settings.
- A smoke test that loads every game scene and checks that it has a player, a spawn point and no missing scripts.

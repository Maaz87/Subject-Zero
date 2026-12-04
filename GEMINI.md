# Project Context: Subject-Zero (Unity 6000.3.24f1 URP)

## Overview
First-person psychological horror game built in Unity 6 URP.
We are currently executing Phase 1 (Steps 4–10) toward a Dec 4 playable build.

## Strict Git & Scene Guardrails (CRITICAL)
1. **NEVER modify, open-and-save, or touch `Level_Demo.unity`.** Two teammates are working on `Assets/Prefabs/Visuals/` and `Assets/Audio/` on separate branches; touching `Level_Demo.unity` causes unresolvable YAML merge conflicts.
2. **Test Scene:** Create and use `Assets/Scenes/Test_Phase1.unity` for testing all Phase 1 systems.
3. **Folder Ownership:**
   - Scripts: `Assets/Scripts/`
   - ScriptableObjects: `Assets/ScriptableObjects/`
   - Gameplay/UI Prefabs: `Assets/Prefabs/Interactables/` and `Assets/Prefabs/UI/`
   - Persistent Singletons: `Assets/Resources/GameSystems.prefab`
   - Do NOT edit files inside `Assets/Prefabs/Visuals/` or `Assets/Audio/`.

## Existing Architecture & Conventions (MUST FOLLOW)
- **Input System:** Uses `UnityEngine.InputSystem` (`PlayerInputs.cs` for gameplay actions, `Keyboard.current` for UI overlays). NEVER use legacy `UnityEngine.Input.GetKeyDown`.
- **Interaction Contract:** All world interactables MUST implement `IInteractable` (`string Prompt { get; }`, `void Interact(Interactor who)`) and `IPromptOptions` (`string ActionType { get; }`, `bool AlwaysShowWord { get; }`).
- **Player Locking:** To freeze player movement/look during UI overlays (documents, pause, hiding):
  - Set `PlayerLook.lookEnabled = false`, `PlayerMove.moveEnabled = false`, and `Interactor.enabled = false`.
  - **Cursor Rule:** `PlayerLook.cs` unlocks the cursor on `Escape` and re-locks on left-click. Keep cursor locked during in-world UI readers (use `W/S` or Up/Down arrows for scrolling); only unlock `Cursor.lockState = CursorLockMode.None` for true menu screens (`PauseMenu`).
  - **Same-Frame Press Guard:** Record `openedFrame = Time.frameCount` when opening a UI with `[E]` and ignore close inputs until `Time.frameCount > openedFrame + 1`.
- **Lore & Save Persistence:**
  - `FragmentInventory.Instance.Add(id, title, body)` automatically adds lore to the `Tab` journal and serializes into `SaveData.fragments` via `SaveSystem.cs`.
  - Keep `SaveData.cs` `[System.Serializable]` with primitive/list fields only.

## Roadmap (Execute One Step at a Time & Verify Zero Console Errors)
- **Step 4:** `DocumentData` (ScriptableObject) + `ReaderPanel` (TMP Canvas inside `GameSystems.prefab`) + `DocumentInteractable` (`IInteractable`, `IPromptOptions`).
- **Step 5:** `TapeData` (ScriptableObject with `AudioClip` + timed subtitle cues) + `SubtitleDisplay` (TMP HUD inside `GameSystems.prefab`) + `TapeInteractable`.
- **Step 6:** `HidingSpot` (`IInteractable`, smoothly lerps camera into locker/under-bed, sets `IsPlayerHidden` flag checked by `WardenAI.cs`).
- **Step 7:** `PauseMenu` (TMP Canvas inside `GameSystems.prefab`, `Time.timeScale = 0f`, unlocks cursor, Resume / Save / Main Menu).
- **Step 8:** `DifficultyGate` (ScriptableObject or `GameState` multiplier scaling `WardenAI` speeds/hearing and `CorruptionManager` rate).
- **Step 9:** Prefab Library (`Assets/Prefabs/Interactables/` base prefabs ready for visual mesh swaps).
- **Step 10:** Build verification (`Windows x64` `.exe` build test).

## Workflow Per Step
1. Read existing relevant scripts in `Assets/Scripts/` before writing new code. Only read files explicitly tagged with @ in the user prompt; NEVER run SearchText, FindFiles, or MCP scene/hierarchy queries unless asked.
2. Write clean, well-commented C# scripts using `TMPro` for all UI text.
3. Build the required UI/Prefabs in Unity Editor and wire all serialized references.
4. Check Unity Console and fix any compiler warnings or errors before reporting completion.

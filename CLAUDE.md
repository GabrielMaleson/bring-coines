# Dragon Strike: Claude notes

Unity 6 (6000.3, URP 2D), portrait mobile. Design source: the Notion GDD
(https://app.notion.com/p/GDD-402ebe90e7ac800abb19e259849fa3d6). **Read-only: never edit the GDD.** WebFetch can't read it (login-gated), so work from text the user pastes.

## Decision: Variation A (Variação A)

The game follows the Variation A GDD text the user provided (2026-11-25). It replaced an earlier endless red/blue prototype. Don't bring back mechanics from that prototype or from other variations unless the user asks.

### From the GDD
- **Concept:** a baby dragon defends its refuge from waves of human knights trying to capture it, using quick attacks and defenses.
- **Weak attack, vertical swipe:** precise and fast. Damages the closest enemy in reach.
- **Strong attack, horizontal swipe:** heavier and slightly slower. Area of effect: damages every enemy in reach, with less damage per enemy than the weak attack.
- **Parry, tap:** the only defense. Stuns the enemy for 2–3 s, and stunned enemies take extra damage.
- **Score:** enemies defeated (by tier) + run duration + items collected + combos.
- **Progression:** levels within worlds. A level runs from the start to a final enemy: about 3–5 min early on, 8–10 min later. Each level is faster, with a steeper speed scale, and adds new variants of the world's faction. Each world brings a new faction with its own moves and attacks.
- **World 1, knights:** they don't always die in one hit, and a parry sometimes defeats them or pushes them back to the start of the lane.
- **World 2, ninjas (not built):** disguises as civilians or travellers, or looking like one enemy while having another's abilities.
- **Known limitations the GDD lists:** static main character, early game feels like waiting, predictable waves, maybe too easy.

### Implementation choices (not in the GDD; confirm or change with the user)
- One lane. The dragon is static at the bottom, and enemies walk down and queue behind each other (`enemySpacing`), so the strong attack can hit a crowd.
- An enemy that reaches the dragon telegraphs a strike (`windupTime`, `windupIndicator`). The parry must be active when the strike lands.
- A strike that lands captures the dragon and ends the run. The rewarded-ad revive ("Mais uma chance") from the earlier prototype is kept: once per run, it clears the lane, gives brief invulnerability, and slows the game for a moment.
- Combo: defeats chained within `comboWindow` seconds. Each step after the first adds `comboStepBonus`.
- Items: only the score hook exists (`GameManager.RegisterItemCollected`). No pickup mechanic has been designed.
- Waves: groups of `WaveSize` enemies separated by `wavePause`. After `duration`, normal spawns stop. Once the lane is clear, `finalEnemy` spawns, and defeating it completes the level and unlocks the next one.
- Progress (highest unlocked level) and best score per level are saved in PlayerPrefs, keyed by the LevelData asset name.
- UI text is Portuguese (pt-BR).

## Code rules

- Everything is placed and wired by hand in the scene. No code builds GameObjects, UI or sprites at runtime; the only exception is the spawner instantiating enemy prefabs into pools.
- `GameManager` is the only hub. It holds the serialized references, calls `Init` on the systems in `Awake`, and ticks them in a fixed order in `Update`: input, dragon, enemies, HUD. Systems have no `Update` of their own (except `SafeArea`).
- Global tuning goes in `GameConfig`, per-level tuning in `LevelData`, and per-enemy stats on the enemy prefab.
- Combat outcomes live in `CombatRules`, which is pure and unit-tested. Change rules there and update `Assets/Tests/EditMode`.
- Keep comments to a minimum. No factory or helper scripts for things that belong in the scene.
- Commit `.meta` files: scene references depend on script GUIDs.

## Scripts (`Assets/Scripts/DragonStrike`)

| File | Role |
|---|---|
| `Core/GameManager.cs` | `GameState`, level flow, score/combo, save data, revive, camera shake |
| `Core/GameConfig.cs` | Global tuning: attacks, parry, input, lane, score, revive |
| `Core/LevelData.cs` | One level: world/level name, length, speed curve, waves, weighted enemy table, final enemy |
| `Combat/CombatRules.cs` | Gesture → action, strike resolution, stun damage |
| `Input/GestureInput.cs` | Plain C# class polled by `GameManager`. Swipes and taps, ignoring presses on the pause button. Keyboard: W/S/↑/↓ weak, A/D/←/→ strong, Space parry, Esc/P pause |
| `Player/DragonController.cs` | Dragon state machine, input buffer, attack and parry visuals |
| `Enemies/Enemy.cs` | Enemy prefab: tier, HP, speed, windup, parry defeat/push-back chances; advance → windup → strike, stun |
| `Enemies/EnemySpawner.cs` | Waves, per-prefab pools, lane queueing, final enemy |
| `UI/UIController.cs` | Panels, labels, button listeners (added in code) |
| `UI/SafeArea.cs` | Fits a RectTransform to `Screen.safeArea` |
| `Ads/IAdService.cs`, `Ads/MockAdService.cs` | Ad abstraction and a fake 1.5 s ad. A real SDK adapter implements `IAdService` |

## Scene setup

1. **Data:**
   - Assets > Create > Dragon Strike > **Game Config** (one).
   - Assets > Create > Dragon Strike > **Level**, one per level. Fill each level's enemy table (prefab, weight, `fromTime`) and its `finalEnemy`.
2. **Camera:** Main Camera, orthographic (size ≈ 6), at (0, 0, -10).
3. **Dragon:** a GameObject with `DragonController`, low in the lane (e.g. y = -3.5). Assign:
   - `body`: its SpriteRenderer.
   - `weakAttackVisual`, `strongAttackVisual`, `parryVisual`: child objects, inactive.
4. **Enemy prefabs:** one prefab per enemy type, each with `Enemy`. Set its stats and assign:
   - `body`: a SpriteRenderer.
   - `windupIndicator` and `stunIndicator`: child objects.

   Example knight variants: a basic knight with tier 1 and 1 HP; an armoured knight with tier 2, 3 HP, and some parry push-back chance. The final enemy has a high tier and high HP.
5. **Spawner:** a GameObject with `EnemySpawner` at the top of the lane, x matching the dragon (e.g. y = 7.5). Keep it unrotated at scale 1.
6. **Ads:** add `MockAdService` to any GameObject.
7. **UI:**
   - Canvas with a Canvas Scaler set to Scale With Screen Size, 1080×1920, match 0.5.
   - EventSystem with `InputSystemUIInputModule`.
   - A full-screen child with `SafeArea`, holding the five panels: Menu, HUD, Pause, Defeat, Level Complete.
   - Use TextMeshPro text and import TMP Essential Resources when prompted.
   - Add `UIController` and assign every field. **Leave the Buttons' OnClick lists empty**, since listeners are added in code.
8. **GameManager:** one GameObject. Assign:
   - `config`
   - `levels`, in play order
   - `dragon`, `spawner`, `ui`
   - `cameraTransform`: the Main Camera
   - `adService`: the `MockAdService` component

Every serialized reference is required. A missing one throws a `NullReferenceException` on Play. Keep `weakReach` ≥ `strikeDistance` so the weak attack can reach a striking enemy.

## Tests

Use Window > General > Test Runner > EditMode. The tests cover gesture mapping, strike resolution, stun damage, swipe classification, score formulas, reach/speed relationships between the attacks, level curves and the enemy table, and time formatting.

## Separate prototype: `Assets/Prototype`

A port of `Assets/previous html/Parry Dragon.html` (three-lane runner, speed as life), requested for a course assignment. It has its own assembly and namespace (`ParryDragon`) and its own hub (`RunnerGame`). It does not follow Variation A, so don't mix mechanics between the two. The code rules above apply. Scene setup, build steps and the assignment checklist are in `Assets/Prototype/README.md`.

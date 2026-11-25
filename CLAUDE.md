# Dragon Strike: Claude notes

Unity 6 (6000.3, URP 2D), portrait mobile. Design source: the Notion GDD
(https://app.notion.com/p/GDD-402ebe90e7ac800abb19e259849fa3d6). **Read-only: never edit the GDD.**

## Decision: Variation A (Variação A)

We are building Variation A only. Do not add mechanics from other variations unless the user asks.

- **Single lane.** The dragon never moves. Enemies run down the lane at it.
- **Horizontal swipe = Attack.** Hits the closest enemy within `attackReach`. Red dies. Blue counters, and the dragon is captured.
- **Vertical swipe = Parry.** Lasts `parryDuration`. A Blue strike is blocked and Blue dies. Red waits in front of the guard, then strikes as soon as it drops.
- **One hit = defeat.** There is no win condition. Score is survival time; the best time is saved.
- **Difficulty rises with time:** speed, spawn rate and Blue share (`GameConfig.SpeedAt / SpawnIntervalAt / BlueChanceAt`).
- **Pause** via the HUD button or Esc/P. The game auto-pauses when the app is backgrounded.
- **Rewarded ad, "Mais uma chance".** Once per run from the defeat screen. It clears the lane, gives 2 s of invulnerability, and slows the game, which then eases back to full speed.
- UI text is Portuguese (pt-BR).

## Code rules

- Everything is placed and wired by hand in the scene. No code builds GameObjects, UI or sprites at runtime; the only exception is enemy pooling, which instantiates prefabs.
- `GameManager` is the only hub. It holds the serialized references, calls `Init` on each system in `Awake`, and ticks them in a fixed order in `Update`: input, dragon, enemies, background, HUD. Systems have no `Update` of their own (except `SafeArea`).
- All tuning goes in the `GameConfig` ScriptableObject. No magic numbers in components beyond small visual constants.
- Combat outcomes live only in `CombatRules`, which is pure and unit-tested. Change rules there and update `Assets/Tests/EditMode`.
- Keep comments to a minimum. Don't add factory or helper scripts for things that belong in the scene.
- Commit `.meta` files: scene references depend on script GUIDs.

## Scripts (`Assets/Scripts/DragonStrike`)

| File | Role |
|---|---|
| `Core/GameManager.cs` | State machine (`GameState`), run stats, best time (PlayerPrefs), revive flow, camera shake |
| `Core/GameConfig.cs` | ScriptableObject with every tuning value |
| `Combat/CombatRules.cs` | Combat enums and attack/strike resolution |
| `Input/SwipeInput.cs` | Plain C# class polled by `GameManager`. Touch/mouse swipes, plus keyboard A/D/←/→ to attack, W/S/↑/↓ to parry, Esc/P to pause |
| `Player/DragonController.cs` | Dragon state (Idle → Attacking/Parrying → Recovering), input buffer, visuals |
| `Enemies/Enemy.cs` | Enemy prefab behaviour; its type (Red/Blue) is set on the prefab |
| `Enemies/EnemySpawner.cs` | Spawns at its own position, pools per prefab, enforces gap and streak cap |
| `World/ScrollingBackground.cs` | Scrolls its direct children down and wraps them |
| `UI/UIController.cs` | Panels, labels, button listeners (added in code) |
| `UI/SafeArea.cs` | Fits a RectTransform to `Screen.safeArea` |
| `Ads/IAdService.cs`, `Ads/MockAdService.cs` | Ad abstraction and a fake 1.5 s ad. A real SDK adapter implements `IAdService` |

## Scene setup

1. **Config:** Assets > Create > Dragon Strike > Game Config.
2. **Camera:** Main Camera, orthographic (size ≈ 6), at (0, 0, -10).
3. **Dragon:** a GameObject with `DragonController`, placed low in the lane (e.g. y = -3.5). Assign:
   - `body`: its SpriteRenderer.
   - `attackVisual`: a child placed in front of the dragon, inactive.
   - `parryVisual`: a child shield, inactive.
4. **Enemy prefabs:** two prefabs with `Enemy`, one with type Red and one with type Blue. Assign:
   - `body`: a SpriteRenderer.
   - `reachIndicator`: a child that shows when the enemy is in attack reach.

   Keep Red and Blue readable by shape as well as colour.
5. **Spawner:** a GameObject with `EnemySpawner` at the top of the lane, x matching the dragon (e.g. y = 7.5). Keep it unrotated at scale 1. Assign both prefabs.
6. **Background:** a GameObject with `ScrollingBackground`. Every direct child scrolls. Set `wrapBelowY` and `wrapDistance` to the tile layout (defaults: -8 and 16). Put static art, such as the road, outside it.
7. **Ads:** add `MockAdService` to any GameObject.
8. **UI:**
   - Canvas: Screen Space Overlay, with a Canvas Scaler set to Scale With Screen Size, 1080×1920, match 0.5.
   - EventSystem with `InputSystemUIInputModule`.
   - A full-screen child with `SafeArea`, holding the four panels: Menu, HUD, Pause, Defeat.
   - Use TextMeshPro text and import TMP Essential Resources when prompted.
   - Add `UIController` and assign every field. **Leave the Buttons' OnClick lists empty**, since listeners are added in code.
9. **GameManager:** one GameObject. Assign `config`, `dragon`, `spawner`, `background`, `ui`, `cameraTransform` (the Main Camera) and `adService` (the `MockAdService` component).

Every serialized reference is required. A missing one throws a `NullReferenceException` on Play.

## Tests

Use Window > General > Test Runner > EditMode. The tests cover combat rules, swipe classification, difficulty curves, a spacing guard (a full parry plus recovery must fit between enemies at top difficulty), and time formatting.

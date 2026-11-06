# Dragon Strike (working title) — Variação A

Top-down 2D mobile (portrait) endless runner. A baby dragon flees the kingdom on a **single lane**.
Swipe to fight: there's no win condition, and one hit means capture.

## Running it

Open the project in Unity 6, open `Assets/Scenes/SampleScene` (or any scene) and press **Play**.
Everything (camera, road, dragon, enemies, UI, EventSystem) is built at runtime by
`Bootstrap` whenever the scene has no `GameManager`, so no scene setup or prefabs are needed.

| Input | Action |
|---|---|
| Horizontal swipe (or A/D, ←/→) | **Atacar**: defeats **Red** (diamond) |
| Vertical swipe (or W/S, ↑/↓) | **Aparar**: blocks and defeats **Blue** (circle) |
| Pause button (or Esc/P) | Pause, with Continue / Give up (menu) |

## GDD → code

| GDD item (Variação A) | Implementation |
|---|---|
| Tempo: record + difficulty | `GameManager.ElapsedTime` drives `GameConfig.SpeedAt / SpawnIntervalAt / BlueChanceAt`; best time in `SaveData` |
| Pause | `GameManager.Pause/Resume/QuitToMenu`; auto-pauses when the app is backgrounded |
| Derrota | Any hit → `GameManager.OnDragonHit` → defeat screen |
| Linha única | Dragon is fixed; enemies spawn on one lane (`EnemySpawner`) |
| Swipe horizontal (Atacar) | `DragonController.Perform(Attack)` hits the closest enemy within `attackReach`. Red dies; Blue counters and hits the dragon |
| Swipe vertical (Aparar) | Parry window `parryDuration`. Blue's strike is blocked and Blue dies. Red **waits** until the guard drops, then strikes |
| Anúncio: save a defeat once | "Mais uma chance" on the defeat screen → rewarded ad → clears the lane, 2 s invulnerability, game slowed then eased back to full speed. Once per run |

All combat outcomes live in one pure function set, `Combat/CombatRules.cs`, which is unit-tested.

## Layout

```
Assets/Scripts/DragonStrike/
  Core/      GameManager (state machine + tick order), GameConfig (all tuning), Bootstrap, SaveData
  Combat/    CombatRules: attack/parry resolution
  Input/     SwipeInput: touch/mouse/keyboard via the Input System package
  Player/    DragonController: Idle → Attacking/Parrying → Recovering, with input buffering
  Enemies/   Enemy (Red/Blue, pooled), EnemySpawner (difficulty + streak cap)
  World/     ScrollingBackground, CameraShake
  Ads/       IAdService, MockAdService, AdServices (factory)
  UI/        UIController (menu, HUD, pause, defeat), UIFactory, SafeArea
Assets/Tests/EditMode   combat rules, swipe classification, difficulty curves, time format
Assets/Tests/PlayMode   full-run smoke test (capture → ad revive → pause → menu)
```

## Tuning

Every number is a field on `GameConfig`. To tweak them without touching code, use
**Assets > Create > Dragon Strike > Game Config** and save it as `Assets/Resources/GameConfig.asset`.
One test guards a key constraint: at top difficulty, enemies must still be far enough apart
to fit a full parry plus its recovery.

## Ads

The game only talks to `IAdService`. `MockAdService` simulates a 1.5 s ad; set its
`simulatedResult` to test the skipped and failed paths. For a real network (Unity LevelPlay,
AdMob, …), write one adapter implementing `IAdService` and return it from `AdServices.Create`.

## Art

Sprites are generated placeholders (`SpriteFactory`). Swap in real art by assigning sprites to
the `SpriteRenderer`s created in `DragonController.Init`, `Enemy.Init` and `ScrollingBackground.Init`.

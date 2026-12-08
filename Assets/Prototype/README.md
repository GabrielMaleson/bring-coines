# Parry Dragon prototype

Unity port of `Assets/previous html/Parry Dragon.html`: a three-lane runner where speed is your life. Reach 10x to win. Drop below the minimum speed, which rises every 10 seconds, and the dragon is captured.

It is independent from `Assets/Scripts/DragonStrike`: own assembly and namespace (`ParryDragon`), own scene. The only shared piece is the `SafeArea` component.

## Controls

| Action | Touch | Keyboard | Effect |
|---|---|---|---|
| Change lane | Swipe left/right | ←/→ or A/D | Dodge enemies and obstacles |
| Parry | Tap | Tap Space | Defeats the enemy ahead in your lane if it is within 1 s of impact (its zone turns yellow). +0.2x speed |
| Defend | Hold | Hold Space | Enemies pass through you, but speed drains faster the longer you hold. Does not stop obstacles |
| Pause | Pause button / Android back | Esc or P | |
| Start / retry | Button | Enter | |

## Scripts

| File | Role |
|---|---|
| `RunnerGame` | The hub: run state, speed, hits, parry, win/capture, hints. Initialises and ticks everything else |
| `RunnerConfig` | All balance values, including the five that were on the HTML start screen |
| `RunnerInput` | Touch, mouse and keyboard. Plain class, not a component |
| `RunnerPlayer` | Lane, defense, invulnerability and dragon visuals |
| `LaneSpawner` | Rows of enemies and obstacles, pooling, collision |
| `LaneEntity` | On the enemy and obstacle prefabs |
| `RoadScroller` | Scrolls the lane dashes |
| `RunnerFeedback` | Screen shake, particles, popups, sounds, vibration, fitting the camera to the lanes |
| `PopupText` | One floating text |
| `RunnerUI` | Panels, HUD and buttons |

## Scene setup

Every reference is required unless marked optional. Sprites are Unity's built-in shapes: **GameObject > 2D Object > Sprites > Square / Circle**.

### 0. Fix the render pipeline (once per project)

URP is installed but not active in this project, and its asset points to a missing renderer. Without this step, sprites using URP materials don't show.

1. Select `Assets/Settings/UniversalRP`. In Renderer List, replace the missing entry with `Assets/Settings/Renderer2D`.
2. Edit > Project Settings > Graphics: set Default Render Pipeline to `UniversalRP`.
3. Edit > Project Settings > Quality: set Render Pipeline Asset to `UniversalRP` on every quality level.

### 1. Scene and data

1. File > New Scene > **Lit 2D (URP)**. Save it as `Assets/Prototype/Prototype.unity`. Keep its Global Light 2D, or the sprites render black.
2. Assets > Create > **Parry Dragon > Runner Config**. The defaults are the HTML values.
3. Set the Game view to a portrait resolution, such as 1080×2340.
4. Main Camera: Orthographic, position (0, 0, -10), background `#14171F`. The size is set by code.

### 2. Road

1. Three Squares for the lanes: x = -1.6, 0, 1.6; scale (1.6, 14, 1); Order in Layer -10; colors `#1B2029`, `#181C25`, `#1B2029`.
2. An empty `Road` at (0, 0, 0) with **RoadScroller** (Row Spacing 0.9).
3. Inside it, an empty `Row` with two Squares: x = -0.8 and 0.8; scale (0.04, 0.45, 1); color `#3A4252`; Order in Layer -5.
4. Duplicate `Row` until there are 16. Select them all and type `L(-6.75,6.75)` in Position Y to space them 0.9 apart.

### 3. Dragon

An empty `Dragon` at (0, -3, 0), scale 1, with **RunnerPlayer**. Children, all at (0, 0, 0):

| Child | Sprite | Scale | Color | Order | Field |
|---|---|---|---|---|---|
| `Body` | Square | 0.44 | set by code | 10 | Body |
| `Shield` | Circle | 0.7 | `#BBF7D0`, alpha 90 | 9 | Shield |
| `ParryFlash` | Circle | set by code | `#FFD166`, alpha 150 | 8 | Parry Flash |

For final art, put the dragon sprite on `Body` and set Normal Color to white.

### 4. Prefabs

Both roots stay at scale 1 with **LaneEntity** on the root. Save them as prefabs in `Assets/Prototype/Prefabs` and delete them from the scene.

- **Enemy:** Type = Enemy.
  - Child `Body`: Circle, scale 0.44, `#E5383B`, Order 5. Assign to Body.
  - Child `ParryZone`: Square, Order 0. Assign to Parry Zone. Code sets its size and color.
- **Obstacle:** Type = Obstacle.
  - Child `Body`: Square, scale 0.44, `#8D93A0`, Order 5. Assign to Body.
  - Leave Parry Zone empty.

### 5. Spawner

An empty `Spawner` at (0, 6.5, 0), scale 1, with **LaneSpawner**. Assign the two prefabs.

### 6. Feedback

An empty `Feedback` at (0, 0, 0) with **RunnerFeedback** and an **AudioSource** (Play On Awake off). Assign Game Camera = Main Camera, Audio Source = its own, and these children:

- **Three Particle Systems:** `ParryBurst`, `HitBurst`, `WinBurst`. On each:
  - Duration 0.5, Looping off, **Play On Awake off**, Start Lifetime 0.4, Start Speed 4, Start Size 0.12, Simulation Space World.
  - Emission: Rate over Time 0, plus one Burst at time 0 (Count 20; 60 for `WinBurst`).
  - Shape: Circle, Radius 0.2, rotation 0.
  - Transform rotation (0, 0, 0). Unity creates them at X = -90, which would hide a 2D burst.
  - Renderer: Material `Sprite-Unlit-Default`, Order in Layer 20.
  - Start Color: `#FFD166`, `#FF6B6B`, `#4ADE80`.
- **Three popups:** 3D Object > Text - TextMeshPro (import **TMP Essentials** when asked). Width 4, Height 1, Font Size 2.2, centered, wrapping off, Extra Settings > Order in Layer 30. Add **PopupText**, assign Label to its own text, and put all three in Popups.
- **Audio clips (optional):** lane, parry, hit, win, capture. The game runs without them; visual feedback still covers every action.

### 7. UI

1. UI > Canvas, Screen Space - Overlay. Canvas Scaler: Scale With Screen Size, 1080×1920, Match 0.5. Add **RunnerUI** to the Canvas.
2. On the EventSystem, click **Replace with InputSystemUIInputModule** if the button is shown.
3. In the Canvas, add a full-stretch empty `SafeArea` with the **SafeArea** component.
4. In `SafeArea`, create four full-stretch panels in this order: `HUD`, `Menu`, `Pause`, `End`. `HUD` is an empty object without an Image. The other three have an Image, `#0A0C12` at alpha 210.

All text is **Text - TextMeshPro**. Turn off Raycast Target on HUD text and images. Leave every button's OnClick list **empty**: code adds the listeners.

**HUD**

| Object | Anchor | Position / size | Field |
|---|---|---|---|
| `DangerOverlay`: Image, red, alpha 50, plus **Canvas Group**. First child | Full stretch | 0 | Danger Overlay |
| `TopBar`: Image, `#080A0F`, alpha 180 | Top stretch, pivot (0.5, 1) | Height 290 | – |
| `SpeedText` 88 pt, in TopBar | Top left | (40, -60), 360×100 | Speed Text |
| `MinSpeedText` 60 pt, in TopBar | Top center | (0, -60), 260×100 | Min Speed Text |
| `TimeText` 72 pt, right-aligned, in TopBar | Top right | (-40, -60), 330×100 | Time Text |
| Three labels, 32 pt: "Velocidade", "Mínimo", "Tempo" | Above each value | y = -15, 300×45 | – |
| `MaxSpeedText` 32 pt, in TopBar | Top left | (40, -165), 400×45 | Max Speed Text |
| `GoalText` 32 pt, right-aligned, in TopBar | Top right | (-40, -165), 400×45 | Goal Text |
| `ProgressBar`: Image, `#3A4252`, in TopBar | Top stretch, pivot (0.5, 1) | y = -225, left/right 40, height 30 | – |
| `Fill`: Image, `#4ADE80`, in ProgressBar | Full stretch, all offsets 0 | – | Progress Fill |
| `MinMarker`: Image, `#FF6B6B`, in ProgressBar | Left, stretch vertically | x = 0, width 8, top/bottom -10 | Min Speed Marker |
| `HintText` 44 pt, centered | Top center | (0, -420), 1000×160 | Hint Text |
| `PauseButton`, label "II" | Top right | (-40, -320), 120×120 | Pause Button |

For the corner and center anchors, set the pivot to match (Shift+click the anchor preset).

**Other panels** (anchored to the center, buttons 520×150)

| Panel | Contents | Fields |
|---|---|---|
| `Menu` | Title with the game's name, 110 pt, y = 560. `InfoText` 44 pt, centered, y = 120, 960×600 (filled by code). Button "Começar", y = -420 | Menu Info Text, Start Button |
| `Pause` | Buttons "Continuar", y = 100, and "Reiniciar", y = -100 | Resume Button, Pause Restart Button |
| `End` | `EndTitle` 110 pt, y = 360. `EndStats` 48 pt, centered, y = 80, 960×300. Button "Reiniciar", y = -260 | End Title Text, End Stats Text, Retry Button |

Finally, assign the four panels to Menu Panel, Hud Panel, Pause Panel and End Panel.

### 8. Game

An empty `Game` with **RunnerGame**. Assign Config, Player, Spawner, Road, Feedback and Ui. Press Play.

## Android build (eliminatory requirement)

The project still has Unity's defaults: company `DefaultCompany`, product `bring-coines`, no icon, no package name and no scene in the build.

1. Unity Hub > Installs > 6000.4.0f1 > Add modules > **Android Build Support**, with OpenJDK and SDK & NDK Tools.
2. File > Build Profiles > Android > **Switch Platform**. In the Scene List, add `Prototype.unity` as the first scene and uncheck any other.
3. Edit > Project Settings > Player:
   - **Company Name**, **Product Name** (the name shown under the icon) and **Version**.
   - **Default Icon**: a square PNG, 1024×1024. Then, in the Android tab > Icon, fill the **Adaptive** icon's background and foreground too, since recent Android versions use it.
4. Player > Android tab:
   - Resolution and Presentation > Default Orientation: **Portrait**.
   - Other Settings > Identification: check **Override Default Package Name** and set `com.<company>.<game>`, lowercase, no spaces or hyphens.
   - Bundle Version Code: 1, raised with each delivery.
   - Scripting Backend **IL2CPP**, Target Architectures **ARM64**.
5. In Build Profiles, leave **Build App Bundle** off to get an APK. Turn it on only if an AAB is requested.
6. Install the APK on a phone and check the name and icon in the launcher, and the package name and version in the app's info screen.

## Assignment checklist

| Requirement | Where it is covered |
|---|---|
| Core mechanic via mobile input | Swipe, tap and hold in `RunnerInput` |
| Immediate response | Defense starts on touch down; the lane changes as soon as the swipe passes 6% of the screen width, without waiting for release |
| Clear goal at runtime | Goal hint at the start of each run, "Meta 10x", progress bar, and hints until the first parry and first dodge |
| Challenge | Scroll speed and minimum speed rise over time; defending costs speed |
| Feedback | Parry: flash, particles, light shake, popup, knockback. Hit: strong shake, particles, popup, blinking. Near capture: red pulse. Capture: vibration. Sounds once clips are assigned |
| Progress | Live speed, maximum, minimum and time, plus the progress bar with the minimum marked on it |
| Win / lose | 10x: "Vitória!". Below the minimum: "Capturado" |
| Retry | Resets in place, with no scene reload; enemies are pooled |
| HUD | Safe area, large text, pause button away from the play area |
| Coherent with TP1 | **Check this yourselves** against the TP1 document |
| Build settings | **To do by hand**, in the section above |

## Differences from the HTML

- 100 px became 1 unit. The portrait screen is taller, so enemies are visible for longer; the first row spawns earlier (`firstRowDistance`) to make up for part of it.
- Added for mobile or the assignment: touch controls, pause, hints, progress bar, shake, particles, sounds and the danger overlay.
- Parried enemies are knocked back instead of continuing down the lane.
- Collision covers the whole distance moved in a frame, so nothing passes through the dragon at high speed.
- The HTML help text said a parry gives +2.0x, but its actual default was 0.2. The port uses 0.2 and the menu text reads the value from the config.

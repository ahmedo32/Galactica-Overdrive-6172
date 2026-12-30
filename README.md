# Galactica Overdrive 6172

Galactica Overdrive 6172 is a Unity arcade-racing prototype that combines high-speed, three-lane racing with an aiming-based vehicle shooter. Drive through a multi-lap race, compete with rival cars, avoid hazards, and use the onboard cannon and Overdrive boost to stay ahead.

## Features

- Three-lane road with a curved, procedurally maintained track and lap markers.
- Three-lap race with a three-second starting countdown, live race position, and finish results.
- Four rival racers that compete alongside the player and react to cannon hits.
- Player hull health, collision knockback, road hazards, and Orb bombs.
- ORB encounter with lane-aware bomb targeting, a health bar, and a visible stunned state.
- Two selectable cannon modes: rapid fire and slower, stronger Power shots.
- Overdrive charged by racing actions such as near misses and overtakes.
- In-game pause, restart, and quit menu.
- Runtime-generated HUD and visual effects.

## Requirements

- Unity **6000.6.4f1** (Unity 6).
- The Unity Package Manager dependencies listed in [`Packages/manifest.json`](Packages/manifest.json). Unity resolves these when the project is opened.

The project uses the Universal Render Pipeline (URP), Unity's Input System, and uGUI.

## Open and run

1. Open Unity Hub and choose **Add** > **Add project from disk**.
2. Select the repository folder.
3. Open it with Unity **6000.6.4f1** and wait for package import and asset processing to finish.
4. Open [`Assets/Scenes/SampleScene.unity`](Assets/Scenes/SampleScene.unity) if it is not already open.
5. Press **Play** in the Unity Editor.

`SampleScene` is the project's enabled build scene. To make a player build, use **File > Build Profiles**, select the target platform, and build with the configured scene list.

## Controls

### Keyboard and mouse

| Action | Input |
| --- | --- |
| Accelerate | `W` |
| Brake / slow down | `S` |
| Steer | `A` / `D` |
| Drift | Hold `Left Shift` while steering at speed |
| Aim cannon | Mouse |
| Fire cannon | Hold left mouse button or `Left Ctrl` |
| Toggle Rapid / Power weapon mode | `Right Mouse Button` or `Tab` |
| Repair hull | Hold the mouse wheel button (middle click) |
| Activate Overdrive | `Space` |
| Pause / resume | `Esc` |
| Aim with keyboard | Arrow keys or `I` / `J` / `K` / `L` |

With neither `W` nor `S` held, the car returns toward its cruise speed.

### Gamepad

| Action | Input |
| --- | --- |
| Steer and accelerate / brake | Left stick |
| Drift | Hold East face button (B on Xbox-style controllers) while steering at speed |
| Aim cannon | Right stick |
| Fire cannon | Right trigger |
| Toggle Rapid / Power weapon mode | Left shoulder |
| Repair hull | Hold left trigger |
| Activate Overdrive | South face button (A on Xbox-style controllers) |

Pause and results screens support mouse interaction and keyboard/gamepad navigation. On the results screen, `Enter`, keypad `Enter`, `Space`, or the gamepad South button starts another race.

## How to play

On launch, a title screen leads into a scrolling story crawl. Press `Enter`, `Space`, click, or the gamepad South button to continue or skip. Restarting a race does not replay it.

The four rivals have their own styles:

| Rival | Style |
| --- | --- |
| Warden | Keeps close and moves to block your lane |
| Gumiho | Fastest, but slowed longer by cannon hits |
| Dokkaebi | Changes lanes constantly |
| Halla | Steady line, shrugs off cannon hits sooner |

1. The player and rivals wait at the start while the **3–2–1–GO** countdown runs.
2. Steer between the three lanes, accelerate or brake, and race through three laps.
3. Aim with the reticle and fire at rivals to slow them. Shooting does not eliminate rival cars.
4. Shoot Orb bombs before they hit the road. Watch the lane warning and the ORB health/status display.
5. Avoid hazards to preserve hull health. Colliding with another car causes knockback rather than hull damage.
6. Tuck in behind a rival to slipstream: speed builds over 1.2 seconds, and steering out once fully charged gives a short slingshot.
7. Near misses and overtakes charge Overdrive. Activate it when the meter has enough charge.
8. Finish first to win. Rivals keep their own pace, so braking or crashing can cost you places. If hull health reaches zero, the results screen shows the standings at the time of destruction.

### Weapon modes

- **Rapid** is the default mode. Hold fire for quick, lower-damage shots.
- **Power** fires larger, higher-damage shots with a longer cooldown. Its HUD indicator shows whether the shot is ready or recharging.
- Toggle modes with `Right Mouse Button` or `Tab`; gamepad users can use the left shoulder button.

### Repairing

Hold the repair button to restore hull health at 8% per second while the car keeps driving. The cannon cannot fire while repairing, so incoming Orb bombs can't be shot down. Release the button to resume firing.

### Drifting

Hold the drift button while steering at speed to start a slide in that direction. Steer into the slide to tighten the line, or against it to widen it. Keep drifting through a bend in the same direction, then release, to earn 10% Overdrive charge. Hitting a wall, hazard, bomb, or car cancels the drift with no reward.

### Overdrive

Overdrive is activated with `Space` and requires at least 50% charge. Charge is earned through near misses, overtakes, and clean drifts. The lower-left HUD shows charge; pressing the activation button before it is ready briefly displays a charging message.

## HUD and race flow

The race HUD is built at runtime by `RaceHud`. It displays speed, distance, lap, position, hull health, Overdrive charge, weapon mode, and ORB status when an ORB controller is present. `Esc` opens a pause menu with **Resume**, **Restart**, and **Quit**. Restart reloads the active scene and starts a fresh countdown.

The finish screen lists the player and active rivals in descending order of track distance. Completing the race in first place displays a win; other finishing positions display a loss. If the player is destroyed, the screen shows the player's place and the standings at that moment.

## Project layout

| Path | Purpose |
| --- | --- |
| `Assets/Scenes/SampleScene.unity` | Main playable scene and enabled build scene |
| `Assets/Scripts/Controllers/GalacticaCoreController.cs` | Player movement, hull, Overdrive, aiming, and firing |
| `Assets/Scripts/Race/RaceTrack.cs` | Track generation, lap markers, hazards, rivals, and standings |
| `Assets/Scripts/Race/RaceHud.cs` | Runtime HUD, countdown, pause menu, and race results |
| `Assets/Scripts/Race/RaceCamera.cs` | Camera follow behavior |
| `Assets/Scripts/RivalCar.cs` | Rival pacing, lane changes, collisions, and shot slowdown |
| `Assets/Scripts/Controllers/ObrBossController.cs` | ORB movement, damage/stun state, warnings, and bomb drops |
| `Assets/Scripts/OrbBomb.cs` | Bomb movement, interception, and player damage |
| `Assets/Scripts/CannonProjectile.cs` | Projectile movement, visuals, and hit damage |
| `Assets/Scripts/ObstacleHazard.cs` | Track obstacle damage behavior |
| `Assets/Scripts/Damageable/` | Shared damage interface and target implementation |
| `Assets/Projectile_Bullet.prefab` | Cannon projectile prefab |
| `Assets/OrbBomb_Prefab.prefab` | ORB bomb prefab |
| `Assets/InputSystem_Actions.inputactions` | Unity Input System action asset |
| `Assets/Settings/` | URP and volume configuration assets |
| `ProjectSettings/` | Unity project, input, and build configuration |

Several visual elements, including track sections, rivals, and HUD widgets, are assembled by scripts at runtime rather than placed as complete authored objects in the scene.

## Tuning notes

Gameplay values are primarily serialized fields in the controller scripts and prefab/scene components:

- Player movement and weapon timings: `GalacticaCoreController`.
- Projectile damage and lifetime: `CannonProjectile` and `Projectile_Bullet.prefab`.
- Rival pace and shot slowdown: `RivalCar`.
- ORB health, stun duration, and bomb timing: `ObrBossController`.
- Track length, lap count, lane width, and rival population: `RaceTrack`.

When changing a serialized default, check the scene and prefab for overrides; Unity uses the serialized scene/prefab value when one is present.

## Development and verification

- Use Unity's **Console** to inspect script compilation errors and runtime logs.
- Run the race in Play Mode to verify controls, HUD layout, pause/resume, weapon behavior, and race results.
- Use **File > Build Profiles** to validate and produce a player build for a target platform.

The project currently centers on a single playable scene; use `SampleScene` as the starting point for iteration.

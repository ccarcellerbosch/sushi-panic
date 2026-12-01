# Sushi Panic

A cozy mobile **merge + restaurant management** prototype built in Unity 6 (URP), run by round chef cats.
Portfolio project focused on gameplay architecture, mobile performance and game feel.

> 🚧 **In development.** Vertical slice in progress: see the [slice spec](docs/slice-spec.md) for scope, rules, budgets and milestones.

## Status

| Milestone | State |
|---|---|
| M0 · Slice spec | ✅ Done |
| M1 · Project setup | ✅ Done |
| M2 · Greybox, camera, gestures | ✅ Done |
| M3 · Domain core | ✅ Done |
| M4 · Merge loop in 3D, Feel module, pooling | ✅ Done |
| M5 · Cats, orders, serving, HUD | ✅ Done |
| M6 · Upgrades, Noodle unlock, new-dish banner, save | ✅ Done |
| M7 · Edit mode, shop, placement validation | 🔄 In progress |
| M8–M10 | ⏳ Planned |

## Tech

- Unity **6000.0.63f1**, Universal Render Pipeline (mobile renderer)
- Android · ARM64 · IL2CPP · Vulkan · portrait
- Input System, uGUI + TextMeshPro, Unity Test Framework
- No third-party runtime dependencies

## Architecture at a glance

| Assembly | Role |
|---|---|
| `SushiPanic.Domain` | Pure C# gameplay rules and the service registry, no Unity references (enforced by the compiler and by tests) |
| `SushiPanic.Feel` | Reusable, allocation-free game-feel primitives: springs, tweens, easing, shakes, arcs, pools |
| `SushiPanic.Game` | Unity layer: bootstrap, camera, input routing, views, UI, feedback, save |
| `SushiPanic.Editor` | Project setup, scene builder, build scripts, framing capture, tooling |
| `SushiPanic.Tests.EditMode` | Unit and architecture tests |

Highlights so far:
- **Gesture routing as a tested state machine:** a drag that starts on an item never moves the camera, a second finger turns a pan into a pinch, and leftover fingers are ignored until lifted.
- **Exact orthographic camera maths:** pan and pinch keep the world point under the finger fixed, solved analytically instead of with raycasts.
- **Scene built from code:** the greybox layout lives in `MainSceneBuilder`, so it is reviewable in diffs and rebuildable at will.
- **Rules apart from presentation:** the board, stations, gates, wallet, orders and floor are plain C# services. Views only mirror their events, so every rule is unit-tested without a scene.
- **One floor layout for placement and paths:** a piece can't overlap, cover the doorway or a station front, or cut any seat off from the entrance (a BFS flood on fixed buffers, cheap enough for every finger move). Customer cats walk an allocation-free A* on the grid that same layout writes, so no layout the player builds can strand a customer.
- **Procedural characters:** the cats hop, breathe, eat and cheer through a few lines of maths, with no rig and no animation clips.
- **Saves that can't break the game:** every service writes and checks its own part of a versioned save. Files are replaced atomically, and a damaged save is set aside instead of crashing. Stations recharge from UTC timestamps, so offline time needs no special case.
- **Zero allocations while playing, proven by tests:** dragging, merging, tapping and item motion are checked with Unity's GC-allocation constraint, and the development build shows bytes allocated per frame.

## Getting started

1. Open the folder with Unity **6000.0.63f1** (Android Build Support module required).
2. Open `Assets/_Project/Scenes/Main.unity` and press Play.
3. Build: **Sushi Panic → Build → Android (Development)**. The APK is written to `Builds/Android/`.

Command line (from the repo root):

```powershell
# EditMode tests
& "C:\Program Files\Unity\Hub\Editor\6000.0.63f1\Editor\Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults Logs/editmode-results.xml -logFile Logs/tests.log

# Development APK
& "C:\Program Files\Unity\Hub\Editor\6000.0.63f1\Editor\Unity.exe" -batchmode -projectPath . -buildTarget Android -executeMethod SushiPanic.Editor.BuildScript.BuildAndroidDevelopment -logFile Logs/build.log
```

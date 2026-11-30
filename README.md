# Sushi Panic

A cozy mobile **merge + restaurant management** prototype built in Unity 6 (URP), run by round chef cats.
Portfolio project focused on gameplay architecture, mobile performance and game feel.

> 🚧 **In development.** Vertical slice in progress: see the [slice spec](docs/slice-spec.md) for scope, rules, budgets and milestones.

## Status

| Milestone | State |
|---|---|
| M0 · Slice spec | ✅ Done |
| M1 · Project setup | ✅ Done |
| M2 · Greybox, camera, gestures | 🔄 In progress |
| M3–M10 | ⏳ Planned |

## Tech

- Unity **6000.0.63f1**, Universal Render Pipeline (mobile renderer)
- Android · ARM64 · IL2CPP · Vulkan · portrait
- Input System, uGUI + TextMeshPro, Unity Test Framework
- No third-party runtime dependencies

## Architecture at a glance

| Assembly | Role |
|---|---|
| `SushiPanic.Domain` | Pure C# gameplay rules, no Unity references (enforced by the compiler and by tests) |
| `SushiPanic.Feel` | Reusable, allocation-free game-feel primitives (springs, later tweens and shakes) |
| `SushiPanic.Game` | Unity layer: composition root, camera, input routing, views, UI, feedback, save |
| `SushiPanic.Editor` | Project setup, scene builder, build scripts, framing capture, tooling |
| `SushiPanic.Tests.EditMode` | Unit and architecture tests |

Highlights so far:
- **Gesture routing as a tested state machine:** a drag that starts on an item never moves the camera, a second finger turns a pan into a pinch, and leftover fingers are ignored until lifted.
- **Exact orthographic camera maths:** pan and pinch keep the world point under the finger fixed, solved analytically instead of with raycasts.
- **Scene built from code:** the greybox layout lives in `MainSceneBuilder`, so it is reviewable in diffs and rebuildable at will.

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

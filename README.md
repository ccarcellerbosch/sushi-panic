# Sushi Panic

A cozy mobile **merge + restaurant management** prototype built in Unity 6 (URP), run by round chef cats.
Portfolio project focused on gameplay architecture, mobile performance and game feel.

> 🚧 **In development.** Vertical slice in progress: see the [slice spec](docs/slice-spec.md) for scope, rules, budgets and milestones.

## Status

| Milestone | State |
|---|---|
| M0 · Slice spec | ✅ Done |
| M1 · Project setup | 🔄 In progress |
| M2–M10 | ⏳ Planned |

## Tech

- Unity **6000.0.63f1**, Universal Render Pipeline (mobile renderer)
- Android · ARM64 · IL2CPP · Vulkan · portrait
- Input System, uGUI + TextMeshPro, Unity Test Framework
- No third-party runtime dependencies

## Architecture at a glance

| Assembly | Role |
|---|---|
| `SushiPanic.Domain` | Pure C# gameplay rules, no Unity references (enforced by the compiler and by tests) |
| `SushiPanic.Game` | Unity layer: composition root, views, input, UI, feedback, save |
| `SushiPanic.Editor` | Project setup, build scripts, procedural asset kit, tooling |
| `SushiPanic.Tests.EditMode` | Unit and architecture tests |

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

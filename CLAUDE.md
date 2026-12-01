# Sushi Panic

Unity 6 (6000.0.63f1) URP mobile portfolio project: a cozy merge + restaurant management game.

- **What to build:** `docs/slice-spec.md` (scope, rules, numbers, budgets, milestones).
- **How to write the code:** before any code change or review, load two skills.
  - `unity-mobile-engineering` gives general practice. It is not tied to this game and is reusable in other projects.
  - `sushi-panic-architecture` covers what is specific to this repository.

## Commands

Run from the repo root in PowerShell, with the Unity Editor closed for this project. Logs go to `Logs/` (git-ignored).

```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\6000.0.63f1\Editor\Unity.exe"

# EditMode tests → Logs/editmode-results.xml
& $unity -batchmode -projectPath . -buildTarget Android -runTests -testPlatform EditMode -testResults Logs/editmode-results.xml -logFile Logs/tests.log

# Rebuild the generated Main scene
& $unity -batchmode -projectPath . -buildTarget Android -executeMethod SushiPanic.Editor.MainSceneBuilder.RebuildBatch -quit -logFile Logs/rebuild.log

# Render the camera at the Xiaomi 13T Pro resolution (default, zoomed out, full board with seated customers) → Logs/framing/
& $unity -batchmode -projectPath . -buildTarget Android -executeMethod SushiPanic.Editor.FramingCapture.CaptureBatch -quit -logFile Logs/capture.log

# Development APK → Builds/Android/
& $unity -batchmode -projectPath . -buildTarget Android -executeMethod SushiPanic.Editor.BuildScript.BuildAndroidDevelopment -logFile Logs/build.log
```

## Workflow

- One milestone per branch (`m<N>-<topic>`) and per PR to `main`. Each PR carries a device checklist.
- The generated scene is never edited by hand: change `MainSceneBuilder` and rebuild.

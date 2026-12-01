# Sushi Panic

Unity 6 (6000.0.63f1) URP mobile portfolio project: a cozy merge + restaurant management game.

- **What to build:** `docs/slice-spec.md` (scope, rules, numbers, budgets, milestones).
- **How to write the code:** before any code change or review, load two skills.
  - `unity-mobile-engineering` gives general practice. It is not tied to this game and is reusable in other projects.
  - `sushi-panic-architecture` covers what is specific to this repository.

## Commands

Run from the repo root in PowerShell. Logs go to `Logs/` (git-ignored).

### Editor open (default)

The user keeps the Unity Editor open on this project. Never start a second Unity on it, and never ask the user to close it. Drive the open Editor through the Unity CLI instead. The `com.unity.pipeline` package in `Packages/manifest.json` makes this possible; it runs on localhost and needs no sign-in.

```powershell
# Connected? Returns the Editor state (compiling, play mode…)
unity command "editor status"

# After editing scripts: recompile, wait for it, then read the errors
unity command "script recompile"
unity command "script recompile_status"
unity command "console get" --level error --tail 50

# EditMode tests (the default 30 s timeout cuts the suite short)
unity command "test run" --mode EditMode --timeout 600

# Rebuild the generated Main scene / framing capture → Logs/framing/ / development APK → Builds/Android/
unity command "editor invoke_menu" --path "Sushi Panic/Scene/Rebuild Main Scene"
unity command "editor invoke_menu" --path "Sushi Panic/Debug/Capture Framing"
unity command "editor invoke_menu" --path "Sushi Panic/Build/Android (Development)" --timeout 1800
```

- Use the menu items, or the methods behind them (`Rebuild`, `Capture`, `BuildAndroidDevelopment`). Never call a `*Batch` method in the open Editor: on failure it calls `EditorApplication.Exit(1)` and closes the user's Editor.
- Leave play mode first (`unity command "editor.playmode stop"`). The scene rebuild replaces the open scene without asking.
- A command that times out means the Editor is compiling, importing or showing a dialog. Check `editor status`. If a dialog is open, ask the user to answer it in Unity.
- Not connected (`unity pipeline list` shows no running Editor, or Safe Mode after a compile error): fix compile errors in the source and ask the user to reopen Unity. Use the batch commands below only when the user is not using the Editor.

### Editor closed (fallback)

These start their own Unity, so they fail while an Editor has this project open.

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

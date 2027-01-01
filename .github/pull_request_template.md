## Summary

Follow-up branch `feat/mobile-layout-and-support` (branched off `feat/rubiks-cube-learning-app` @ `a251d9c`) to make the 3×3 Rubik's Cube learning app responsive on both **mobile portrait** and **desktop/Editor landscape** viewports without overlapping the cube, fix 3D hint arrow clipping, add **Hide/Show** menu collapse and explicit **Zoom `-`/`+`** controls, and add Android/iOS build entry points ahead of the Android build.

## Changes

- **`d0196f7` — Responsive portrait/landscape layout, camera framing, mobile build scripts:**
  - `Assets/Scripts/UI/AppUiController.cs`, `PlaygroundScreen.cs`, `LearnScreen.cs`, `MovePadController.cs`: switch cleanly between **portrait** (compact top bar + open center cube + 3×6 bottom pad) and **landscape** (left compact rail + unobstructed center cube + right 6×3 move pad rail).
  - `Assets/Scripts/UI/Screens/LearnScreen.cs`: fixed `00:00.00` overlap with `flexShrink: 0`, collapsed case description behind a **Tip** toggle, tightened action buttons (`Hint` / `Undo` / `Reset` / `Stats`), and fixed `1 move` vs `2 moves` pluralization.
  - `Assets/Scripts/UI/Screens/{OnboardingScreen,MainMenuScreen,SettingsScreen}.cs`: wrapped cards in `ScrollView` so nothing clips in short windows.
  - `Assets/Scripts/Runtime/Input/OrbitCameraController.cs`: added `ResetViewForAspect(bool isLandscape)` and guarded orientation-only resets in `AppUiController` so orbits aren't reset on safe-area wobbles.
  - `Assets/Scripts/Editor/SceneBuilder.cs`: set `PanelSettings.screenMatchMode = PanelScreenMatchMode.Expand`.
  - `Assets/Scripts/Editor/MobileBuildScript.cs` (+ `.meta`): added `BuildAndroidApk` and `BuildIosXcode` entry points with clear errors when Unity Hub PlaybackEngine modules aren't installed.
  - `README.md`: documented mobile build setup (`Xcode 26.2` + Android SDK/NDK already present; Unity Hub `6000.6.7f1` Android/iOS modules needed for exports).
- **`4d066cb` — Hide/show hint menu, zoom `-`/`+` buttons, non-clipping double-chevron arrows:**
  - `Assets/Scripts/Runtime/CubeView/TurnArrowView.cs`: raised arrow radius from `1.85` (clipped cube corner at `2.0987`) to **`2.38`** (`2.65` for `x/y/z` rotations), trimmed ribbon/arrowhead widths (`ribbon min = 2.30`, `arrowhead min = 2.20`), and added a **double chevron arrowhead** for `180°` double moves (`U2`, `R2`, `F2`, etc.).
  - `Assets/Scripts/UI/Screens/{LearnScreen,PlaygroundScreen}.cs` & `AppBootstrap.cs` & `OrbitCameraController.cs`: added **`Hide` / `Show`** collapse button (reduces card to a slim strip), explicit **`-` / `+`** zoom buttons beside `View`, widened `MaxDistance` to `18.0`, and adjusted default distances (`11.2` landscape / `12.6` portrait).
  - `Assets/Scripts/UI/Controls/MovePadController.cs`: adjusted landscape rail width (`216 px`), `minWidth: 0`, and button padding/margins to eliminate right-edge clipping on `U2/D2/R2/L2/F2/B2`.
  - `Assets/Tests/EditMode/Stage5LayoutAndSecurityTests.cs`: added arrow vertex clearance assertion (`>= 2.18` from turn axis across 15 move types).

## Results

- **`CoreTests` (`.NET 8.0.318`, zero NuGet):** **PASS** — `16/16 passed`, 0 warnings, 0 errors.
- **`python3 Scripts/verify_cfop.py --check`:** **PASS** — `F2L=41, OLL=57, PLL=21`, 0 errors.
- **Arrow clearance math check:** **PASS** — `cube_corner=2.0987`, `ribbon_min=2.3000`, `head_min=2.2000`, `rot_head_min=2.4700`.
- **Interactive Unity Editor check (user-verified on `4d066cb`):** **PASS** — confirmed working cleanly in Play mode.
- **Unity batchmode `EditMode` / `PlayMode` / `BuildMacStandalone` re-run on `4d066cb`:** **NOT RUN** (Unity Editor PID `79584` held the project open; last batchmode run was at `2b8d27f`: EditMode `14/14`, PlayMode `2/2`, Mac build `78.4 MB`).
- **Android APK / iOS Xcode builds:** **NOT RUN** (Unity Hub `6000.6.7f1` Android & iOS Build Support modules not yet installed; Android build is next).

## Review

- Built directly on top of the approved base branch `feat/rubiks-cube-learning-app` (`a251d9c`, unanimous `APPROVE` across Implementer A, Implementer B, Correctness, Security, and Maintainability).
- No changes to Core cube algebra, CFOP catalogs, persistence safety, or the fail-closed empty YouTube allowlist.
- `Assets/Scripts/Editor/MobileBuildScript.cs.meta` committed to preserve 100% `.meta` completeness.

## QA

- User manually verified the updated responsive layout, `Hide`/`Show` toggle, `-`/`+` zoom buttons, and outer double-chevron arrows in Unity Play mode.
- Remaining automated/platform checks before mobile release:
  - Close Unity Editor and run `SceneBuilder.BuildAll` (to regenerate `PanelSettings.asset` in `Expand` mode), `EditMode`, and `PlayMode` (including the new arrow-clearance test).
  - Install Unity Hub `6000.6.7f1` **Android Build Support** (and **iOS Build Support**) and run `MobileBuildScript.BuildAndroidApk`.
  - Verify touch/pinch feel and notched safe-area layout on a real Android/iOS device or emulator.

## Release recommendation

**Ready with recorded risks** for merging into the next Android-build milestone:
1. Batchmode Unity `EditMode`/`PlayMode` and `PanelSettings.asset` (`Expand` mode) regeneration remain pending closing Unity Editor.
2. Android APK build/device verification is the immediate next step once Unity's Android Build Support module is installed.
3. Unstaged `Assets/Scenes/MainScene.unity` fileID-only churn from the prior Mac build was intentionally left uncommitted.

## How to test

```bash
python3 Scripts/verify_cfop.py --check
DOTNET="/Applications/Unity/Hub/Editor/6000.6.7f1/Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet"
"$DOTNET" build tests/CoreTests/CoreTests.csproj --configfile tests/CoreTests/NuGet.Config
"$DOTNET" run --project tests/CoreTests/CoreTests.csproj --no-build

# After closing Unity Editor:
UNITY="/Applications/Unity/Hub/Editor/6000.6.7f1/Unity.app/Contents/MacOS/Unity"
"$UNITY" -batchmode -quit -nographics -projectPath . -executeMethod RubiksCubeTrainer.Editor.SceneBuilder.BuildAll -logFile /tmp/scene.log
"$UNITY" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults /tmp/editmode.xml -logFile /tmp/editmode.log
"$UNITY" -batchmode -nographics -projectPath . -runTests -testPlatform PlayMode -testResults /tmp/playmode.xml -logFile /tmp/playmode.log
# Next step (after installing Android Build Support module):
"$UNITY" -batchmode -quit -nographics -projectPath . -executeMethod RubiksCubeTrainer.Editor.MobileBuildScript.BuildAndroidApk -logFile /tmp/android.log
```

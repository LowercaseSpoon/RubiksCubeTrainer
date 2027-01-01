# 3×3 Cube Trainer (Unity 6)

Mobile-first (portrait Android/iOS target settings) 3×3 Rubik's Cube learning app built with **Unity 6000.6.7f1**, URP, Input System (`activeInputHandler: 1`), and pure C# UI Toolkit.

## Architecture
- `Assets/Scripts/Core/` (`noEngineReferences: true`) — cube algebra, notation parser, scramble generator, Playground & Learn state machines, Onboarding policy, catalog loader/filter, fail-closed `UrlAllowlistPolicy`, flat DTOs, and atomic `SaveRepository`.
- `Assets/Scripts/Runtime/` — procedural 26-cubie/54-sticker `CubeView` (zero drift, integer grid snap, explicit URP material variants), procedural `TurnArrowView`, `OrbitCameraController`, `InputSystemCameraSource`, `LocalFileStore`, `UnityJsonSerializer`, `ExternalLinkHandler`.
- `Assets/Scripts/UI/` — pure C# UI Toolkit screens (`OnboardingScreen`, `MainMenuScreen`, `PlaygroundScreen`, `LearnScreen`, `SettingsScreen`) + `MovePadController` + `HistoryPanel` + `SafeAreaHelper`.
- `Assets/Scripts/Editor/` — deterministic `SceneBuilder.cs` (generates all 20 URP materials, `CubeVisualConfig.asset`, `PanelSettings.asset`, and `MainScene.unity`) and `BuildScript.cs`.
- `Assets/Resources/Algorithms/` — verified catalogs: `beginner.json` (7 LBL stages, 10 walkthroughs), `f2l.json` (41 cases), `oll.json` (57 cases), `pll.json` (21 cases).

## Color Scheme Note
Uses the **physically valid Western WCA color scheme**: `Yellow=U (+Y)`, `White=D (-Y)`, `Green=F (-Z)`, `Blue=B (+Z)`, `Orange=R (+X)`, `Red=L (-X)`. Semantic face-to-color mapping lives in `CubeColorPalette`, sticker RGB values live in `SceneBuilder.BasePaletteColors`, and UI palette tokens live in `Assets/Scripts/UI/Theme.cs`.

## Verification Commands
```bash
# Dual Python 3.15 CFOP mathematical verifier (41 F2L + 57 OLL + 21 PLL)
python3 Scripts/verify_cfop.py

# Zero-NuGet .NET 8 CoreTests (using Unity bundled DotNetSdk if dotnet not on PATH)
DOTNET="/Applications/Unity/Hub/Editor/6000.6.7f1/Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet"
"$DOTNET" build tests/CoreTests/CoreTests.csproj --configfile tests/CoreTests/NuGet.Config
"$DOTNET" run --project tests/CoreTests/CoreTests.csproj --no-build

# Unity batchmode scene generation & tests
UNITY="/Applications/Unity/Hub/Editor/6000.6.7f1/Unity.app/Contents/MacOS/Unity"
"$UNITY" -batchmode -quit -nographics -projectPath . -executeMethod RubiksCubeTrainer.Editor.SceneBuilder.BuildAll -logFile /tmp/scene.log
"$UNITY" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults /tmp/editmode.xml -logFile /tmp/editmode.log
"$UNITY" -batchmode -nographics -projectPath . -runTests -testPlatform PlayMode -testResults /tmp/playmode.xml -logFile /tmp/playmode.log
```

## Platform & Mobile Build Setup
- **Xcode 26.2** and **Android SDK/NDK/adb** are supported targets; portrait lock (`com.rubikscubetrainer.app`, Android min API 26, ARM64 IL2CPP, iOS 15.0) and safe-area responsive layout (portrait top/bottom + landscape left/right rails, `PanelSettings` `Expand` mode) are configured.
- Install the Unity Hub PlaybackEngine modules for **6000.6.7f1** to enable APK/Xcode exports:
  - **Unity Hub → Installs → 6000.6.7f1 → Add modules → Android Build Support & iOS Build Support**
- Build entry points in `Assets/Scripts/Editor/MobileBuildScript.cs`:
  - `RubiksCubeTrainer.Editor.MobileBuildScript.BuildAndroidApk`
  - `RubiksCubeTrainer.Editor.MobileBuildScript.BuildIosXcode`

## YouTube Walkthrough Links
`UrlAllowlistPolicy.Default` ships with an **empty verified allowlist** (zero fabricated/dead video IDs, zero search-query fallback URLs). The YouTube button stays hidden unless human-verified 11-character video IDs are added to the allowlist.

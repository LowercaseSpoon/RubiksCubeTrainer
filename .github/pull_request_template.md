## Summary

Created a brand-new Unity **6000.6.7f1** mobile-first 3×3 Rubik's Cube learning app at `/Users/EDDY/projects/RubiksCubeTrainer` on branch `feat/rubiks-cube-learning-app` (leaving `/Users/EDDY/projects/RubiksCube` untouched), completing all five build stages sequentially: (1) 3D cube, 18 outer-layer controls, move queue & camera; (2) Playground with scrambling, auto-timer, atomic local JSON save & history; (3) Learn Algorithms — Beginner 7-stage LBL with highlights, 3D turn arrows, off-path recovery, contextual extra controls & fail-closed YouTube gate; (4) mathematically verified CFOP library (41 F2L + 57 OLL + 21 PLL); and (5) Onboarding, personalization, Main Menu, Settings & safe-area portrait layout.

## Changes

- **Stage 1 (`754120a`):** Unity 6 URP blank project scaffold (`.gitignore`, offline `manifest.json` with `com.unity.inputsystem: 1.20.1` and `com.unity.test-framework: 1.8.0`), `Core/CubeModel/` (`CubeMath`, `FaceColor`/`CubeColorPalette` using physically valid Western WCA `Yellow=U, White=D, Green=F, Blue=B, Orange=R, Red=L`, `MoveDefinition`/`MoveNotationParser`, center-relative `CubeState`), `Runtime/CubeView/` (`CubeVisualConfig`, procedural 26-cubie/54-sticker `CubeView`), `Runtime/Input/` (`ICameraInputSource`, `InputSystemCameraSource`, `OrbitCameraController`), pure C# UI Toolkit `MovePadController` (18 outer buttons), `Editor/SceneBuilder.cs` (20 explicit URP materials, `PanelSettings`, `MainScene.unity`), `Editor/BuildScript.cs`, zero-NuGet `.NET 8` `tests/CoreTests/`, and EditMode parity tests.
- **Stage 2 (`b6d9ad2`):** `ScrambleGenerator` (≥20 outer-18 non-trivial moves), `PlaygroundSession` (`Idle/Scrambled/Running/Solved`), `StatsCalculator`, `SaveDataDtos`/`SaveRepository` (flat `JsonUtility` DTOs, `schemaVersion=1`, 1 MB read cap, 500-record cap, max-3 `.corrupt.<utc>.bak` backups, atomic `.tmp` write, recovery banner, zero `System.Threading`), `LocalFileStore`, `UnityJsonSerializer`, `PlaygroundScreen`, `HistoryPanel`, and `JsonUtilityParityTests`.
- **Stage 3 (`9032f99`):** `AlgorithmDtos`, `GoalPredicates` (7 canonical LBL stages + CFOP), `HighlightMasks`, `AlgorithmCatalog`, `UrlAllowlistPolicy` (empty fail-closed verified allowlist, strict HTTPS reconstruction), `LearnSession` (off-path stack cap 100, manual inverse pop, Undo off-path first, sticky `usedHint`, goal wins), `TurnArrowView`, `ExternalLinkHandler` (sole `Application.OpenURL` gate), `CatalogLoader`, `Assets/Resources/Algorithms/beginner.json` (10 walkthroughs), and `LearnScreen` (contextual `x/y/z`/`M`/wide buttons).
- **Stage 4 (`a530757`):** Independent Python 3.15 verifier/generator `Scripts/verify_cfop.py` and verified `Assets/Resources/Algorithms/{f2l,oll,pll}.json` (41 F2L covering all 41 canonical FR buckets, 57 OLL unique 21-sticker masks, 21 PLL unique patterns with strict zero trailing AUF), plus `tests/CoreTests/Stage4Tests.cs`.
- **Stage 5 (`68bb18f`):** `OnboardingPolicy`, `SafeAreaHelper`, `OnboardingScreen`, `MainMenuScreen`, `SettingsScreen` (with 2-step `Reset Local Data` confirmation), `AppUiController` screen router, `Assets/Tests/EditMode/Stage5LayoutAndSecurityTests.cs`, `Assets/Tests/PlayMode/AppSmokeTests.cs`, and `README.md`.
- **Review fixes (`b69913a`, `2b8d27f`):** Double-sided `ArrowUnlit.mat` (`_Cull: 0`) + flipped CW/180° winding in `TurnArrowView`; scaled `Screen.safeArea` conversion into panel units with `_lastPanelSize` tracking in `AppUiController`; fixed `beg-01-white-cross-flip` description to `R' F' U R`; stripped `com.unity.analytics`, `com.unity.purchasing`, `com.unity.modules.unityanalytics`, and `BillingMode.json` and reset all `UnityConnectSettings.asset` flags to `0`; paused timers & hid stale visuals on catalog/menu navigation; hardened `UrlAllowlistPolicy`, `LocalFileStore`, `SaveRepository`, and `CatalogLoader`; fixed 4 F2L metadata labels & added `--check` to `Scripts/verify_cfop.py`.
- **QA fixes (`b50eeb4`):** `CubeView.CancelAnimationAndClearQueue()` on all mode/screen transitions; `CubeView.ClearPendingQueue()` on solve/completion; `LearnSession.OffPathOverflowed` recovery hint past depth 100 (with safe `QuarterTurns != 0` / null-mask guards); `SaveRepository` preference allowlists & `.tmp` cleanup on reset; `StatsCalculator` `elapsedMs` overflow clamp.

## Results

- `python3 Scripts/verify_cfop.py --check` (`/tmp/rc_cfop_check.log`): **PASS** — `F2L=41, OLL=57, PLL=21`, 0 errors (read-only parity check confirmed on-disk JSON matches 119/119).
- `.NET 8.0.318` `CoreTests` (`/tmp/rc_coretests.log`, zero NuGet, at `b50eeb4`): **PASS** — **16/16 passed**, 0 warnings, 0 errors.
- Unity `EditMode` (`/tmp/rc_sa_editmode.xml`, last run at `2b8d27f`): **14/14 passed**, 0 failed (`0.213s`). Post-`b50eeb4` re-run: **NOT RUN** (Unity Editor PID 79584 open).
- Unity `PlayMode` (`/tmp/rc_sa_playmode.xml`, last run at `2b8d27f`): **2/2 passed**, 0 failed (`0.070s`). Post-`b50eeb4` re-run: **NOT RUN** (Unity Editor PID 79584 open).
- Mac Standalone build (`BuildScript.BuildMacStandalone`, `/tmp/rc_sa_mac.log`, last run at `2b8d27f`): **PASS** — `78,398,165 bytes`, 0 CS/shader errors. Post-`b50eeb4` re-run: **NOT RUN** (Unity Editor PID 79584 open).
- Static hygiene & invariants: **PASS** — zero network/PII/telemetry/`System.Threading`/`MaterialPropertyBlock`/runtime `Shader.Find`/NuGet; sole `Application.OpenURL` in `ExternalLinkHandler.cs:27`; `Core` has `noEngineReferences: true`; `113` unique `.meta` GUIDs (0 missing, 0 orphans, 0 duplicates); sibling `/Users/EDDY/projects/RubiksCube` checksums byte-for-byte identical (`diff`: `5eef21ce...`, `status`: `08a2654e...`).
- Android/iOS binary builds & device runs: **NOT RUN** (only `MacStandaloneSupport` and `WebGLSupport` installed).
- WebGL build & browser runtime: **NOT RUN**.

## Review

- **Round 1 findings (all fixed):** (1) `TurnArrowView` / `ArrowUnlit.mat` backface culling on CW/180° arrows; (2) `SafeAreaHelper` raw px vs `ScaleWithScreenSize` panel units + frame-0 `_lastPanelSize` re-apply; (3) `beginner.json` `beg-01-white-cross-flip` description mismatch; (4) auto-added Unity analytics/purchasing packages & `UnityConnectSettings.asset` flags; (5) timer pause & stale arrow hide on navigation; (6) `UrlAllowlistPolicy` `\A...\z` + `%2f`/`%2e`/`\` hardening, `LocalFileStore.Resolve` canonical containment, `SaveRepository` length clamps, `CatalogLoader` all-4-sets error aggregation.
- **Final unanimous verdicts:** Implementer A (`APPROVE`), Implementer B (`AGREE`), Correctness Reviewer (`APPROVE`), Security Reviewer (`APPROVE`), Maintainability Reviewer (`APPROVE`).
- **Residual non-blocking notes:** Unused `GoalPredicates.IsF2LSlotSolved` and legacy `OnboardingPolicy` aliases; minor UI helper duplication; `PlatformNotSupportedException` fallback in `LocalFileStore.WriteAtomic` deletes before move; no `PlayMode` test driving full `AppUiController` screen transitions.

## QA

- **Test Plan QA:** `PASS WITH NOT-RUN MANUAL ITEMS` (zero blocking failures; `CoreTests` 16/16 + `verify_cfop.py --check` green at `b50eeb4`; post-`b50eeb4` Unity rerun & mobile/WebGL/manual GUI marked NOT RUN).
- **Exploratory QA:** Round 1 `FAIL` (queued moves leaking across mode/screen switches, post-solve queued moves mutating cube, silent off-path truncation past depth 100) → fixed in `b50eeb4` → Round 2 `PASS WITH NOT-RUN`.
- **Regression QA:** `PASS WITH NOT-RUN` (zero regressions; sibling repo immutability, `.meta`/GUIDs, offline/zero-telemetry/NuGet invariants all verified).
- **Non-blocking notes carried forward:** `OnboardingScreen` does not render the corrupt-save banner until reaching `MainMenuScreen`/`PlaygroundScreen`; Playground `Menu` pauses timer rather than discarding (`Reset` discards); WebGL persistence needs a `.jslib` `FS.syncfs` bridge before shipping WebGL; `{}` missing `schemaVersion` defaults to `1`; `Time.unscaledDeltaTime` resume spike; unstaged `Assets/Scenes/MainScene.unity` fileID-only churn from the last Mac build.

## Release recommendation

**Ready with recorded risks.** All five stages, review fixes, and QA bug fixes are complete and committed locally on `feat/rubiks-cube-learning-app` with zero known blocking defects. Recorded risks before shipping to end users:
1. Close the open Unity Editor (PID 79584) and re-run Unity `EditMode`, `PlayMode`, and `BuildMacStandalone` once to certify `b50eeb4` directly.
2. Install Unity `Android` and `iOS` PlaybackEngines to build and verify on real devices (touch/pinch feel, notched safe-area rendering, double-sided arrow visuals).
3. Add an Emscripten `FS.syncfs` `.jslib` bridge if shipping the WebGL target.
4. YouTube walkthrough links are intentionally hidden (`UrlAllowlistPolicy.Default` is empty) until human-verified video IDs are supplied.

## How to test

```bash
python3 Scripts/verify_cfop.py --check
DOTNET="/Applications/Unity/Hub/Editor/6000.6.7f1/Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet"
"$DOTNET" build tests/CoreTests/CoreTests.csproj --configfile tests/CoreTests/NuGet.Config
"$DOTNET" run --project tests/CoreTests/CoreTests.csproj --no-build

# Close Unity Editor first, then:
UNITY="/Applications/Unity/Hub/Editor/6000.6.7f1/Unity.app/Contents/MacOS/Unity"
"$UNITY" -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults /tmp/editmode.xml -logFile /tmp/editmode.log
"$UNITY" -batchmode -nographics -projectPath . -runTests -testPlatform PlayMode -testResults /tmp/playmode.xml -logFile /tmp/playmode.log
"$UNITY" -batchmode -quit -nographics -projectPath . -executeMethod RubiksCubeTrainer.Editor.BuildScript.BuildMacStandalone -logFile /tmp/mac.log
```

Expected: `verify_cfop.py --check` exits 0 (`F2L=41, OLL=57, PLL=21`); `CoreTests` 16/16 passed; `EditMode` 14/14 passed; `PlayMode` 2/2 passed; Mac build succeeds (~78 MB) with zero CS/shader errors.

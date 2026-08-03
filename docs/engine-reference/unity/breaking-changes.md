# Unity — Breaking Changes

Last verified: 2026-08-01

## Unity 6000.5 (6.5)

### 2D Physics API Restructuring
- `LowLevelPhysics2D` **renamed** to `PhysicsCore2D`.
- **Moved** from `UnityEngine.LowLevelPhysics2D` to `Unity.U2D.Physics` namespace.
- Settings asset renamed from `PhysicsLowLevelSettings2D` to "Physics Core Settings 2D".
- Use the `UNITY_6000_5_OR_NEWER` preprocessor macro for cross-version compatibility if the project needs to support older Unity versions.
- Relevant to this project: the `com.unity.modules.physics2d` / `physicscore2d` modules are enabled in `Packages/manifest.json`.

### Editor & Workflow
- **Project-local Editor logs** are now the default (previously a single global log per OS). Each project now logs to `ProjectName/Logs/Editor.log`. Any tooling or CI script that reads the old global log path must be updated to read `Application.consoleLogPath` instead.

### Graphics
- **Built-In Render Pipeline** is deprecated (still supported through Unity 6.7 LTS, then obsolete). This project uses URP 17.5.0, so this is low-impact — just don't introduce Built-In RP code.
- **Reflection Probe Node** deprecated in Shader Graph — use Custom Function Node instead.
- **Render Pipeline Core** no longer depends on uGUI — if a system relies on uGUI via Render Pipeline Core transitively, the `com.unity.ugui` package must be referenced directly (already present in this project's manifest).
- **Legacy Render Graph API** is obsolete — use the current Render Graph API for any custom URP renderer features.

### Android Platform (only relevant if Android is added as a target platform later)
- Minimum API level raised to 26 (Android 8.0).
- x86-64 architecture support removed completely.
- `renderOutsideSafeArea` now only controls cutout rendering, not status bar visibility.
- `Screen.fullScreen` no longer affects the navigation bar on Android.
- Gradle upgraded to 9.1.0; Android Gradle Plugin to 9.0.0 — custom Gradle templates need review for deprecated attributes.

### API Removals
- `InstanceID` type and related methods removed — replaced by `EntityId` (8 bytes, was 4 bytes for the old `int`-based ID). Downcasting `EntityId` to `int` causes data loss.
- `Entities.ForEach`, `Job.WithCode`, `IAspect` removed (DOTS/ECS-only, not applicable — this project has no DOTS packages installed).
- Multiple GameObject/Component convenience properties removed (e.g. `gameObject.rigidbody` → must use `GetComponent<Rigidbody>()`).
- `ModelImporter` deprecated properties now cause **compilation errors**, not warnings.

### Removed Features
- **VR Module** completely removed — use XR packages (`com.unity.xr.*`) instead. This project has `com.unity.modules.xr` enabled but no XR package yet; if VR/XR work begins, use the XR packages, never the old VR module APIs.
- **ReplayKit API** obsoleted (iOS) — implement via native iOS plugin if needed.
- `RequestToUseMobileDataAsync` deprecated — use `ShowConfirmationDialogAsync`.

### Base Class Library
- New internal targeting packs: `System.Text.Json`, `System.Collections.Immutable`, `System.Reflection.Metadata`, `System.Runtime.CompilerServices.Unsafe`. If the project ever adds NuGet packages that bundle these, Unity's internal versions take precedence — don't assume a user-supplied version wins.

## Note on scope

This project has no DOTS/ECS packages, no XR packages, and no Android target
configured as of this writing (PC-only per `technical-preferences.md`). The
DOTS/ECS and Android sections above are recorded for completeness in case
those are adopted later — they are not currently load-bearing.

# Unity — Current Best Practices (since LLM training cutoff)

Last verified: 2026-08-01

New capabilities and recommended patterns introduced in Unity 6.5 that postdate
this LLM's training data (January 2026). Prefer these over older patterns an
agent might otherwise default to.

## URP (Universal Render Pipeline)

- **On-tile post-processing** is available on all platforms — HDR, color grading, tone mapping, and vignette can run directly on GPU tiles in a single pass. Reduces memory bandwidth on Vulkan/Metal significantly. Prefer enabling this for mobile/tile-based GPU targets (not directly relevant for this PC-only project yet, but note it if platform scope expands).
- **Tile-Only Mode** (a Project Settings validation option) warns when settings would break tile-based rendering performance.
- `UniversalAdditionalLightData.additionalLightsShadowResolutionTier` — new property to adjust shadow resolution tier for additional lights **at runtime**. Use this instead of hand-rolling per-light shadow LOD systems.

## Input System

- IME support expanded to Linux desktop and Embedded Linux (via IBus/Fcitx5). Not relevant to this PC (Windows-first) project unless Linux support is added.

## Addressables

- **TypeTree separation**: enable "Extract TypeTree Data" to place an AssetBundle's TypeTree data in a separate file, reducing build size. Note: affects all deployed projects using that bundle — evaluate before enabling on an already-shipped project.

## UI Toolkit

- **Panel Renderer component** is now the recommended way to add UI Toolkit content to scenes, replacing UI Document for most new work — better world-space compatibility and performance. Prefer this over `UIDocument` for new UI Toolkit work.
- **Advanced Text Generator** is now the default text rendering path, giving 10-40% CPU savings on text-heavy UI with full feature parity — no action needed, but don't suggest reverting to the legacy text generator.
- Mesh management was redesigned for better WebGL/WebGPU performance.

## C# Scripting & Lifecycle

- New **code lifecycle attributes** are the robust alternative to older fragmented lifecycle APIs: `OnCodeInitializing`, `OnCodeLoaded`, `OnCodeUnloading`, `OnCodeDeinitializing`, `OnEnteringEditMode`, `OnExitingEditMode`, `OnEnteringPlayMode`, `OnExitingPlayMode`. Prefer these over ad-hoc `[InitializeOnLoad]` + static constructor patterns for new editor tooling code.
- **`EntityId` replaces `InstanceID`** everywhere — see `deprecated-apis.md`. Any new code identifying objects by ID should use `EntityId`, not `int`.
- **Unity Mathematics is now a built-in module** — no package install needed, and implicit conversion operators exist between `UnityEngine` and `Unity.Mathematics` types. Don't suggest adding `com.unity.mathematics` as a manual package dependency; it's already available.
- **Serialization rules analyzer**: a Roslyn analyzer now flags common serialization mistakes at compile time (e.g. non-serializable fields marked `[SerializeField]`). Trust its warnings over manual serialization review.
- **`AutoStaticsCleanup` / `NoAutostaticsCleanup` attributes**: for projects running with domain reload disabled, use these to mark which static fields need automatic reset between Play sessions, instead of hand-written `[RuntimeInitializeOnLoadMethod]` reset code.

## Scope note

This project currently has no DOTS/ECS, XR, Addressables (not yet in
manifest), or Android packages installed — the Addressables and mobile-tile
guidance above is recorded for when that scope is adopted, not because it's
active today. Cross-reference `technical-preferences.md` for current platform
scope before applying platform-specific guidance.

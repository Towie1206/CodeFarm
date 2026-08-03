# Unity — Deprecated APIs

Last verified: 2026-08-01

Format: `Don't use X → Use Y`

| Deprecated / Removed | Replacement | Notes |
|---|---|---|
| `LowLevelPhysics2D` (`UnityEngine.LowLevelPhysics2D`) | `PhysicsCore2D` (`Unity.U2D.Physics`) | Renamed and moved namespace in 6.5. Settings asset also renamed to "Physics Core Settings 2D". |
| `InstanceID` / `int`-based instance IDs | `EntityId` | `EntityId` is 8 bytes (was 4 as `int`). Removed in 6.5 — this is now a compile error, not a warning. |
| `Entities.ForEach`, `Job.WithCode`, `IAspect` | `IJobEntity`, `SystemAPI.Query`, component APIs | DOTS/ECS-only. Not applicable — no DOTS packages in this project. |
| `gameObject.rigidbody` and similar convenience properties | `GetComponent<Rigidbody>()` | General GameObject/Component convenience property removals. |
| Built-In Render Pipeline components: Lens Flare, Flare Layer, Halo, Projector, Light Probe Proxy Volume | URP-equivalent components | Deprecated in 6.5, supported through Unity 6.7 LTS. This project is URP-only, so avoid these entirely. |
| Dynamic batching (Player Settings) | SRP Batcher / GPU Instancing | Deprecated, will be removed in a future release. |
| `ScriptableRendererData.useNativeRenderPass` | (no longer needed) | URP now runs on Render Graph, which supports native render pass by default. |
| Reflection Probe Node (Shader Graph) | Custom Function Node | |
| Legacy Render Graph API | Current Render Graph API | Obsolete as of 6.5. |
| `XRDevice`, `XRStats`, `XRSettings` | XR Plugin Management / `com.unity.xr.*` APIs | Deprecated in 6.5+. Not currently used in this project. |
| VR Module | XR packages (`com.unity.xr.*`) | Completely removed in 6.5. |
| `RequestToUseMobileDataAsync` | `ShowConfirmationDialogAsync` | Mobile-only. |
| ReplayKit API (iOS) | Native iOS plugin | Obsoleted in 6.5. |
| Entities Journaling (window + API) | — | Deprecated but still functional in 6.5; no direct replacement announced yet. |
| `ModelImporter` deprecated properties | Current `ModelImporter` API surface | Using deprecated properties is now a **compile error** in 6.5, not just a warning. |

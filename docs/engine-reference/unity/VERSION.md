# Unity — Version Reference

| Field | Value |
|-------|-------|
| **Engine Version** | 6000.5.6f1 (Unity 6.5) |
| **Project Pinned** | 2026-08-01 |
| **LLM Knowledge Cutoff** | January 2026 |
| **Risk Level** | HIGH — Unity 6.5 released ~June 2026, after the LLM's training cutoff |

## Note

Unity 6.5 postdates this LLM's training data. Agents suggesting Unity APIs for
this project MUST check `deprecated-apis.md` and `breaking-changes.md` before
proposing code, and use WebSearch to verify any uncertain or unfamiliar API.

Key context for this project:
- Built-In Render Pipeline is deprecated as of 6.5 (supported through 6.7 LTS)
  — this project uses **URP 17.5.0**, so this mostly doesn't apply, but avoid
  ever introducing Built-In RP code paths.
- `InstanceID`-based APIs were removed in favor of `EntityId` — do not suggest
  legacy `int`-based instance ID code.
- 2D physics low-level API was renamed/moved (`LowLevelPhysics2D` →
  `PhysicsCore2D`, namespace `Unity.U2D.Physics`) — relevant since this
  project has the `physics2d` module enabled.

Run `/setup-engine refresh` periodically to re-verify this pin and catch new
patch releases. Run `/setup-engine upgrade 6000.5.6f1 [new-version]` when
migrating to a newer Unity version.

Sources:
- https://docs.unity3d.com/6000.5/Documentation/Manual/UpgradeGuideUnity65.html
- https://docs.unity3d.com/6000.5/Documentation/Manual/WhatsNewUnity65.html
- https://unity.com/releases/editor/whats-new/6000.5.0f1

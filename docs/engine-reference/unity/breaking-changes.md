# Unity 6.3 LTS — Breaking Changes

**Last verified:** 2026-02-13

This document tracks breaking API changes and behavioral differences between Unity 2022 LTS
(likely in model training) and Unity 6.3 LTS (current version). Organized by risk level.

## HIGH RISK — Will Break Existing Code

### Entities/DOTS API Complete Overhaul
**Versions:** Entities 1.0+ (Unity 6.0+)

```csharp
// ❌ OLD (pre-Unity 6, GameObjectEntity pattern)
public class HealthComponent : ComponentData {
    public float Value;
}

// ✅ NEW (Unity 6+, IComponentData)
public struct HealthComponent : IComponentData {
    public float Value;
}

// ❌ OLD: ComponentSystem
public class DamageSystem : ComponentSystem { }

// ✅ NEW: ISystem (unmanaged, Burst-compatible)
public partial struct DamageSystem : ISystem {
    public void OnCreate(ref SystemState state) { }
    public void OnUpdate(ref SystemState state) { }
}
```

**Migration:** Follow Unity's ECS migration guide. Major architectural changes required.

---

### Input System — Legacy Input Deprecated
**Versions:** Unity 6.0+

```csharp
// ❌ OLD: Input class (deprecated)
if (Input.GetKeyDown(KeyCode.Space)) { }

// ✅ NEW: Input System package
using UnityEngine.InputSystem;
if (Keyboard.current.spaceKey.wasPressedThisFrame) { }
```

**Migration:** Install Input System package, replace all `Input.*` calls with new API.

---

### URP/HDRP Renderer Feature API Changes
**Versions:** Unity 6.0+

```csharp
// ❌ OLD: ScriptableRenderPass.Execute signature
public override void Execute(ScriptableRenderContext context, ref RenderingData data)

// ✅ NEW: Uses RenderGraph API
public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
```

**Migration:** Update custom render passes to use RenderGraph API.

---

## MEDIUM RISK — Behavioral Changes

### Addressables — Asset Loading Returns
**Versions:** Unity 6.2+

Asset loading failures now throw exceptions by default instead of returning null.
Add proper exception handling or use `TryLoad` variants.

```csharp
// ❌ OLD: Silent null on failure
var handle = Addressables.LoadAssetAsync<Sprite>("key");
var sprite = handle.Result; // null if failed

// ✅ NEW: Throws on failure, use try/catch or TryLoad
try {
    var handle = Addressables.LoadAssetAsync<Sprite>("key");
    var sprite = await handle.Task;
} catch (Exception e) {
    Debug.LogError($"Failed to load: {e}");
}
```

---

### Physics — Default Solver Iterations Changed
**Versions:** Unity 6.0+

Default solver iterations increased for better stability.
Check `Physics.defaultSolverIterations` if you rely on old behavior.

---

## LOW RISK — Deprecations (Still Functional)

### UGUI (Legacy UI)
**Status:** Deprecated but supported
**Replacement:** UI Toolkit

UGUI still works but UI Toolkit is recommended for new projects.

---

### Legacy Particle System
**Status:** Deprecated
**Replacement:** Visual Effect Graph (VFX Graph)

---

### Old Animation System
**Status:** Deprecated
**Replacement:** Animator Controller (Mecanim)

---

## Platform-Specific Breaking Changes

### WebGL
- **Unity 6.0+**: WebGPU is now the default (WebGL 2.0 fallback available)
- Update shaders for WebGPU compatibility

### Android
- **Unity 6.0+**: Minimum API level raised to 24 (Android 7.0)

### iOS
- **Unity 6.0+**: Minimum deployment target raised to iOS 13

---

## Migration Checklist

When upgrading from 2022 LTS to Unity 6.3 LTS:

- [ ] Audit all DOTS/ECS code (complete rewrite likely needed)
- [ ] Replace `Input` class with Input System package
- [ ] Update custom render passes to RenderGraph API
- [ ] Add exception handling to Addressables calls
- [ ] Test physics behavior (solver iterations changed)
- [ ] Consider migrating UGUI to UI Toolkit for new UI
- [ ] Update WebGL shaders for WebGPU
- [ ] Verify minimum platform versions (Android/iOS)

---

**Sources:**
- https://docs.unity3d.com/6000.0/Documentation/Manual/upgrade-guides.html
- https://docs.unity3d.com/Packages/com.unity.entities@1.3/manual/upgrade-guide.html

---

## 6.3 → 6.6

Last verified: 2026-11-29. Sources: 6.4 https://docs.unity.com/en-us/engine/6000.6/manual/upgrade-guides/upgrade-guide-unity64 · 6.5 https://docs.unity.com/en-us/engine/6000.6/manual/upgrade-guides/upgrade-guide-unity65.md · 6.6 https://docs.unity.com/en-us/engine/6000.6/manual/upgrade-guides/upgrade-guide-unity66.md · New in 6.6 https://docs.unity.com/en-us/engine/6000.6/manual/whats-new/unity66.md.
Only what those pages state. Not mentioned on any of them: the legacy Input Manager,
`Resources`, API compatibility level, CoreCLR, NUnit/EditMode changes.

### 6.4
- **URP Compatibility Mode removed** for custom render passes; the `URP_COMPATIBILITY_MODE` define is gone. Use Render Graph. (6.4)
- SRP Core's dependency on `com.unity.modules.physics` is now soft; disabling the module breaks local volumes. `IVolume` removed → `VolumeGizmoDrawer`. (6.4)
- `LightShadowCasterMode.NonLightmappedOnly` → `ShadowMask`, `Everything` → `DistanceShadowMask` (auto-updated). (6.4)
- Artifact dependencies reimport only when the output changes; importers may need `DependsOnSourceAsset`/`DependsOnArtifact`. (6.4)
- `OnDisable` now runs on descendants' components on `Object.Destroy`; manual propagation now causes duplicate calls. (6.4)
- Project Auditor is built into the Editor; some APIs (e.g. `CodeModuleInstructionAnalyzer`) became internal. (6.4)

### 6.5
- **Legacy GameObject/Component accessors removed** (`rigidbody`, `camera`, `renderer`, `collider`…, `AddComponent(string)`) → `GetComponent<T>()`. `GameObject.SampleAnimation` → `AnimationClip.SampleAnimation(GameObject, float)`. (6.5)
- **`InstanceID` → `EntityId`**; most `InstanceID` APIs are obsolete errors. `EntityId` is 8 bytes — storing it as `int` loses data. (6.5)
- ModelImporter renames: `isFileScaleUsed`→`useFileScale`, `normalImportMode`→`importNormals`, `optimizeMesh`→`optimizeMeshPolygons`/`optimizeMeshVertices`, `resampleRotations`→`resampleCurves`, `splitTangentsAcrossSeams`→`tangentImportMode`, `tangentImportMode`→`importTangents`. (6.5)
- Legacy Render Graph API obsolete (URP/HDRP with native render pass unaffected; custom SRPs affected). (6.5)
- Render Pipeline Core no longer depends on uGUI: add `com.unity.ugui` yourself if you used it through URP. (6.5)
- Rendering Debugger moved to UI Toolkit. Physics 2D: `LowLevelPhysics2D` → `PhysicsCore2D` (`Unity.U2D.Physics`). Entities: `Entities.ForEach`, `Job.WithCode`, `IAspect` removed. VR module removed. (6.5)
- Editor log now written per project to `Logs/Editor.log` by default. (6.5)
- `System.Text.Json`, `System.Collections.Immutable`, `System.Reflection.Metadata`, `System.Runtime.CompilerServices.Unsafe` now supplied by Unity; a user copy is dropped. (6.5)

### 6.6
- **UI Toolkit: UXML Factory/Traits removed** → `[UxmlElement]`/`[UxmlAttribute]`. `DefaultEventSystem.LegacyInputProcessor` removed; `UIToolkitInputConfiguration.SetRuntimeInputBackend` is a compile error (delete the call). (6.6)
- **Dynamic batching obsolete.** (6.6)
- Legacy Rendering Debugger state (`DebugState`, `DebugState<T>`, `DebugStateAttribute`, legacy `DebugUIDrawer`) no longer compiles → `ISerializedDebugDisplaySettings`, `DebugUI.Widget.Create`. (6.6)
- Render Pipeline Core no longer depends on `com.unity.modules.terrain`. (6.6)
- **New projects enter Play Mode with "Reload Scene only"** (no domain reload) — static state survives between Play sessions. (6.6, New in 6.6)
- uGUI layout: max sizes now apply; Content Size Fitter no longer grows past Max Width/Height. (New in 6.6)
- Cinemachine 2 projects auto-upgrade to Cinemachine 3 (different API). New Hierarchy window is the default. (6.6)

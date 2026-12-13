# VR Drumset Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A Unity 6 VR drumset for Quest 2/3, playable with controllers, hands or grabbable physical sticks, testable in the XR Device Simulator.

**Architecture:** Pure C# logic classes (hit strength, cooldown, grip curve, hi-hat state, sound synthesis, stick hold rules) with Edit Mode tests, wrapped by thin MonoBehaviours (pad, hit source, grabber, pedals). Hits come from a swept sphere check of the tip between physics steps, so fast swings never tunnel. Sticks are Rigidbodies held by a ConfigurableJoint whose spring scales with grip pressure.

**Tech Stack:** Unity 6 LTS (6000.x), C#, Input System, XR Interaction Toolkit 3.x (Starter Assets + XR Device Simulator samples), OpenXR + Meta Quest feature group, XR Hands, Unity Test Framework (NUnit).

**Spec:** `docs/design.md`

## Working mode (read first)

Unity is not installed on the authoring machine. Nothing here can be compiled or run by the implementer. So:

- The implementer writes each test file and its implementation together, then commits.
- The author runs the checkpoints in a real Unity project: copy `Assets/Drumset/` into the project, open Window > General > Test Runner > EditMode > Run All, and read the Console. Checkpoints are marked **CHECKPOINT**. The author reports failures and compile errors back; the implementer fixes them before moving on.
- The `Drumset` code is the only thing in this repo. It is not a full Unity project.

## Global Constraints

- Unity 6 LTS (6000.x); use APIs that exist from 6000.0 (`Rigidbody.linearVelocity`, not `.velocity`).
- XR Interaction Toolkit 3.x; avoid XRI APIs that differ between 2.x and 3.x where plain Unity has an equivalent.
- Namespace `Drumset` everywhere. Assemblies: `Drumset.Runtime`, `Drumset.Hands`, `Drumset.Editor`, `Drumset.Tests` (separate, so a broken test cannot break the game).
- Pads use trigger colliders only. Sticks never collide with pads. Controllers have no colliders.
- Input actions are created in code with `<XRController>{LeftHand}` / `{RightHand}` bindings plus keyboard fallbacks. No action asset.
- Grab engages at grip >= 0.3 and releases below 0.2. Grip stiffness ramps from loose at 0.3 to fully locked at 1.0.
- Kick: tap, default right primary button (A), fixed strength 0.8. Hi-hat: hold, default left primary button (X). Closed = short decay, open = long ring, closing while ringing chokes.
- The game must make sound with zero imported audio (procedural fallback).
- Quest 2 budget: primitives only, no per-frame allocations in `FixedUpdate`/`Update`.
- Commits follow Angular conventional format (`type(scope): summary`, body of 20+ characters). No Claude/AI trailer. Do not push.
- Design and plan docs are not committed to the shipped history (see Task 1).

## Review Focus

1. Zero or negative `dt`, or a NaN position or speed (first frame, pause): no hit, no NaN strength. Pinned in Task 2.
2. Grip jittering around 0.3: the stick must not flap between held and dropped. Pinned in Task 3.
3. Hi-hat pedal tapped rapidly, or pressed while nothing rings: no exception, choke only on open-to-closed. Pinned in Task 4.
4. Both hands grabbing one stick: the second grab is ignored. Pinned in Task 6.
5. A stick that falls off the world or becomes NaN: it respawns at its home pose. Pinned in Task 6.
6. One sweep crossing two overlapping pads: only the closest registers. Covered by the manual checklist in Task 11 (it needs physics).

---

## File structure

```
Assets/Drumset/
  Scripts/Runtime/  Drumset.Runtime.asmdef
    DrumPiece.cs HandSide.cs
    HitMath.cs CooldownGate.cs GripMath.cs GripState.cs HiHatState.cs
    HoldRegistry.cs StickBounds.cs ProceduralDrums.cs
    DrumSoundBank.cs DrumPad.cs HitSource.cs HapticPulse.cs
    PedalInput.cs Stick.cs StickGrabber.cs DebugKeys.cs
  Scripts/Hands/    Drumset.Hands.asmdef  HandHitSource.cs
  Editor/           Drumset.Editor.asmdef DrumsetSceneBuilder.cs
  Tests/EditMode/   Drumset.Tests.asmdef  *Tests.cs (one per pure class)
docs/SETUP.md
```

---

### Task 1: Repo bootstrap and assembly definitions

**Files:**
- Create: `.gitignore`, the four `.asmdef` files above, `Assets/Drumset/Scripts/Runtime/DrumPiece.cs`, `HandSide.cs`

**Interfaces:**
- Produces: `public enum DrumPiece { Snare, HiHat, Tom1, Tom2, FloorTom, Crash, Ride, Kick }` and `public enum HandSide { None, Left, Right }`, both in namespace `Drumset`.

- [ ] **Step 1:** `git init` in `~/dev/vr-drumset`. Write a standard Unity `.gitignore` plus `docs/design.md` and `docs/superpowers/` (design and plan stay local).
- [ ] **Step 2:** Create the asmdefs. Runtime references `Unity.InputSystem`. Hands references `Drumset.Runtime` and `Unity.XR.Hands`. Editor is Editor-only and references `Drumset.Runtime`. Tests references `Drumset.Runtime`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, is Editor-only, and sets `overrideReferences` with `nunit.framework.dll`.
- [ ] **Step 3:** Write the two enums.
- [ ] **Step 4:** Commit: `build: scaffold drumset assemblies and enums`.

### Task 2: HitMath and CooldownGate

**Files:** Create `HitMath.cs`, `CooldownGate.cs`; Test `HitMathTests.cs`, `CooldownGateTests.cs`

**Interfaces:**
- Produces: `static float HitMath.Speed(Vector3 from, Vector3 to, float dt)` (0 when dt <= 0 or result is NaN/infinite); `static float HitMath.Strength(float speed, float minSpeed, float maxSpeed)` (0 below min or NaN; else `Mathf.Lerp(0.1f, 1f, InverseLerp(min, max, speed))`, clamped to 1); `class CooldownGate { CooldownGate(float seconds); bool TryPass(int key, float now); }`.

- [ ] **Step 1:** Write tests (NUnit, `[Test]`):
  - `Speed_ZeroDt_ReturnsZero`: `Speed(Vector3.zero, Vector3.one, 0f) == 0f`
  - `Speed_Computes`: `Speed(Vector3.zero, new Vector3(0,0,2), 0.5f) == 4f`
  - `Speed_NaN_ReturnsZero`: `Speed(Vector3.zero, new Vector3(float.NaN,0,0), 0.02f) == 0f`
  - `Strength_BelowMin_IsZero`: `Strength(0.2f, 0.3f, 4f) == 0f`
  - `Strength_AtMin_IsPointOne`: `Strength(0.3f, 0.3f, 4f)` approx `0.1f`
  - `Strength_AtMaxAndAbove_IsOne`: `Strength(4f,...)` and `Strength(9f,...)` both `1f`
  - `Strength_NaN_IsZero`
  - Cooldown with 0.08 s: `TryPass(1, 0f)` true; `TryPass(1, 0.05f)` false; `TryPass(1, 0.09f)` true; `TryPass(2, 0.05f)` true (keys independent).
- [ ] **Step 2:** Implement both. `CooldownGate` keeps a `Dictionary<int,float>` of last-pass times.
- [ ] **Step 3:** Commit: `feat(logic): add hit strength mapping and cooldown gate`.

### Task 3: GripMath and GripState

**Files:** Create `GripMath.cs`, `GripState.cs`; Test `GripMathTests.cs`, `GripStateTests.cs`

**Interfaces:**
- Produces: `static float GripMath.Amount(float grip, float engage)` (clamped 0..1 of `InverseLerp(engage, 1, grip)`); `static float GripMath.Scale(float grip, float engage, float loose, float full)` (lerp by `Amount`); `static float GripMath.Step(float current, int direction, float dt, float ratePerSecond)` (clamped 0..1); `class GripState { GripState(float engage = 0.3f, float release = 0.2f); bool Held { get; } bool Update(float grip); }` where `Update` returns the new `Held`.

- [ ] **Step 1:** Tests:
  - `Amount_AtEngage_IsZero`, `Amount_AtOne_IsOne`, `Amount_Midpoint`: `Amount(0.65f, 0.3f)` approx `0.5f`; below engage (`0.1f`) is `0f`.
  - `Scale_Midpoint`: `Scale(0.65f, 0.3f, 2f, 200f)` approx `101f`.
  - `Step_Up`: `Step(0.5f, 1, 0.1f, 2f)` approx `0.7f`; clamps: `Step(0.95f,1,1f,2f)==1f`, `Step(0.05f,-1,1f,2f)==0f`.
  - `GripState`: `Update(0.29f)` false; `Update(0.31f)` true; `Update(0.25f)` stays true; `Update(0.19f)` false. `Jitter_DoesNotFlap`: after `Update(0.31f)`, feeding `0.29, 0.31, 0.29, 0.31` always leaves `Held == true`.
- [ ] **Step 2:** Implement. `GripState` is the hysteresis: engage at `>= engage`, release at `< release`.
- [ ] **Step 3:** Commit: `feat(logic): add grip stiffness curve and hold hysteresis`.

### Task 4: HiHatState

**Files:** Create `HiHatState.cs`; Test `HiHatStateTests.cs`

**Interfaces:**
- Produces: `class HiHatState { bool IsClosed { get; } bool SetPedal(bool down); }`. Starts open. `SetPedal(true)` from open returns true (choke) and closes; `SetPedal(true)` when already closed returns false; `SetPedal(false)` returns false and opens.

- [ ] **Step 1:** Tests: `StartsOpen`; `PressFromOpen_ChokesAndCloses`; `PressWhenClosed_DoesNotChoke`; `Release_Opens_NoChoke`; `RapidAlternation_DoesNotThrow` (loop 1000 alternating calls, last state matches last call).
- [ ] **Step 2:** Implement.
- [ ] **Step 3:** Commit: `feat(logic): add hi-hat open, closed and choke state`.

### Task 5: ProceduralDrums

**Files:** Create `ProceduralDrums.cs`; Test `ProceduralDrumsTests.cs`

**Interfaces:**
- Produces: `static float[] ProceduralDrums.Generate(DrumPiece piece, bool hiHatOpen, int sampleRate)`; mono samples in [-1, 1]. `hiHatOpen` is ignored for non-hi-hat pieces.

- [ ] **Step 1:** Tests over every `DrumPiece` at 44100 Hz: length > 0; every |sample| <= 1; peak > 0.05; last sample |x| < 0.01 (decays to silence). `OpenHiHat_IsLongerThanClosed`.
- [ ] **Step 2:** Implement with simple synthesis: kick = pitch-dropping sine with fast decay; snare/hi-hat/cymbals = noise bursts with different decays and a high-pass flavour; toms = shorter pitch-dropping sines at three pitches. Use a fixed-seed `System.Random` so output is deterministic.
- [ ] **Step 3:** Commit: `feat(audio): synthesize fallback drum sounds`.

**CHECKPOINT A (author):** run EditMode tests. Expected: all of Tasks 2-5 pass, no compile errors.

### Task 6: HoldRegistry and StickBounds

**Files:** Create `HoldRegistry.cs`, `StickBounds.cs`; Test `HoldRegistryTests.cs`, `StickBoundsTests.cs`

**Interfaces:**
- Produces: `class HoldRegistry { bool TryClaim(int stickId, int handId); void Release(int stickId, int handId); bool IsHeld(int stickId); }` (re-claim by the same hand returns true; release by a non-holder does nothing). `static bool StickBounds.IsLost(Vector3 position, Vector3 home, float maxDistance)` (true if any component is NaN/infinite or distance > maxDistance).

- [ ] **Step 1:** Tests: first claim true; second hand's claim false; other hand's release does not free it; holder's release then other hand claims true; same-hand re-claim true. `IsLost((0,-50,0), home, 10)` true; `IsLost(near home)` false; `IsLost(NaN position)` true.
- [ ] **Step 2:** Implement.
- [ ] **Step 3:** Commit: `feat(logic): add stick hold registry and lost-stick check`.

### Task 7: Sound bank and pad

**Files:** Create `DrumSoundBank.cs`, `DrumPad.cs`

**Interfaces:**
- Consumes: `ProceduralDrums.Generate`, `HiHatState`, `DrumPiece`.
- Produces: `class DrumSoundBank : MonoBehaviour { AudioClip Get(DrumPiece piece, bool hiHatOpen); }` (serialized per-piece clip arrays plus an optional open hi-hat clip; falls back to cached `AudioClip.Create` from `ProceduralDrums`, picks randomly among assigned clips). `class DrumPad : MonoBehaviour { DrumPiece Piece { get; } void Hit(float strength); void SetHiHatPedal(bool down); static event System.Action<DrumPad, float> AnyHit; }`.

- [ ] **Step 1:** Implement `DrumSoundBank`. Cache procedural clips in a dictionary keyed by (piece, open).
- [ ] **Step 2:** Implement `DrumPad`: a pool of N `AudioSource`s (default 4) created in `Awake`, round-robin; volume = strength; pitch randomised +/-3%. For `HiHat`, owns a `HiHatState`: `Hit` plays open or closed clip per state; `SetHiHatPedal(down)` calls `state.SetPedal(down)` and if it returns true, stops any source currently playing the open clip. `Hit` raises `AnyHit`.
- [ ] **Step 3:** Commit: `feat(audio): add sound bank and drum pad with hi-hat choke`.

### Task 8: HitSource and haptics

**Files:** Create `HitSource.cs`, `HapticPulse.cs`

**Interfaces:**
- Consumes: `HitMath`, `CooldownGate`, `DrumPad`, `HandSide`.
- Produces: `static void HapticPulse.Send(HandSide hand, float amplitude, float duration)` (uses `InputDevices.GetDeviceAtXRNode`; does nothing for `None` or a missing device). `class HitSource : MonoBehaviour` with fields `Transform tip`, `float radius = 0.02f`, `float minSpeed = 0.3f`, `float maxSpeed = 4f`, `LayerMask padMask`, `HandSide hand`, `float cooldown = 0.08f`.

- [ ] **Step 1:** Implement `HitSource.FixedUpdate`: compute speed from last and current tip position over `Time.fixedDeltaTime` (`HitMath.Speed`), skip on the first frame. If strength > 0, `Physics.SphereCastNonAlloc` from last to current position with `QueryTriggerInteraction.Collide` into a preallocated array (size 8), pick the closest hit that has a `DrumPad` (via `GetComponentInParent`), and check `CooldownGate.TryPass(pad.GetInstanceID(), Time.time)`. On a pass call `pad.Hit(strength)` and `HapticPulse.Send(hand, strength, 0.05f)`. Also run `Physics.OverlapSphereNonAlloc` at the current position so a tip that starts inside a pad still registers. Store last position every step.
- [ ] **Step 2:** Commit: `feat(hits): detect drum hits with swept tip check and haptics`.

### Task 9: Pedals

**Files:** Create `PedalInput.cs`

**Interfaces:**
- Consumes: `DrumPad.Hit`, `DrumPad.SetHiHatPedal`.
- Produces: `class PedalInput : MonoBehaviour` with fields `DrumPad kickPad`, `DrumPad hiHatPad`, `float kickStrength = 0.8f`.

- [ ] **Step 1:** In `OnEnable`, create two `InputAction`s: kick bound to `<XRController>{RightHand}/primaryButton` and keyboard `<Keyboard>/k`; hi-hat bound to `<XRController>{LeftHand}/primaryButton` and keyboard `<Keyboard>/h`. Kick `performed` calls `kickPad.Hit(kickStrength)`. Hi-hat `performed` calls `SetHiHatPedal(true)`, `canceled` calls `SetHiHatPedal(false)`. Disable and dispose in `OnDisable`.
- [ ] **Step 2:** Commit: `feat(pedals): map kick and hi-hat pedals to buttons and keys`.

### Task 10: Stick and grabber

**Files:** Create `Stick.cs`, `StickGrabber.cs`

**Interfaces:**
- Consumes: `GripState`, `GripMath`, `HoldRegistry`, `StickBounds`, `HitSource`, `HandSide`.
- Produces: `class Stick : MonoBehaviour` (Rigidbody + `Transform GrabPoint` + `Transform Tip`; remembers its home pose; `int Id`; in `FixedUpdate`, if `StickBounds.IsLost(position, home, 10f)` it zeroes velocities and teleports home). `class StickGrabber : MonoBehaviour` with fields `HandSide hand`, `Rigidbody anchor` (kinematic body on the controller), `float reach = 0.12f`, `LayerMask stickMask`, and Inspector values `looseSpring = 2f`, `fullSpring = 200f`, `looseDamper = 0.2f`, `fullDamper = 10f` (starting values; the author tunes them).

- [ ] **Step 1:** `StickGrabber`: a grip `InputAction` bound to `<XRController>{LeftHand|RightHand}/grip` (chosen by `hand`). Each `FixedUpdate`, read grip (use `DebugKeys.GripOverride` if it has a value), run it through a `GripState`. On the rising edge, `Physics.OverlapSphere` at the anchor for a `Stick` within `reach`; claim it through one shared static `HoldRegistry` (hand id = `(int)hand`); if the claim fails, ignore the grab. On grab, add a `ConfigurableJoint` to the stick: connected to `anchor`, `autoConfigureConnectedAnchor = false`, anchors at the grab point, linear motions Locked, angular motions Free, `rotationDriveMode = Slerp`. While held, set `slerpDrive` spring and damper each step to `GripMath.Scale(grip, 0.3f, loose, full)`. On release, destroy the joint and release the claim.
- [ ] **Step 2:** Commit: `feat(sticks): add grabbable sticks with grip-pressure stiffness`.

### Task 11: Debug keys and overlay

**Files:** Create `DebugKeys.cs`

**Interfaces:**
- Produces: `class DebugKeys : MonoBehaviour` with `static float? GripOverride { get; }` and field `DrumPad[] pads` (index = `DrumPiece` order).

- [ ] **Step 1:** Keys `1`-`8` fire `pads[i].Hit(0.5f)` (hold Shift for `1f`). `[` and `]` lower and raise a fake grip using `GripMath.Step`; `F2` toggles whether the fake grip is active (`GripOverride` returns null when off). `F1` toggles an `OnGUI` overlay showing the last 8 hits (`DrumPad.AnyHit`) with piece and strength, and the fake grip value. Use the Input System `Keyboard.current`.
- [ ] **Step 2:** Commit: `feat(debug): add simulator debug keys and hit overlay`.

### Task 12: Optional hand fingertip source

**Files:** Create `Hands/HandHitSource.cs`

**Interfaces:**
- Produces: `class HandHitSource : MonoBehaviour` (`HandSide hand`, `Transform tip`). Moves `tip` to the index fingertip pose each `Update` using `XRHandSubsystem`; the `HitSource` on the same object reads `tip`. Does nothing if no subsystem or hand not tracked.

- [ ] **Step 1:** Implement with `SubsystemManager.GetSubsystems<XRHandSubsystem>()` and `XRHandJointID.IndexTip`, converting the joint pose through the XR Origin's transform.
- [ ] **Step 2:** Commit: `feat(hands): add optional index fingertip hit source`.

### Task 13: Scene builder

**Files:** Create `Editor/DrumsetSceneBuilder.cs`

**Interfaces:**
- Consumes: every runtime component above.
- Produces: menu item `Tools/Drumset/Build Scene` (`[MenuItem]`).

- [ ] **Step 1:** Ensure layers `DrumPad` and `Stick` exist (edit `ProjectSettings/TagManager.asset` via `SerializedObject`; log a clear message with manual steps if it cannot).
- [ ] **Step 2:** Build the kit from primitives in a seated arrangement within about 0.8 m of the origin: snare, hi-hat, two toms, floor tom, crash, ride as cylinders with trigger colliders on the `DrumPad` layer and a `DrumPad` each; the kick drum as a visual cylinder with no collider and a `DrumPad`. Add one `DrumSoundBank`, a `PedalInput` and a `DebugKeys` wired to the pads. Add a floor and a small stool.
- [ ] **Step 3:** Create two sticks (capsule collider, Rigidbody mass 0.05, `Stick`, `HitSource` on the tip, on the `Stick` layer) resting near the snare.
- [ ] **Step 4:** Find the Starter Assets `XR Origin (XR Rig)` prefab and the `XR Device Simulator` prefab via `AssetDatabase.FindAssets`. If either is missing, show a dialog naming the missing sample and stop. Otherwise instantiate both, place the origin at the throne facing the kit, and on the left and right controller transforms add a kinematic Rigidbody anchor, a `StickGrabber` and a `HitSource` (radius 0.04, tip = the controller) with the matching `HandSide`.
- [ ] **Step 5:** Commit: `feat(editor): add menu item that builds the drumset scene`.

### Task 14: Setup guide and manual checklist

**Files:** Create `docs/SETUP.md`

- [ ] **Step 1:** Write the guide: Unity 6 LTS and template choice; copy `Assets/Drumset/` into the project; install packages (XR Interaction Toolkit with Starter Assets and XR Device Simulator samples, OpenXR, XR Hands, Input System) and enable the Meta Quest feature group; switch platform to Android; run `Tools/Drumset/Build Scene`; Play with the simulator; Quest build settings (IL2CPP, ARM64, Vulkan or OpenGLES3, OpenXR plugin, Meta Quest Support).
- [ ] **Step 2:** Add the checklist: each drum sounds; hit strength varies with fake grip and debug keys; soft vs hard hits differ in volume; kick key and hi-hat key work; closing the hi-hat while it rings stops the open sound; a stick can be grabbed, dropped and picked up; both hands cannot hold one stick; a stick thrown out of range respawns; low fake grip makes the stick floppy and high fake grip makes it rigid; a sweep across two overlapping pads plays only the closest.
- [ ] **Step 3:** Commit: `docs(setup): add Unity setup guide and manual test checklist`.

**CHECKPOINT B (author):** follow `docs/SETUP.md`, build the scene, run the checklist in the simulator, and report any compile error or failed checklist line.

---

## Self-review notes

- Spec coverage: hits, grip stiffness, pedals, sound with fallback, hands, scene builder, debug aids, tests, setup guide, kit pieces and layers all map to a task. Cymbal swing and stick rebound are non-goals.
- Names checked across tasks: `HitMath.Strength`, `CooldownGate.TryPass`, `GripMath.Scale/Amount/Step`, `GripState.Update`, `HiHatState.SetPedal`, `HoldRegistry.TryClaim/Release`, `StickBounds.IsLost`, `DrumPad.Hit/SetHiHatPedal/AnyHit`, `DebugKeys.GripOverride`.
- Open risk: joint spring values and sweep sensitivity can only be tuned by the author in Unity; starting values are in Task 10 and Task 8.

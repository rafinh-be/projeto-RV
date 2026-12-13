# VR Drumset: Design

Date: 2026-12-12. Status: draft, awaiting review.

## Intent and why

A small VR game for a class project, built in Unity. The player stands or sits at a virtual drum kit and plays it two ways:

- bare controllers or hands, or
- holding physically simulated drumsticks.

The author has no headset and will test only through the XR Device Simulator (mouse and keyboard). The target hardware is Meta Quest 2 or 3, standalone (Android build). The code is written without being able to open or compile it in Unity, so it must be simple, conservative and easy to debug.

## Goals

- A playable kit: snare, hi-hat, two toms, floor tom, crash, ride, and a kick drum.
- Hits that always register, including fast swings, with volume set by how fast the tip is moving.
- Sticks the player can grab, drop and throw. Grip pressure sets how stiff the stick feels in the hand (see Grip stiffness).
- Foot pedals mapped to controller buttons: one for the kick, one for the hi-hat (hold = closed, release = open, closing it chokes a ringing open hat).
- Works in the editor through the XR Device Simulator, and builds for Quest 2/3.
- Delivered as scripts, a setup guide, and an editor menu item that builds the scene, so the author does little manual wiring.

## Non-goals

Recording or playback, songs, rhythm scoring, multiplayer, MIDI, real foot hardware, a menu system beyond debug controls, stick rebound off drum heads, cymbal swing animation (optional polish only).

## Anti-goals (failure even if it technically works)

- Sticks that jitter, explode or fly away when held.
- Fast swings that pass through a pad without a sound.
- Needing any downloaded asset to produce sound.
- Code that does not compile in the author's Unity version. A clever but fragile approach is worse than a plain one.

## Constraints

- No Unity on the authoring machine. Nothing can be compiled or run here. Prefer stable, long-lived Unity APIs. The author reports compile errors back.
- Unity version (chosen by me, since the author left it open): the current Unity 6 LTS (6000.x), installed from Unity Hub, with XR Interaction Toolkit 3.x and the Input System. Use the VR template if the Hub lists one, otherwise the Universal 3D (URP) template. Write against APIs that exist in 6000.0 and later (for example `Rigidbody.linearVelocity`). Avoid XRI APIs that changed between 2.x and 3.x where a plain Unity equivalent exists.
- The simulator drives controllers with mouse and keyboard. Velocities are rough, grip is probably on/off, and hand tracking may not be simulated. Stick feel cannot be judged in the simulator.
- Quest 2 is the weakest target: few draw calls, few physics objects, simple meshes.
- Anything the author has not confirmed from the class (deadline, grading criteria, mandatory features) is unknown. Build the core first, with each extra as an independent module.

## Approaches considered

1. Kinematic sticks and trigger pads. Simple and reliable, but not physically simulated.
2. Fully physical sticks with real collisions. Most realistic, but fast swings tunnel and tuning blind through a mouse-driven simulator is impractical.
3. Hybrid. Physical grabbable Rigidbody sticks, with hits detected by a swept check of the tip between frames. Looks physical, never misses a fast swing, few values to tune.

Chosen by the author: 3 (hybrid).

## Decided design

### Hit detection

- Each hit source (stick tip, controller hit sphere, optionally a hand fingertip) records its world position every physics step.
- Each step, it sweeps a sphere from last position to current position against the pad layer. The first pad hit triggers a hit.
- Strength is the tip speed, mapped to 0..1 between a minimum speed (below it, no hit) and a maximum speed. Both values are exposed in the Inspector.
- A short per-pad, per-source cooldown stops double triggers.
- A hit plays the pad's sound at that strength and sends a haptic pulse to the controller that caused it.
- Pads use trigger colliders only. Sticks pass through them. Stick rebound is not simulated.

### Grip stiffness

- A custom grabber reads the grip action value (0..1) from an InputActionReference and attaches the stick to the controller with a ConfigurableJoint. This avoids dependence on XRI version differences. The builder may use XRGrabInteractable instead if it is clearly safer.
- Grab starts at grip >= 0.3, release below about 0.2 (hysteresis). The stick must be within reach of the grab point.
- The joint pins the stick's grab point to the hand. Angular spring and damping scale with grip pressure from a loose value at the grab threshold up to full lock at 1.0. A loose grip lets the stick pivot and rebound; a full squeeze locks it to the wrist.
- Spring, damping and the response curve are Inspector fields.
- Debug override: if the simulator reports grip as on/off only, keys raise and lower a fake grip value so the full range can be tested.
- Sticks collide with the floor and stool so they can be dropped, but not with pads or the player's own controllers.

### Pedals

- Kick: tap a configurable button (default right A). Plays the kick at a fixed medium-high strength.
- Hi-hat: hold a configurable button (default left X) to close it. Held = closed sound with short decay. Released = open sound with longer ring. Pressing while the open sound rings stops it (choke).
- Both are InputActionReferences, so they can be remapped.

### Sound

- A DrumSoundBank maps each piece to one or more clips. Clips can be dropped in. If none are assigned, it generates simple drum sounds in code (synthesised AudioClips) so the game works with no downloads.
- Small random pitch and volume variation per hit. A pool of AudioSources per pad so rapid hits overlap.

### Hands

- XR Hands fingertip joint (index tip) is an optional hit source, behind a toggle. It is written but unverified, since the simulator may not simulate hands.

### Scene and player

- No locomotion. The XR Origin starts at the throne, facing the kit. Kit layout uses a standard seated arrangement within arm's reach.
- An editor menu item (Tools > Drumset > Build Scene) builds the kit from primitives, the sticks and the origin. If it fails to compile or run, the same steps are in the setup guide.

### Rig and input (builder-check resolutions, author's calls from review)

- The scene builder does not build an XR rig from code. The setup guide has the author import the XRI Starter Assets and XR Device Simulator samples; the builder then instantiates the Starter Assets XR Origin prefab and the simulator prefab. If a prefab is missing, the builder logs a clear message naming the missing sample and stops.
- Grip, kick and hi-hat actions are small `InputAction`s created in code, not entries in an action asset. Controller bindings use the generic `<XRController>{LeftHand}` / `{RightHand}` layouts (grip value, primary button) so they also match the simulator's simulated controllers. Keyboard fallbacks are bound alongside (kick and hi-hat keys), so pedals work even if the simulator does not map the buttons.
- Kick drum is a visual prop with an audio source and no collider. It is played only by the pedal.
- Simulator testing aims to prove that hits register and that sounds and the hi-hat states work. Varied-strength testing uses debug keys that fire a chosen pad at a chosen strength, and the speed thresholds default low enough that slow simulator swings still register.
- Edit Mode tests live in their own assembly definition, so a broken test cannot stop the game from compiling. They are best effort, since they cannot be run before delivery.
- Unity version is still open (see Open items). The code avoids version-specific names where it can, for example by wrapping Rigidbody velocity access in one small helper, so one place changes if the version differs.

### Debug aids

On-screen or gizmo hit log showing piece and strength; a toggle to show the sweep and hit spheres; the fake grip keys.

### Testing

Pure logic goes in plain C# classes with no Unity dependency so Edit Mode tests in the Unity Test Framework can cover it: speed-to-strength mapping, grip-to-stiffness curve, hi-hat open/closed/choke state machine, sweep math. Scene and joint behaviour is checked by the author in the simulator using the setup guide's checklist.

## Deliverables

- `Assets/Drumset/Scripts/` runtime scripts (hit sources, pads, sound bank, grabber, pedals, hi-hat state, debug).
- `Assets/Drumset/Editor/DrumsetSceneBuilder.cs`.
- `Assets/Drumset/Tests/` Edit Mode tests.
- `docs/SETUP.md`: package list (XR Interaction Toolkit with Starter Assets and XR Device Simulator samples, OpenXR, Meta Quest feature group, XR Hands, Input System), Android and Quest build settings, how to run in the simulator, and a manual test checklist.

## Left to the builder

Exact numbers (speeds, spring and damping values, cooldowns, kit dimensions), mesh shapes, the synthesis method for fallback sounds, the haptics API, file layout details, and how to degrade if a package API differs from what is assumed.

## Open items

- Unity version is settled as Unity 6 LTS (see Constraints). If the author's class mandates a different version, revisit.
- Class requirements and deadline.
- Whether the final demo runs on a real headset or in the simulator or on video.

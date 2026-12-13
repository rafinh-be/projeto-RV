# Phone controllers (v4) design

Status: draft for approval. Builds on branch `feat/kit-interaction-v3`. New branch: `feat/phone-controllers-v4`.

## Intent

The student has no VR headset and Unity runs on a PC without one. Today the drumset can only be tested with the
XR Device Simulator (mouse and keyboard moving two floating controllers). That cannot show whether real strike
motion, the top-only hit rule, hit zones, solid drums and the grip-dependent rebound feel right.

Goal: two Android phones act as the two hand controllers while the game runs in the Unity editor with the
simulator. Each phone reports its 6DoF pose (ARCore, through WebXR in Chrome). Held in a fist like a stick, a phone
moves the on-screen hand and stick with the player's real wrist and arm motion.

Purpose: a dev and test aid only (the student's answer). Minimal UI, rough edges acceptable, documented in
`docs/SETUP.md`.

## Goals

- Real hand motion (position and rotation) drives `Left Controller` and `Right Controller` in the XR rig.
- Existing behaviour is unchanged: hit detection, zones, rebound, grip joint, pedals, cymbal grabs all work as
  with Quest controllers.
- Phone screen supplies grip (analog), trigger and one pedal button per hand.
- No app install on the phones; no extra tools on the PC beyond Unity.
- Phone mode is off unless a phone connects. With no phone, the simulator works exactly as before.

## Non-goals

- Not in a headset build. The component is added only by the simulator-seat build and the explicit menu item.
- No orientation-only fallback, no iPhone support, no hand or arm visuals.
- No haptics to the phone, no server-to-phone data other than closing the socket.
- No pairing UI, QR code or auto-reconnect polish (test aid only).

## Anti-goals

- A change that makes the game behave differently with Quest controllers.
- Anything that must be compiled or run to be believed but has no unit test. Pure logic gets tests; Unity glue stays thin.

## Constraints

- Unity 6 LTS, Input System, XR Interaction Toolkit 3.x, assemblies `Drumset.Runtime` (runtime), `Drumset.Editor`
  (editor only), `Drumset.Tests` (Edit Mode). No new packages.
- Nothing can be compiled or run where this is written. Every test value is hand-computed.
- `JsonUtility` and all `UnityEngine` object APIs are main-thread only. Network threads never touch them.
- On Windows, `HttpListener` needs admin rights for LAN addresses, so the server uses raw `TcpListener`.
- WebXR needs a secure context. Plain `http://<pc-ip>:port` is not one unless Chrome's flag is set.

## Approaches considered

- **A. Virtual `XRController` devices in the Input System.** Existing code untouched, but the simulator's own hand
  devices share the same paths and would fight the phones, and defining the layout means Input System internals that
  cannot be checked here. Rejected.
- **B. Drive the hands directly (chosen by the student).** A `PhoneHand` component moves the controller transform
  and supplies grip, trigger and pedal through a small seam in `StickGrabber` and `PedalInput`, like the existing
  `GripOverride`. No simulator conflict, pure logic is unit-testable.
- **C. Feed poses into the XR Device Simulator's own controllers.** Not a public API. Rejected.

## Design (approach B)

### Data flow

phone page (WebXR pose, 60 Hz) -> WebSocket -> `PhoneServer` threads (raw text only) -> main thread `PhoneHand.Update`
parses, calibrates, moves the controller, publishes grip/trigger/pedal to `PhoneHandInput` -> `StickGrabber` and
`PedalInput` read it before their normal actions.

### Phone page (`Assets/Drumset/Resources/PhoneController.html`, served as a TextAsset)

- URL `http://<pc-ip>:8765/?hand=left` or `?hand=right` picks the hand. No other hand selection.
- Starts an `immersive-ar` WebXR session (`local` reference space, optional feature `dom-overlay` with the control
  panel as the overlay root, so buttons work while the camera view is up). A minimal transparent WebGL layer is
  required to receive frames.
- Each XR frame: `viewerPose.transform` gives the phone camera pose. Send one JSON text frame (below).
- Controls (thumb of the holding hand reaches all): vertical latching **Grip** slider 0..1 (stays where left),
  **Trigger** hold button, **Pedal** hold button, **Set origin** button (3 second countdown, then increments
  `calSeq`). Shows connection state and a "tracking lost" notice. Unsupported browser: shows why, sends nothing.
- Message (one line, field names exact):
  `{"s":"<random id per page load>","hand":"left","p":[x,y,z],"q":[x,y,z,w],"grip":0.6,"trigger":0,"pedal":0,"track":1,"cal":2}`
  `p` in metres and `q` as WebXR reports them (right-handed, +Y up, -Z forward). `track` is 0 when the pose is
  emulated or missing. `cal` is the origin-press counter (sent on every frame so a dropped frame cannot lose a press).

### Unity pure logic (all in `Drumset.Runtime`, all unit-tested)

- `WebSocketProtocol`: `AcceptKey(string clientKey)` (RFC 6455 SHA1 + base64) and
  `TryDecodeFrame(byte[] buffer, int count, out WebSocketFrame frame, out int consumed)` returning
  `NeedMore`, `Ok` or `Invalid`. Handles masked client frames with 7-bit, 16-bit and 64-bit lengths, text and
  close opcodes. Rejects fragmented frames (FIN = 0) and payloads over 65536 bytes.
- `PhoneMessage`: `[Serializable]` class matching the JSON above plus
  `static bool TryParse(string json, out PhoneMessage message)`. False for bad JSON, wrong `hand`, or `p` or `q`
  of the wrong length.
- `PhonePoseMath`: `Vector3 ToUnity(Vector3 webXrPosition)` = (x, y, -z) and
  `Quaternion ToUnity(Quaternion webXrRotation)` = (-x, -y, z, w).
- `PhoneCalibration` (readonly struct): `static bool TryCreate(Vector3 phonePosition, Quaternion phoneRotation,
  Vector3 restPosition, Quaternion restRotation, float positionScale, out PhoneCalibration calibration)` and
  `void Apply(Vector3 phonePosition, Quaternion phoneRotation, out Vector3 position, out Quaternion rotation)`.
  Inputs are already in Unity axes. Heading `F` is the yaw of the phone's forward at calibration (its forward
  vector, projected on the horizontal plane); `TryCreate` returns false when that forward is within 30 degrees of
  vertical. `C = Quaternion.Inverse(F)` maps phone world to rig world (rig faces +Z at identity).
  `position = restPosition + positionScale * (C * (phonePosition - originPosition))`;
  `rotation = (C * (phoneRotation * Quaternion.Inverse(originRotation)) * Quaternion.Inverse(C)) * restRotation`.
  At the origin pose it returns the rest pose exactly; the stick behaves as if rigidly attached at the rest orientation.
- `PhoneHandInput` (static, main thread): `Set(HandSide, grip, trigger, pedal)`, `Clear(HandSide)`, `Clear()`, and
  nullable getters `float? Grip(HandSide)`, `float? Trigger(HandSide)`, `bool? Pedal(HandSide)`. `HandSide.None`
  always returns null. A `[RuntimeInitializeOnLoadMethod]` reset clears it when domain reload is off.

### Unity glue (thin, no unit tests)

- `PhoneServer` (MonoBehaviour): `Application.runInBackground = true` (so play continues while the editor is
  unfocused). `TcpListener` on `IPAddress.Any`, port field default 8765. Accept thread, one thread per client.
  `GET /` and `GET /?hand=..` return the page. `GET /ws` with an upgrade header does the handshake, then reads
  frames, storing only the latest raw text per hand under a lock (hand read by cheap string search for `"hand":"left"`,
  parsed properly later on the main thread). Close frame or read error ends that client. `OnDestroy` stops the
  listener and threads. `OnGUI` box: listening URLs for each local IPv4, and per hand
  waiting / connected / tracking lost / stale. `TryTake(HandSide, out string json)` for `PhoneHand`.
- `PhoneHand` (MonoBehaviour, one per hand): fields `HandSide hand`, `Transform controller`, `PhoneServer server`,
  `float positionScale = 1`, `float staleSeconds = 0.5`. In `Update`: take latest text, parse, convert axes. If the
  session id differs from the last, drop calibration. If `cal` increased and `track` is 1: capture rest pose (first
  time only: the controller's current world pose, before our takeover; later presses reuse it) and call
  `TryCreate`. Until calibrated, publish nothing and leave the controller alone. Once calibrated and tracking:
  disable the pose-driving behaviours on the controller object (any `MonoBehaviour` whose type name is
  `TrackedPoseDriver`, `ActionBasedController` or `XRController`; remember which were enabled), set the controller
  world pose from `Apply`, and publish grip, trigger and pedal. If no message for `staleSeconds`, or `track` is 0:
  `PhoneHandInput.Clear(hand)`, re-enable the drivers we disabled, wait for data. `OnDisable` does the same.
- Seams in existing code: `StickGrabber`: `grip = GripOverride ?? PhoneHandInput.Grip(hand) ?? action value`, trigger the
  same way. `PedalInput.Update` polls `PhoneHandInput.Pedal`: right-hand press edge = kick hit; left-hand held =
  hi-hat closed, released = open. Debug keys and real controllers keep working.
- Hit detection needs no change: `HitSource` already samples the controller transform every frame.

### Editor

- `PhoneRigBuilder.Add()`: finds every `StickGrabber` in the scene (gives hand side and controller transform), adds a
  `Phone Controllers` object with one `PhoneServer` and a `PhoneHand` per hand. Refuses if one already exists.
  Menu `Tools/Drumset/Add Phone Controllers`. `DrumsetSceneBuilder.Build` calls it only when `simulatorSeat` is true.
- `docs/SETUP.md` section 5d: phone setup and checklist (below).

### Setup the student does (goes in SETUP.md)

1. Phones: Chrome, Google Play Services for AR installed, same network as the PC, PC firewall allows Unity on private
   networks. On each phone open `chrome://flags/#unsafely-treat-insecure-origin-as-secure`, enable it, add
   `http://<pc-ip>:8765`, relaunch Chrome.
2. USB fallback if Wi-Fi blocks device-to-device: `adb reverse tcp:8765 tcp:8765`, open
   `http://localhost:8765/?hand=left` (localhost is already a secure context, no flag needed).
3. Press Play in the simulator-seat scene. The Game view shows the URLs.
4. Open `?hand=left` on one phone and `?hand=right` on the other, allow camera, tap Start.
5. Hold each phone like a stick with the camera pointing at the kit, tap Set origin, hold still for 3 seconds.
6. Push the grip slider past 30 percent: the nearest stick flies into that hand. Play.

### Acceptance checklist (student runs it)

- Phones connect, the Game view shows both as tracking; moving a phone moves the matching hand and stick.
- Set origin puts both hands at the rest pose; walking the phone back to the same spot returns to it.
- Moving a phone forward by 20 cm moves the hand forward about 20 cm (times Position Scale).
- Grip slider: loose lets the stick pivot and rebound, firm locks it. Trigger chokes a cymbal. Pedal buttons play
  kick and hold the hi-hat closed.
- Phone off or Chrome backgrounded: the hand goes back to the simulator within about half a second.
- Without any phone: the scene behaves exactly as v3.

## Decisions made on the student's behalf (to check)

- WebXR pose from the start, no orientation-only stage (same API cost).
- Phones take the hands; the simulator keeps the head.
- Grip is a latching slider so the stick can be held with a chosen firmness without a second thumb.
- Origin capture waits 3 seconds after the tap so the phone can be repositioned.
- A hand needs one Set origin per page load; a reload makes a new session id and drops the calibration.
- Positions are 1:1 by default; `positionScale` is the knob for a desk-sized swing.

## Left to the builder

- Exact HTML/CSS layout and styling of the phone page.
- Thread and buffer details in `PhoneServer`, as long as only the latest text per hand crosses to the main thread.
- Whether to log connection events to the Console (yes, one line per connect and disconnect is fine).

## Known risks (cannot be checked here)

- WebXR `dom-overlay` and the Chrome flag behaviour on the student's phones and Chrome version.
- ARCore tracking during fast wrist flicks (blur) and the jitter this puts into hand velocity, which feeds the stick
  joint and the rebound. If it is bad, add smoothing to `PhoneHand` as a follow-up.
- Phone pose arrives at about 60 Hz with network jitter; physics steps at a different rate. No interpolation yet.
- The two phones have separate AR origins; any drift between them shows as the hands drifting apart.

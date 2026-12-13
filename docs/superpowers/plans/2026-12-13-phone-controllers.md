# Phone Controllers (v4) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (inline execution is the default for this project; the author chose native execution for v3). Steps use checkbox (`- [ ]`) syntax.

**Goal:** Two Android phones (Chrome, WebXR AR pose) drive the left and right hand controllers in the XR Device Simulator scene, with grip, trigger and pedal buttons on the phone screen.

**Architecture:** Pure C# logic with Edit Mode tests (WebSocket framing, message parsing, axis conversion, calibration, input registry), thin MonoBehaviours (`PhoneServer`, `PhoneHand`) around it, a self-contained HTML page served from Unity, and an editor builder. Hands are driven directly (approach B): `PhoneHand` moves the controller transform and publishes grip/trigger/pedal to `PhoneHandInput`, which `StickGrabber` and `PedalInput` read first.

**Tech Stack:** Unity 6 LTS, Input System, XR Interaction Toolkit 3.x, `System.Net.Sockets.TcpListener`, WebXR `immersive-ar` (Chrome on Android, ARCore).

**Spec:** `docs/superpowers/specs/2026-12-13-phone-controllers-design.md`

## Working mode

Unity cannot run here. Each task writes tests with the code and commits; hand-check every assertion against the implementation before committing. The author runs the Edit Mode tests at **CHECKPOINT A4** (after Task 4) and the scene with two phones at **CHECKPOINT B4** (end). Then one fresh whole-branch review and one fix pass. Execution starts by creating branch `feat/phone-controllers-v4` from the tip of `feat/kit-interaction-v3`.

## Global Constraints

- Unity 6 LTS APIs only. Namespace `Drumset` (editor code `Drumset.EditorTools`). Runtime code goes in `Assets/Drumset/Scripts/Runtime`, tests in `Assets/Drumset/Tests/EditMode`, editor code in `Assets/Drumset/Editor`.
- Network threads never call any `UnityEngine` API (including `JsonUtility`, `Debug`, `Resources`). They hand raw strings to the main thread under a lock.
- The server uses raw `TcpListener` on `IPAddress.Any`, default port 8765. No `HttpListener`.
- Message field names are exactly `s`, `hand`, `p`, `q`, `grip`, `trigger`, `pedal`, `track`, `cal`. `p` and `q` are in WebXR axes (right-handed, +Y up, -Z forward).
- Phone code is added only by the simulator-seat build and the `Tools/Drumset/Add Phone Controllers` menu item, never to a headset build.
- Without a connected phone nothing in the existing behaviour changes.
- Commits: Angular conventional format, body of 20+ characters, no AI trailer, do not push. Docs under `docs/superpowers/` stay git-ignored. One commit per task.

## Rulings made while planning

- `JsonUtility.FromJson` allocates one `PhoneMessage` per received message (about 60 per second). Accepted for a dev test aid; the v3 "no per-frame allocation" rule is not applied to this path.
- `PhoneMessage.PeekHand` finds the hand by string search (`"hand":"left"`) on the network thread, because `JsonUtility` is main-thread only. The page always writes JSON with `JSON.stringify`, which has no spaces, so the search string is exact.
- Two phones opened with the same `hand` fight over one slot (last message wins); not guarded.

## Review Focus

1. Partial frames, two frames in one read, oversize and unmasked frames never crash or hang the decoder. Pinned in Task 1.
2. Garbage JSON, wrong hand, short `p`/`q`, zero quaternion never reach the controller. Pinned in Task 2.
3. Calibrating with the phone pointing steeply up or down, or with NaN input, is refused. Pinned in Task 3.
4. A phone that drops while a pedal or grip is held: pedal released, hi-hat reopens, simulator drivers re-enabled, input cleared. Pedal part pinned in Task 4; the rest is `PhoneHand` glue (Task 6), checked by reading.
5. Second connection for the same hand, or `?hand=` missing: ignored or last wins, no exception. Missing hand pinned in Task 2.

---

### Task 1: WebSocket protocol

**Files:** Create `Scripts/Runtime/WebSocketProtocol.cs`; Test `Tests/EditMode/WebSocketProtocolTests.cs`

**Interfaces:**
- Produces:
  - `enum FrameStatus { NeedMore, Ok, Invalid }`, `enum FrameKind { Text, Close, Other }`.
  - `readonly struct WebSocketFrame { FrameKind Kind; string Text; }` (`Text` is null unless `Kind` is `Text`).
  - `static class WebSocketProtocol { const int MaxPayload = 65536; string AcceptKey(string clientKey); FrameStatus TryDecode(byte[] buffer, int count, out WebSocketFrame frame, out int consumed); }`.
- `AcceptKey`: base64 of SHA1 of `clientKey + "258EAFA5-E914-47DA-95CA-C5AB0DC85B11"` (UTF-8).
- `TryDecode` rules, in order: fewer than 2 bytes is `NeedMore`; any of RSV1-3 set, FIN clear, opcode 0 (continuation), or MASK clear is `Invalid`; the length is 7-bit, or 126 plus 2 big-endian bytes, or 127 plus 8 big-endian bytes (not enough bytes to read the length is `NeedMore`); a length above `MaxPayload` is `Invalid` as soon as it can be read, before waiting for the payload; fewer than header plus 4 mask bytes plus payload is `NeedMore`. On `Ok`, `consumed` is the full frame size; otherwise 0. Opcode 1 is `Text` (UTF-8 decoded after unmasking), 8 is `Close`, anything else `Other`.

- [ ] **Step 1: Write the tests** (`WebSocketProtocolTests`). A test helper `Masked(string text, byte opcode, byte[] mask)` builds a client frame (FIN set, MASK set, 7/16-bit length). Tests:
  - `AcceptKey("dGhlIHNhbXBsZSBub25jZQ==")` equals `"s3pPLMBiTxaQ9kYGzzhZRbK+xOo="` (RFC 6455 section 1.3).
  - The RFC 6455 section 5.7 masked frame `{0x81,0x85,0x37,0xfa,0x21,0x3d,0x7f,0x9f,0x4d,0x51,0x58}` decodes `Ok`, `Text`, text `"Hello"`, consumed 11.
  - A 200-character text frame (16-bit length) decodes `Ok` with the same text, consumed 208 (2 header, 2 length, 4 mask, 200 payload).
  - The first 5 bytes of the Hello frame, and a 1-byte buffer, give `NeedMore` with consumed 0.
  - Unmasked `{0x81,0x05,'H','e','l','l','o'}` is `Invalid`. FIN clear `{0x01,0x85,...}` is `Invalid`. RSV1 set (first byte 0xC1) is `Invalid`. Opcode 0 is `Invalid`.
  - Header declaring length 65537 (`0x81,0xFF`, then 8 bytes `00 00 00 00 00 01 00 01`) with `count` 10 (header only) is `Invalid`.
  - Close frame `{0x88,0x80,1,2,3,4}` is `Ok`, `Close`, consumed 6. Masked empty ping `{0x89,0x80,1,2,3,4}` is `Ok`, `Other`.
  - Two Hello frames back to back in one buffer: first decode consumed 11; decoding from offset 11 (copy the tail) gives `Ok` again.
- [ ] **Step 2: Implement `WebSocketProtocol`** (`System.Security.Cryptography.SHA1`, `System.Text.Encoding.UTF8`; unmask with `payload[i] ^ mask[i % 4]`).
- [ ] **Step 3: Hand-check** the Hello unmask (`7f^37='H'`, `9f^fa='e'`, `4d^21='l'`, `51^3d='l'`, `58^37='o'`) and the 208 size.
- [ ] **Step 4: Commit** `feat(phone): add websocket frame decoder and handshake key`.

### Task 2: Phone message

**Files:** Create `Scripts/Runtime/PhoneMessage.cs`; Test `Tests/EditMode/PhoneMessageTests.cs`

**Interfaces:**
- Consumes: `HandSide` (existing enum).
- Produces: `[Serializable] class PhoneMessage` with `[SerializeField]` private fields named `s, hand, p, q, grip, trigger, pedal, track, cal` (types: string, string, float[], float[], float, float, int, int, int) and public read-only properties `string Session`, `HandSide Side`, `Vector3 WebXrPosition`, `Quaternion WebXrRotation` (normalized), `float Grip`, `float Trigger` (both clamped to 0..1, NaN is 0), `bool Pedal` (`pedal != 0`), `bool Tracking` (`track != 0`), `int CalibrateCount`.
  - `static bool TryParse(string json, out PhoneMessage message)`: false for null/empty, for JSON that `JsonUtility` rejects (catch `ArgumentException`), for empty `s`, for `hand` other than `"left"` or `"right"`, for `p` length not 3 or `q` length not 4, and for a quaternion with length under 1e-6.
  - `static HandSide PeekHand(string rawJson)`: `Left` if the text contains `"hand":"left"`, `Right` if it contains `"hand":"right"`, else `None`. Null is `None`. Uses no `UnityEngine` API.

- [ ] **Step 1: Write the tests.** Valid `{"s":"abc","hand":"right","p":[0.1,1.2,-0.3],"q":[0,0,0,1],"grip":0.6,"trigger":1,"pedal":1,"track":1,"cal":2}` parses: `Side` Right, `Session` "abc", position (0.1,1.2,-0.3), rotation identity, `Grip` 0.6, `Trigger` 1, `Pedal` true, `Tracking` true, `CalibrateCount` 2 (floats within 1e-5). Same message with `"hand":"left"`: `Side` Left. Same with `"grip":1.7,"trigger":-0.2`: 1 and 0. `q` of `[0,0,0,2]`: rotation w is 1. False for: `"not json"`, `""`, `null`, `{}`, hand `"middle"`, `p` with 2 numbers, `q` with 3 numbers, `q` `[0,0,0,0]`, missing `s`. `PeekHand`: left text gives Left, right text gives Right, `"hand":"x"` gives None, `null` gives None.
- [ ] **Step 2: Implement.**
- [ ] **Step 3: Commit** `feat(phone): parse the pose message sent by the phone page`.

### Task 3: Axis conversion and calibration

**Files:** Create `Scripts/Runtime/PhonePoseMath.cs`, `Scripts/Runtime/PhoneCalibration.cs`; Test `Tests/EditMode/PhonePoseMathTests.cs`, `Tests/EditMode/PhoneCalibrationTests.cs`

**Interfaces:**
- Produces:
  - `static class PhonePoseMath { Vector3 ToUnity(Vector3 webXr); Quaternion ToUnity(Quaternion webXr); }`: position `(x, y, -z)`, rotation `(-x, -y, z, w)`.
  - `readonly struct PhoneCalibration { static bool TryCreate(Vector3 phonePosition, Quaternion phoneRotation, Vector3 restPosition, Quaternion restRotation, float positionScale, out PhoneCalibration calibration); void Apply(Vector3 phonePosition, Quaternion phoneRotation, out Vector3 position, out Quaternion rotation); }`. All inputs are in Unity axes.
- `TryCreate`: false when any input component is NaN, when `positionScale` is not greater than 0, or when `|phoneRotation * Vector3.forward).y| > 0.8660254f` (forward within 30 degrees of vertical). Heading `F = Quaternion.AngleAxis(Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg, Vector3.up)`; `C = Quaternion.Inverse(F)`.
- `Apply`: `position = restPosition + positionScale * (C * (phonePosition - originPosition))`; `rotation = (C * (phoneRotation * Quaternion.Inverse(originRotation)) * Quaternion.Inverse(C)) * restRotation`, normalized.

- [ ] **Step 1: `PhonePoseMathTests`.** `ToUnity((1,2,3))` is `(1,2,-3)`. Identity rotation stays identity (`Quaternion.Angle` under 0.01). WebXR `(0, 0.70710678, 0, 0.70710678)` (90 degrees about +Y): `ToUnity(q) * Vector3.forward` is `(-1,0,0)` within 1e-4. WebXR `(0.70710678, 0, 0, 0.70710678)` (90 degrees about +X): `ToUnity(q) * Vector3.forward` is `(0,1,0)` within 1e-4.
- [ ] **Step 2: `PhoneCalibrationTests`.** Rest position `(0.2,1.0,0.4)`, rest rotation identity unless stated.
  - Origin phone pose `(1,1,1)` with identity rotation: `Apply` at that same pose returns the rest position and rest rotation (position within 1e-5, `Quaternion.Angle` under 0.01), scale 1.
  - Same origin, phone moved by `(0.1,0.2,0.3)`: position is rest plus `(0.1,0.2,0.3)`; with scale 2 it is rest plus `(0.2,0.4,0.6)`.
  - Origin rotation `Quaternion.Euler(0,90,0)` (phone faces +X), phone moved `0.5` along `+X`: position is rest plus `(0,0,0.5)`.
  - Origin rotation identity, phone rotation `Euler(0,45,0)`, rest rotation identity: result rotation is `Euler(0,45,0)` (angle under 0.01). Rest rotation `Euler(0,10,0)` at the origin pose returns `Euler(0,10,0)`.
  - Origin rotation `Euler(0,90,0)`, phone rotation `AngleAxis(30, Vector3.right) * Euler(0,90,0)`: result rotation is `AngleAxis(30, Vector3.forward)` (angle under 0.01).
  - `TryCreate` is true for origin rotation `Euler(45,0,0)`, false for `Euler(80,0,0)`, false for a NaN phone position, false for scale 0, false for scale NaN.
- [ ] **Step 3: Implement both.**
- [ ] **Step 4: Hand-check** the 90 degree yaw case (`C = Euler(0,-90,0)` maps `(0.5,0,0)` to `(0,0,0.5)` because rotation about Y by angle t sends `(x,z)` to `(x cos t + z sin t, -x sin t + z cos t)`) and the world-X case (`C` maps `Vector3.right` to `Vector3.forward`).
- [ ] **Step 5: Commit** `feat(phone): convert webxr poses and calibrate them to the rest hand`.

### Task 4: Phone input registry, pedal edges and the seams

**Files:** Create `Scripts/Runtime/PhoneHandInput.cs`, `Scripts/Runtime/PhonePedalEdges.cs`; Modify `StickGrabber.cs`, `PedalInput.cs`; Test `Tests/EditMode/PhoneHandInputTests.cs`, `Tests/EditMode/PhonePedalEdgesTests.cs`

**Interfaces:**
- Produces:
  - `static class PhoneHandInput { void Set(HandSide hand, float grip, float trigger, bool pedal); void Clear(HandSide hand); void Clear(); float? Grip(HandSide hand); float? Trigger(HandSide hand); bool? Pedal(HandSide hand); }`. `HandSide.None` is ignored by `Set` and null from getters. `Set` clamps grip and trigger to 0..1 and turns NaN into 0. A `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` static method calls `Clear()`.
  - `struct PhonePedalEdges { void Update(bool? down, out bool pressed, out bool released); }`. `null` means the phone is gone. `pressed` is true on the step `down` goes from false to true; `released` is true on the step it goes from true to false or to `null`; otherwise both false.
- `StickGrabber.FixedUpdate`: `float grip = GripOverride ?? PhoneHandInput.Grip(hand) ?? _gripAction.ReadValue<float>();`. `UpdateTriggerHold`: `_triggerState.Update(PhoneHandInput.Trigger(hand) ?? _triggerAction.ReadValue<float>())`.
- `PedalInput` gets `Update()` with two `PhonePedalEdges` fields: right pedal `pressed` calls `kickPad.Hit(kickStrength)`; left `pressed` calls `hiHatPad.SetHiHatPedal(true)` and left `released` calls `SetHiHatPedal(false)`. Null pads are skipped. Update the class comment to mention the phone pedals.

- [ ] **Step 1: `PhoneHandInputTests`** (call `PhoneHandInput.Clear()` in `[SetUp]`): all getters null at start for Left, Right, None. `Set(Left, 0.5f, 0.25f, true)` gives Left grip 0.5, trigger 0.25, pedal true and Right still null. `Set(None, 1, 1, true)` leaves `Grip(None)` null. `Clear(Left)` after setting both hands leaves Right set. `Clear()` clears both. `Set(Left, 2f, -1f, false)` gives grip 1, trigger 0. `Set(Left, float.NaN, float.NaN, false)` gives 0 and 0.
- [ ] **Step 2: `PhonePedalEdgesTests`:** `Update(true)` from fresh gives pressed; a second `Update(true)` gives neither; `Update(false)` gives released; `Update(false)` again gives neither; press then `Update(null)` gives released; `Update(null)` from fresh gives neither; `Update(false)` from fresh gives neither.
- [ ] **Step 3: Implement both classes and the seams** in `StickGrabber` and `PedalInput`.
- [ ] **Step 4: Commit** `feat(phone): let phone input override grip, trigger and pedals`.

**CHECKPOINT A4 (author):** copy `Assets/Drumset` into the Unity project, Window > General > Test Runner > EditMode > Run All. Report compile errors and failures before continuing.

### Task 5: Server and phone page

**Files:** Create `Scripts/Runtime/PhoneServer.cs`, `Resources/PhoneController.html` (under `Assets/Drumset/Resources`)

**Interfaces:**
- Consumes: `WebSocketProtocol` (Task 1), `PhoneMessage.PeekHand` (Task 2).
- Produces: `class PhoneServer : MonoBehaviour` with `bool TryTake(HandSide hand, out string json)` (returns the latest unread raw text for that hand and clears it), `void SetStatus(HandSide hand, string text)` (main thread; shown in `OnGUI`), serialized `int port = 8765`.

- [ ] **Step 1: Implement `PhoneServer`.**
  - `Awake`: `Application.runInBackground = true`; load `Resources.Load<TextAsset>("PhoneController")` into a `byte[]` (log an error and disable if null).
  - `OnEnable`: start `TcpListener(IPAddress.Any, port)`; on `SocketException` log the error and disable. Accept loop on a background thread; each client gets its own thread (`IsBackground = true`). `OnDisable`/`OnDestroy` stop the listener and close the clients.
  - Per client: read until `\r\n\r\n` (cap 8192 bytes, else drop). If the request line is `GET /ws...` with an `Upgrade: websocket` header (case-insensitive) and a `Sec-WebSocket-Key`, answer `HTTP/1.1 101 Switching Protocols` with `Upgrade: websocket`, `Connection: Upgrade`, `Sec-WebSocket-Accept: <AcceptKey>` and a blank line, then loop reading frames into a 131072-byte buffer: decode repeatedly with `WebSocketProtocol.TryDecode`, shift the remaining bytes down; `Invalid` or `Close` ends the client; for a `Text` frame call `PhoneMessage.PeekHand(text)` and, unless `None`, store the text in the slot for that hand under a lock. If the request is `GET /` or `GET /?...`, answer `200 OK`, `Content-Type: text/html; charset=utf-8`, `Content-Length`, `Connection: close` and the page bytes. Anything else gets `404 Not Found`. All exceptions on client threads are swallowed after closing that client (no `Debug.Log` there).
  - `OnGUI` (top-left box): "Phone controllers", one line per local IPv4 address (`NetworkInterface`, operational, not loopback) as `http://<ip>:<port>/?hand=left` and `...right`, then each hand's status string.
- [ ] **Step 2: Write `PhoneController.html`** (one file, no external resources). Required behaviour:
  - Hand from `new URLSearchParams(location.search).get('hand')`; anything but `left`/`right` shows "add ?hand=left or ?hand=right" and disables Start. Session id `Math.random().toString(36).slice(2)`.
  - `WebSocket('ws://' + location.host + '/ws')`; status text shows connecting / connected / closed.
  - Start button: if `navigator.xr` is missing or `isSessionSupported('immersive-ar')` is false, show why and stop. Else `requestSession('immersive-ar', { optionalFeatures: ['dom-overlay'], domOverlay: { root: overlayElement } })`; create a canvas WebGL context with `{ xrCompatible: true }`; `session.updateRenderState({ baseLayer: new XRWebGLLayer(session, gl) })`; `requestReferenceSpace('local')`; `session.requestAnimationFrame(onFrame)`.
  - `onFrame`: request the next frame; bind `session.renderState.baseLayer.framebuffer`, clear to transparent; `frame.getViewerPose(refSpace)`; send `JSON.stringify({s, hand, p:[x,y,z], q:[x,y,z,w], grip, trigger, pedal, track, cal})` when the socket is open. `track` is 1 when a pose exists and `emulatedPosition` is false, else 0 (then send the last known `p`/`q`, or `[0,0,0]` and `[0,0,0,1]`). Show "tracking lost" while `track` is 0.
  - Overlay controls, all reachable by the holding thumb, `touch-action: none`, and each calls `preventDefault()` on `beforexrselect`: a vertical latching Grip slider (0..1, stays where left, starts at 0), a Trigger hold button (1 while pressed, `pointerdown`/`pointerup`/`pointercancel`/`pointerleave`), a Pedal hold button (same), and a Set origin button that shows a 3 to 1 countdown in the status line and then increments `cal` by 1.
  - Big touch targets, dark translucent panels so the camera view stays visible.
- [ ] **Step 3: Hand-check** the handshake response text (exact `\r\n` line endings, blank line at the end) and that the `ws://` host comes from `location.host`.
- [ ] **Step 4: Commit** `feat(phone): serve the controller page and receive poses over websocket`.

### Task 6: PhoneHand

**Files:** Create `Scripts/Runtime/PhoneHand.cs`

**Interfaces:**
- Consumes: `PhoneServer.TryTake`, `PhoneServer.SetStatus` (Task 5); `PhoneMessage` (Task 2); `PhonePoseMath`, `PhoneCalibration` (Task 3); `PhoneHandInput` (Task 4).
- Produces: `[DefaultExecutionOrder(-50)] class PhoneHand : MonoBehaviour` with `void Configure(HandSide hand, Transform controller, PhoneServer server)`, serialized `float positionScale = 1f` and `float staleSeconds = 0.5f`.

- [ ] **Step 1: Implement `PhoneHand.Update`.**
  - `server.TryTake(hand, out json)`; on success record `Time.unscaledTime` as last seen and `PhoneMessage.TryParse`; keep the parsed message as `latest` (ignore failures).
  - Stale (no message for `staleSeconds`) or `!latest.Tracking`: call `Release()`; status "waiting for phone" or "tracking lost"; return.
  - If `latest.Session` differs from the stored session: store it, drop the calibration, set the seen calibrate count to `latest.CalibrateCount`.
  - If `latest.CalibrateCount` is greater than the seen count: update the seen count. Capture the rest pose once (`controller.position`, `controller.rotation`, taken before the drivers are disabled) and call `PhoneCalibration.TryCreate(PhonePoseMath.ToUnity(latest.WebXrPosition), PhonePoseMath.ToUnity(latest.WebXrRotation), restPosition, restRotation, positionScale, out calibration)` (`Apply` gets the converted pose of every later message the same way) on false set status "point the camera at the kit and try again".
  - Not calibrated: status "tap Set origin on the phone"; do not touch the controller or `PhoneHandInput`.
  - Calibrated: if not yet taken over, disable every `MonoBehaviour` on the controller object whose type name is `TrackedPoseDriver`, `ActionBasedController` or `XRController` and that is enabled (remember them in a list; skip null components). `Apply(...)` then `controller.SetPositionAndRotation(position, rotation)`. `PhoneHandInput.Set(hand, latest.Grip, latest.Trigger, latest.Pedal)`. Status "tracking".
  - `Release()`: `PhoneHandInput.Clear(hand)`; re-enable the remembered drivers and clear the list. `OnDisable` calls `Release()` and clears the status.
- [ ] **Step 2: Hand-check** that every exit path that stops driving calls `Release()`, that the rest pose is captured before any driver is disabled and is not recaptured on later presses, and that a changed session id clears calibration.
- [ ] **Step 3: Commit** `feat(phone): drive the hand controllers from phone poses`.

### Task 7: Builder, menu item and setup guide

**Files:** Create `Editor/PhoneRigBuilder.cs`; Modify `Editor/DrumsetSceneBuilder.cs`, `docs/SETUP.md`

**Interfaces:**
- Consumes: `PhoneServer`, `PhoneHand.Configure` (Tasks 5 and 6), `StickGrabber.Hand` (existing), `Drumset.EditorTools` namespace.
- Produces: `static class PhoneRigBuilder { [MenuItem("Tools/Drumset/Add Phone Controllers")] static void AddToScene(); static bool Add(); }`. `Add()` finds every `StickGrabber` in the scene (`Object.FindObjectsByType`), refuses with a dialog if none exist or if a `Phone Controllers` object already exists, otherwise creates `Phone Controllers` (with `Undo.RegisterCreatedObjectUndo`) holding one `PhoneServer` and, for each grabber, a `PhoneHand` configured with the grabber's hand and transform. Marks the scene dirty and returns true.

- [ ] **Step 1: Implement `PhoneRigBuilder`.**
- [ ] **Step 2: In `DrumsetSceneBuilder.Build`,** after both `AddHandComponents` calls, `if (simulatorSeat) PhoneRigBuilder.Add();`. The headset build does not call it.
- [ ] **Step 3: `docs/SETUP.md`:** new section **5d. Phone controllers (optional)** with the six setup steps and the acceptance checklist from the spec, the Chrome flag path and USB `adb reverse` fallback, the firewall note, the `positionScale` knob, and a "things that could not be checked without Unity" paragraph (dom-overlay on the phone, ARCore under fast flicks, hand jitter, drift between phones). Add the menu item to the section 4 text.
- [ ] **Step 4: Commit** `feat(phone): add the phone controllers to the simulator scene and document setup`.

**CHECKPOINT B4 (author):** copy `Assets/Drumset` and `docs/SETUP.md`, run Tools > Drumset > Add Phone Controllers (or rebuild with Build Scene (Simulator seat)), press Play, work through section 5d with both phones.

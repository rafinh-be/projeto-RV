# VR Drumset v3: Design addendum

Date: 2026-12-13. Status: draft, awaiting approval. Builds on v1 (`docs/design.md`) and v2 (`2026-12-12-drumset-v2-design.md`), both implemented.

## Intent

Make playing feel physical and the kit look like a real drum kit. Requested by the author: a better demo (natural, faster stick motion with wrist rotation, more songs); better stick and drum interaction (hits only from above, solid drums, grip-dependent rebound); better visuals (stands, rims, lugs, cymbal shapes, text on the heads). The author also chose two extras: hit zones, and a kick pedal visual with a throne.

## Author's decisions

- Demo: **no hand or arm visuals.** Only the ghost sticks move, with rotation about the grip. (The small translucent sphere where the ghost stick is held stays as it is.)
- Rebound depends on grip: a loose grip rebounds, a firm grip gives a dead stroke.
- Hits count from above only, for sticks, controllers and hands, and for cymbals too.
- Extras: **hit zones** and **kick beater/pedal visual plus throne**. Not included: record and replay, head ripple, lessons mode.

## Calls I made (correct any)

### 1. Top-only hits
- A hit counts only if the tip's movement during the entering step is within 60 degrees of straight down (world down). Pure function `HitDirection.IsDownward(from, to, maxAngleDegrees = 60)`, unit tested.
- `IHittable` gains `bool RequiresDownStrike`. `DrumPad` returns true; `MetronomeButton` returns false (it can be hit from any direction).
- `HitSource` applies the check after picking the entered pad. A sideways or upward entry is consumed (the tip is then "inside"), so moving down afterwards inside the same pad does not fire. The next real stroke re-enters and fires.

### 2. Solid drums and rebound
- Pad colliders stop being triggers. Each collidable pad gets a kinematic Rigidbody (they pulse in size and the cymbals tilt). The kick keeps no collider.
- **Cymbal colliders are 6 cm thick** (the visual stays thin). A 4 m/s swing moves about 4.4 cm per physics step, so a thin collider could be skipped.
- Physics materials (Unity 6 `PhysicsMaterial` assets, created by the builder): drum head with low bounciness (0.1) and friction 0.4, stick with bounciness 0.1. The rebound the player feels comes from the script below, not from the material.
- **Hold joint:** rotation stays free and grip-driven (unchanged). The three linear axes change from `Locked` to `Free` with a stiff drive: spring 6000, damper 40, maximum force 80 N (starting values). With stick mass 0.05 kg this follows the hand with about 7 ms of lag, but when a drum blocks the stick it lags behind and rests on the surface instead of jittering. This is the safety valve for a firm grip, where the stick cannot pivot out of the way.
- **Rebound:** a new `StickRebound` component on each stick handles `OnCollisionEnter` with a `DrumPad`, only while held, with a 30 ms cooldown. It computes the tip's speed along the contact normal and adds an angular velocity about the grip point so the tip lifts, like a wrist rebound:
  - `ReboundMath.Restitution(gripAmount)`: 0.55 at a loose grip (amount 0) falling smoothly to 0.05 at the lock threshold (0.95). `gripAmount` is `GripMath.Amount(grip, engage)`.
  - `ReboundMath.TipSpeed(normalSpeed, restitution, cap = 3)`.
  - `ReboundMath.AngularKick(lever, normal, tipSpeed)` = `cross(lever, normal * tipSpeed) / lever.sqrMagnitude`, zero if the lever is zero. Applied with `AddTorque(kick, ForceMode.VelocityChange)`.
  - A firm grip locks rotation, so the kick does nothing: that is the dead stroke.
- `StickGrabber` passes the current grip amount to the held stick every physics step (`Stick.GripAmount`).
- Pad code that used `GetComponent<Collider>()` or the root renderer for bounds is updated (choke reach, the demo's strike points).

### 3. Hit zones (extra)
- `IHittable.Hit(float strength, Vector3 worldPoint)` replaces `Hit(float strength)`. `DrumPad` keeps a `Hit(float strength)` overload (demo, pedals, debug keys, tests) that plays the Normal zone, and adds `Hit(float strength, HitZone zone)`. `HitSource` passes the tip position.
- `HitZone { Centre, Normal, Edge, Rim }`. Pure `HitZones.Classify(DrumPiece piece, float radialFraction)`, where the radial fraction is the horizontal distance from the pad's axis divided by its radius (0 at the centre, 1 at the edge):
  - Drums: Centre below 0.30, Normal below 0.80, Edge below 0.92, Rim above that (a rim shot on the snare, a rim click on toms).
  - Cymbals: Centre (bell) below 0.18, Normal (bow) below 0.75, Edge above that. The cymbals never return Rim.
- **Sound:** generated clips per zone in `ProceduralDrums`. Centre is lower and fatter, Edge is brighter and thinner, Rim is a short crack. A cymbal bell is a high ping, and a cymbal edge is washier and longer. Assigned clips: `DrumSoundBank.Entry` gets optional `centreClips`, `edgeClips`, `rimClips`. A missing array falls back to `clips` with a small pitch and volume change. The hi-hat has no Rim.
- `DrumPad.LastZone` is shown in the debug overlay. Debug key **Z** cycles the zone the number keys play, because the simulator cannot aim precisely.
- Demo events carry a zone (default Normal), so songs can use rim clicks and bells.

### 4. Kick pedal visual and throne (extra)
- `DrumPad` raises an instance event `Struck(float strength)` on every hit. `KickPedalVisual` subscribes on the kick: the pedal board tilts and a beater arm swings into the kick's batter head (about 80 ms down, 120 ms back, shaped by a pure `BeaterMotion.Angle(t)`). It plays for pedal presses and for the demo alike.
- Pedal board, hinge, beater arm and ball sit on the player's side of the kick. Two angled spurs go on the kick.
- Throne: a round cushion on a post with a three-leg base, behind the player's origin, with no collider (the simulated player stands inside it). A rug under the kit is my small addition.

### 5. Demo motion (sticks only)
- Each ghost stick moves its **grip point** (the hand) along the line from the shoulder marker, and rotates about it (wrist). Between two strikes of one hand, over fraction `u`:
  - Hand position: eased interpolation of the two impact hand positions (`strike point - impactDirection * 0.3`), with a small lift.
  - Stick direction: eased blend of the two impact directions, then pitched up by a **cock angle** `theta(u) = thetaMax(T) * Wrist(u)`.
  - `Wrist(u)`: a fast rise after the strike (the rebound), a peak at about u = 0.35, then an accelerating drop to 0 at u = 1, so the stick is fastest at impact. It is exactly 0 at both ends, so the tip touches the pad on the beat.
  - `thetaMax(T)` grows with the gap `T` in seconds: clamp(20 + 80 * T, 20, 75) degrees.
  - A small roll about the stick axis follows `Wrist(u)` (up to 10 degrees, alternating by hand).
- All of this is pure `SwingMotion` functions with tests. `ArcHeight` and `MaxHeightFor` are removed (no longer used).
- The sphere at the ghost grip rides with the hand, so the rotation reads clearly.

### 6. Demo songs
- `DemoSong { Name, DefaultBpm, LengthBeats, Events }` and `DemoPatterns.Songs`. `DemoEvent` gains `Zone` and `HiHatOpen` (for hi-hat events; default closed).
- Songs: **Rock** (existing, 100 BPM), **Funk** (95, sixteenth hi-hat, ghost snares), **Blues shuffle** (90, triplet swing), **Jazz** (130, swing ride, snare comping, light kick; no hi-hat foot, which would need a new pedal-stomp event type), **Metal** (170, double kick, crashes), **Bossa** (120, rim-click pattern, hi-hat eighths). Each is 16 beats and ends with a fill.
- Selection: `DrumsetSettings.DemoSong` (clamped index). The settings panel gets a Song row (previous and next buttons and a name label). Debug keys **F7 / F8** step through songs.
- Choosing a song sets the metronome tempo to the song's default tempo. The player can change it afterwards. A change while the demo plays restarts the demo on bar one.
- Tests check, for every song: events sorted, beats inside the loop, only the kick uses hand None, every event's hand is a real hand or the kick, and no single hand plays two strikes closer than 80 ms at the song's tempo.

### 7. Kit visuals
- **Structure:** drum roots stay as they are (shell cylinder, collider, audio, pulse). Details are children under a "Details" container with a compensating scale, so child sizes are in metres. Generated meshes are saved as assets under `Assets/Drumset/Meshes`, and the scene must be rebuilt to see them. New material names (`Chrome`, `Brass`, `HeadWhite`) because `MaterialFor` returns an existing asset of the same name.
- **Stands:** snare stand (tripod, pole, basket); a tom post rising from the kick with a crossbar and two arms to the toms; three splayed legs for the floor tom; boom stands (tripod base, pole, angled boom) for the crash and ride; the existing hi-hat stand gets a tripod base and a fixed bottom cymbal under the top one.
- **Rims and hardware:** a ring mesh for the top and bottom hoops on every drum; 6 to 8 lugs around each shell with tension rods up to the hoop. Lugs and rods are combined into one mesh per drum to keep draw calls low (Quest 2).
- **Cymbals:** a generated lathe mesh with a bell dome, a slightly drooping bow, real thickness, and a spindle with a felt on the stand. The root's own renderer is turned off; the 6 cm collider stays.
- **Heads:** a thin head disc on top of each drum with a generated texture (off-white, a concentric ring) and a `TextMesh` lying flat on it. Text: "SNARE" on the snare, "VR DRUMS" on toms, floor tom and the kick's batter side.
- `MeshFactory` (ring, lathe cymbal, tripod parts) is runtime-assembly pure geometry, with tests that check indices are in range and bounds are as expected.

## Goals and non-goals

Goals: every item works in the XR Interaction Simulator; new pure logic has Edit Mode tests; no per-frame allocations in new code; the Quest 2 budget is respected (combined meshes, no extra lights).

Non-goals: hand or arm visuals for the demo; record and replay; head ripple or flash; lessons mode; locomotion; real-headset tuning.

## Approaches considered

- **Collision and rebound.** (A, chosen) Solid pads, a stiff spring hold joint, a scripted grip-scaled wrist rebound on top of a small physics bounce. (B) Pads stay triggers and a script stops the stick: more controllable but less natural, and sticks would not collide with anything else.
- **Demo motion.** (A, chosen, with the author's change) Move the grip and rotate the stick about it, with a whip-shaped wrist profile. Ghost hands and arms were considered and dropped by the author.

## Order of work (one commit per step)

1. Top-only hits.
2. Hit zones (interface change, zone sounds, debug key Z).
3. Solid drums and the spring hold joint.
4. Grip-scaled rebound.
5. Demo stick motion.
6. Demo songs and the song selector.
7. Kick pedal visual and throne.
8. Kit visuals.
9. SETUP.md update.
Then one fresh whole-branch review.

## Risks to check at the checkpoint

- Stick feel against solid drums with the simulator's mouse-driven hands: the spring values and the rebound curve are starting points and will need one or two tuning rounds. Both are Inspector values.
- Continuous collision against kinematic pads is the reason for the thick cymbal colliders. If a stick still passes through a cymbal on very fast swings, tell me.
- A stick resting on a head keeps the tip inside the hit sphere, so tiny rebounds under about 1.5 cm do not re-fire (rolls on one drum may need a smaller hit radius).
- `TextMesh` with the built-in font uses an unlit text shader; check that the text is readable and not pink in your render pipeline.
- Cymbal visuals sit on a thicker invisible collider, so a stick may stop 1 to 2 cm above the visible surface; the cymbal mesh is placed to keep that small.

## Left to the builder

Exact dimensions, colours, positions of stands, lug counts, zone sound synthesis parameters, the six song patterns beat by beat, panel layout for the Song row, and file layout.

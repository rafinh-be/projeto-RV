# VR Drumset: Setup and Test Guide

Unity 6 LTS (6000.x), Meta Quest 2/3 (Android), tested in the XR Device Simulator.

## 1. Create the project

1. In Unity Hub, install the latest Unity 6 LTS with the **Android Build Support** module (including OpenJDK and Android SDK/NDK).
2. New project: use the **VR** template if the Hub lists one, otherwise **Universal 3D (URP)**.
3. Copy the `Assets/Drumset/` folder from this repo into the project's `Assets/` folder.

## 2. Install packages (Window > Package Manager)

- **XR Interaction Toolkit** (3.x). In its **Samples** tab, import **Starter Assets** and **XR Device Simulator**.
- **XR Plugin Management**, then **OpenXR**.
- **Input System** (if asked to restart and switch the input backend, accept; Active Input Handling must be *Input System Package (New)* or *Both*).
- **XR Hands** (optional, only for bare-hand tracking).

Then open **Edit > Project Settings > XR Plug-in Management**:
- Android tab: tick **OpenXR**, and under OpenXR add the **Meta Quest Support** feature.
- In OpenXR, add the **Oculus Touch Controller Profile** interaction profile.
- Optional hands: enable the **Hand Tracking Subsystem** feature.
- Open **Project Validation** (same window) and press **Fix All**.

## 3. Check it compiles and the logic tests pass

1. Wait for compilation. The Console must show **no red errors**. If it does, copy them to me.
2. **Window > General > Test Runner > EditMode > Run All.** Every test should pass.

## 4. Build the scene and play in the simulator

1. Open or create an empty scene (delete the default Main Camera if you like; the builder disables extra main cameras anyway).
2. **Tools > Drumset > Build Scene (Simulator seat)**. This adds the XR Device Simulator and raises the kit and floor by 0.45 m so the seated-height kit is reachable from the simulator's standing camera. Save the scene. (Run it once per scene; it refuses to build twice.)
3. Press Play. The XR Device Simulator controls the headset and controllers with mouse and keyboard (its on-screen help lists the keys).

The simulator-seat build also adds the phone controllers (section 5d). To add them to a scene you already built, use **Tools > Drumset > Add Phone Controllers**.

For a real headset use **Tools > Drumset > Build Scene** instead. It has no height offset and does **not** add the simulator, which must stay out of device builds. The builder also turns off the rig's locomotion, and a `PhysicsRate` component sets the physics step to 90 Hz to match headset tracking.

### Debug keys (Play mode)

| Key | Action |
|---|---|
| 1 to 8 | Fire snare, hi-hat, tom 1, tom 2, floor tom, crash, ride, kick (Right Shift = hard hit, otherwise medium) |
| K | Kick pedal |
| H (hold) | Hi-hat pedal (closed while held) |
| [ and ] | Lower or raise the fake grip value |
| F2 | Turn the fake grip on or off |
| F1 | Show or hide the hit overlay |
| C | Choke every cymbal (stops its ring, spin and wiggle) |
| F3 | Start or stop the metronome |
| F4 | Start or stop the auto-play demo |
| F5 / F6 | Lower / raise the metronome tempo by 5 BPM |
| F7 / F8 | Previous / next demo song |
| F9 | Start or stop a play-along session |
| Z | Change the hit zone the number keys play (Centre, Normal, Edge, Rim) |

On a headset, the kick is the **right A** button and the hi-hat pedal is the **left X** button (hold).

## 5. Manual checklist (do in the simulator)

- [ ] Every drum makes a sound with keys 1 to 8.
- [ ] Soft and hard (Right Shift) hits differ in volume.
- [ ] Every drum pops bigger when hit (the kick too, when you press K), wobbles, and settles back to its normal size. Hard hits pop more than soft ones. Change `Pulse Amount` on a `DrumPad` to tune it, or set it to 0 to turn it off.
- [ ] K plays the kick. Holding H changes the hi-hat to the short closed sound; releasing gives the long open sound.
- [ ] Hit the hi-hat open (key 2, wait for it to ring), then press H: the ringing stops.
- [ ] With F2 on and a low fake grip (about 0.35), a held stick feels floppy. Raise it to 1.0 and it is rigid.
- [ ] The crash, ride and open hi-hat spin when hit, keep spinning while slowing down, and wiggle (tilt back and forth). Hitting again while spinning speeds it up in the same direction. The hi-hat does nothing of the sort while the pedal (H) is held, and pressing H while it spins stops it. Turn this off with `Cymbal Motion` on a `DrumPad`.
- [ ] A stick can be grabbed, dropped, and picked up again. Both hands cannot hold the same stick.
- [ ] A stick dropped or thrown more than about 0.75 m from the table returns to it after resting about 2 seconds.
- [ ] Picking a stick up does not make a sound (no spurious hit from the grab).
- [ ] Pulling the tip out of a drum after a hit does not play a second hit.
- [ ] Swinging a controller or stick tip through a pad plays it, and a very slow movement does not.
- [ ] Sweeping through two overlapping pads plays only the nearer one.

## 5b. The extras (checklist)

Rebuild the scene after updating the scripts (delete the old `Drumset Kit`, rig and simulator first, or use a fresh scene).

- [ ] **Stick trails:** a fast swing leaves a fading orange trail behind a stick tip; slow movement leaves none. The "Stick trails" toggle in the settings panel turns them off.
- [ ] **Hi-hat pedal:** hold H. The pedal near the left foot tilts down and the hi-hat cymbal drops about 2.5 cm; both ease back up on release. Closing an open hat also plays a short "chick".
- [ ] **Grab to choke:** hit the crash and let it ring, then press C. The ring, spin and wiggle stop. In a headset, press the trigger with a hand within 10 cm of a cymbal: this works while that hand is still holding a stick, and the cymbal stays choked until you let go. With an empty hand, grip does the same instead of pulling a stick in.
- [ ] **Reverb:** raise "Reverb" in the settings panel and hit a drum: the sound gets a room tail. At 0 it is dry. The metronome click stays dry.
- [ ] **Metronome** (beside the player's right hip, facing the player): F3 or hitting its base with a stick tip starts and stops it. It clicks on every beat (a higher click on every fourth), the pendulum swings with the click, the display shows the BPM, and the weight sits higher for slower tempos. In a headset, press grip next to the weight and drag it along the arm to change the tempo. The pendulum rests at the centre while the weight is held. In the simulator use the "Tempo" slider or F5/F6. Changing the tempo while it runs keeps the beat steady (no skipped or doubled clicks).
- [ ] **Auto-play demo:** F4 or the "Auto-play demo" toggle. The metronome restarts, the drums play a 4-bar song (Rock by default; pick another in the panel or with F7/F8), and two translucent ghost sticks swing and strike each drum on the beat. The demo follows the metronome's beat, so changing the tempo speeds both up together, and turning the metronome off ends the demo. Turning the demo off hides the ghost sticks, opens the hi-hat and puts the metronome back to how it was before the demo.
- [ ] **Settings panel** (to the player's left): the sliders and toggles respond to a poke or ray from the controllers (the builder adds the XR UI input module if the scene has none). Moving the Tempo slider moves the metronome weight, and starting the metronome elsewhere flips its toggle.
- [ ] **Hit sensitivity:** raise it and gentle swings become harder hits.

Things that could not be checked without Unity, so look at them first if something is off: the XR UI wiring (`TrackedDeviceGraphicRaycaster`, `XRUIInputModule`), the reverb zone on Quest, dragging the metronome weight with the simulator's controllers, and the ghost stick arc and shoulder positions (the `DemoPlayer` and `Ghost Shoulder` objects).

## 5c. v3: interaction and look (checklist)

Rebuild the scene again (delete the old `Drumset Kit`, rig and simulator first, or use a fresh scene). If the materials look wrong, delete `Assets/Drumset/Materials`, `Meshes` and `Textures` first so they are regenerated.

- [ ] **Top-only hits:** swing a stick or controller tip into a drum from the side, or lift it up into a drum from below: no sound. Strike down onto it: sound. The metronome base still reacts from any direction. `Max Down Angle` on a `HitSource` (default 60) sets how steeply downward a strike must be.
- [ ] **Solid drums:** a held stick rests on a drum head and does not pass through. Pushing the controller further down leaves the stick on the surface (it lags behind the hand); it does not shake or fly off. Cymbals stop the stick too, and so does the bell dome.
- [ ] **Rebound:** with the fake grip on (F2, `[` and `]`), a low grip (about 0.35) gives a lively rebound after a hit and a grip near 1.0 gives a dead stroke. Tuning values: `Linear Spring`, `Linear Damper` and `Linear Max Force` on `StickGrabber` (how tightly a held stick follows the hand), and `Strength Multiplier` on `StickRebound`.
- [ ] **Hit zones:** press Z to change the zone, then 1 to 8: centre, edge, rim (a crack on drums) and bell, bow and edge (on cymbals) sound different. The overlay shows each hit's zone. Aiming a stick at the middle or the edge of a drum picks the zone too.
- [ ] **Demo motion:** the ghost sticks cock up after each strike, whip down so they are fastest at impact, and twist a little. The tip still lands on the drum exactly on the beat.
- [ ] **Songs:** F7/F8 or the Song buttons in the panel switch between Rock, Funk, Blues, Jazz, Metal and Bossa. A new song sets the tempo, and the demo restarts on bar one. Funk has one open hi-hat that the next hit closes (with a chick).
- [ ] **Kick pedal:** every kick (K, A button, or the demo) swings the beater into the kick head and dips the pedal board. A throne stands behind the stick table and a rug lies under the kit.
- [ ] **Stands:** every drum and cymbal has a stand or legs (snare stand, tom post and arms, floor tom legs, boom stands for the crash and ride, hi-hat tripod with a bottom cymbal).
- [ ] **Looks:** hoops and lugs on the drums, an off-white textured head with the text "SNARE" or "VR DRUMS" readable from the player's seat, and brass cymbals with a bell and a drooping bow.

Things that could not be checked without Unity: the spring and rebound feel, the text size and shader of the head text, how a stopped stick sits against the cymbals (they have an invisible 6 cm collider), and the stand and boom positions.

## 5d. v4: two Android phones as hand controllers (optional)

Use two phones as the left and right hand when you have no headset. Each phone runs a web page in Chrome that streams its AR pose (position and rotation) to Unity. Hold a phone like a drumstick. The simulator keeps the head; the phones take over the hands. Without a phone connected, nothing changes.

**Setup (once per phone)**

1. Install Chrome and "Google Play Services for AR" from the Play Store. Phone and PC must be on the same network, and the PC's firewall must allow Unity on private networks.
2. In Chrome open `chrome://flags/#unsafely-treat-insecure-origin-as-secure`, set it to Enabled, add `http://<pc-ip>:8765` to the box (the address Unity shows), and relaunch Chrome. WebXR only runs on secure pages and this flag marks your PC as one.
3. If the network blocks phone-to-PC traffic (campus Wi-Fi often does): connect the phone by USB with USB debugging on, run `adb reverse tcp:8765 tcp:8765` on the PC, and open `http://localhost:8765/?hand=left` on the phone. No flag is needed for `localhost`.

**Each session**

1. Build the scene with **Build Scene (Simulator seat)** (or add the phones with **Tools > Drumset > Add Phone Controllers**) and press Play. The Game view shows a box with the addresses, one line per hand.
2. On one phone open `http://<pc-ip>:8765/?hand=left`, on the other `...?hand=right`. Allow the camera and tap **Start AR**.
3. Hold each phone like a stick, camera pointing at the kit (not steeply up or down), tap **Set origin** and hold still for 3 seconds. The Game view box then shows "tracking" for that hand.
4. Raise the **Grip** slider past 30 percent: the nearest free stick flies into that hand. The slider stays where you leave it. A low value lets the stick pivot and rebound, a high value locks it. **Trigger** chokes a cymbal. The right phone's **Pedal** button plays the kick, the left phone's holds the hi-hat closed.
5. Reloading a phone's page needs a new Set origin.

**Tuning:** `Position Scale` on each `PhoneHand` (under `Phone Controllers`) is how far the hand moves per metre of phone movement. Raise it (for example 1.5 to 2.5) so small arm movements at a desk reach the whole kit. `Stale Seconds` is how long a silent phone, or lost AR tracking, is bridged before the simulator takes the hand back. `Smoothing Seconds` (default 0.02) eases the phone's 60 Hz pose steps; set 0 to turn it off, raise it if the hand looks jittery. Lock the phone's screen rotation (auto-rotate off) before you start, so turning the phone like a stick does not rotate the page.

- [ ] **Connect:** both phones show up in the Game view box and reach "tracking" after Set origin.
- [ ] **Follow:** moving a phone moves the matching hand and stick; moving it 20 cm forward moves the hand about 20 cm times `Position Scale`.
- [ ] **Origin:** after Set origin the hand is at its rest pose; returning the phone to the same spot returns the hand there.
- [ ] **Buttons:** the Grip slider changes the stick's looseness, Trigger chokes a cymbal, the pedal buttons play the kick and hold the hi-hat.
- [ ] **Drop-out:** switching the phone's screen off or leaving Chrome gives the hand back to the simulator within about half a second, with no stuck pedal.
- [ ] **No phone:** with no phone connected the scene plays exactly as before.

Things that could not be checked without Unity and real phones: the page's controls inside the AR view (the `dom-overlay` feature), ARCore tracking during fast wrist flicks (blur can make the hand jitter, which feeds the stick joint and the rebound), whether the right component is disabled to hand the controller over (the Console warns if none is found), delay on busy Wi-Fi, and the two phones drifting apart because each has its own AR origin. The server listens on every network interface with no login, so use it on a network you trust.

## 5e. v5: labels, real samples, play-along

Rebuild the scene (a fresh scene, or delete the old `Drumset Kit`, rig, simulator and `Phone Controllers` first). If the materials look wrong, delete `Assets/Drumset/Materials`, `Meshes` and `Textures` first so they are regenerated.

**Real drum samples.** `Assets/Drumset/Audio/Kit/<Piece>/` holds 37 mono FLAC files from Big Rusty Drums by Karoryfer Samples (CC0, see `CREDITS.txt` there): snare (normal, edge, rim shot), closed and open hi-hat with the pedal chick, three toms, crash, ride (the bell is the centre zone) and kick, each in a soft, medium and hard version. Files are named `variant_layer_take` (for example `normal_2_1.flac`). The scene builder fills the sound bank from these. To refill an existing scene use **Tools > Drumset > Fill Sound Bank From Samples**. To use another kit, put files in the same folders and names, or edit `tools/prepare-samples.sh` and run it. A drum with no folder keeps its generated sound. Stronger hits pick a harder layer.

**Play along.** Choose a song in the settings panel, switch **Play along** on (or press **F9**). There is a one-bar count-in with the metronome click, then the song plays four times through as notes. A ring closes in on each drum (and in front of the kick) as its note comes due; hit the drum when the ring reaches it. A hit within 45 ms is Perfect, 90 ms Good and 130 ms Ok. A note not hit in time is a Miss and breaks the combo. The score panel above the toms shows points, combo (the multiplier rises every 10 in a row, up to 4 times), and how early or late the last hit was. A summary with a letter grade appears at the end. The tempo is the BPM slider. Turning the metronome off or choosing another song stops the session. The demo and play-along exclude each other.

**Tuning (on `Play Along`):** `Latency Ms` shifts hit times if the sound is late (raise it when you hit on the ring but score as late), `Loops`, `Count In Beats`, `Cue Lead Beats`, and the three windows.

- [ ] **Labels:** the words on the drum heads are hidden by the controller and sticks when they are in front of them.
- [ ] **Samples:** every drum sounds recorded; soft hits sound different from hard ones; snare edge and rim hits (Z key, then 1) and the ride's centre sound different; the hi-hat open and closed and the pedal chick are recorded sounds.
- [ ] **Missing samples:** temporarily rename a drum's folder; that drum plays its generated sound and nothing errors.
- [ ] **Play-along:** count-in, rings on the right drums at the right time (kick included), hits score with an early or late readout, misses break the combo, the summary and grade show at the end.
- [ ] **Exclusion:** starting the demo stops a session and starting a session stops the demo; turning the metronome off stops the session.
- [ ] **Play-along off:** the scene plays as before.

Things that could not be checked without Unity: label depth and size from your seat, how the pack sounds on each drum and its loudness balance, ring placement and visibility (the kick ring is on the face toward the player), the score panel position, timing accuracy against audio delay (the beat clock moves once per frame, so a hit can be off by one frame, about 11 to 16 ms), and how the FLAC files import (they are compressed to Vorbis by Unity on import).

## 6. Quest build

1. **File > Build Profiles**: switch to **Android**.
2. Player Settings: Scripting Backend **IL2CPP**, Target Architectures **ARM64**, Minimum API Level **29** or higher, Graphics API **Vulkan** or OpenGLES3.
3. Connect the Quest (developer mode on) and **Build And Run**.

## 7. Bare hands (optional, not testable in the simulator)

Use the Starter Assets hands rig, then add `HandHitSource` and a `HitSource` to an empty object per hand, set the hand side, create a small child transform for the fingertip, and assign it as the tip in both components. Set the `Tracking Space` to the camera offset under the XR Origin.

## Troubleshooting

- **No sound:** the camera needs an Audio Listener (the XR rig's camera has one). Check the volume and the Console.
- **Pink materials:** the project is not URP and the shader fallback failed. Delete `Assets/Drumset/Materials` and rebuild.
- **Hits never fire:** lower `Min Speed` on the `HitSource` components (simulator movement is slow), and confirm the pads are on the `DrumPad` layer.
- **Stick will not grab:** the overlay (F1) shows each hand's grip value and HOLDING when a stick is held. If grip stays at 0.00 when you press the simulator's grip key, the grip input is not reaching the game: use the fake grip (F2, then `[` `]`) to test grabbing. Pressing grip pulls the nearest free stick within `Summon Range` (1.5 m) into the hand, so you do not need to line the controller up with it.
- **Stick jitters when held:** raise the `Damper` values or lower `Full Spring` on the `StickGrabber`.
- **Debug keys 1-3 also change what WASD controls:** the XR Device Simulator may use those keys itself. If so, edit `DrumKeys` in `DebugKeys.cs`.
- **The kit's Assembly "Drumset.Hands" does not compile or is skipped:** it only builds when the XR Hands package (1.0 or newer) is installed, which is intended.

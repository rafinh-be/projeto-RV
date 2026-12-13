# VR Drumset v2: Design addendum

Date: 2026-12-12. Status: draft, awaiting approval. Builds on `docs/design.md` (v1, implemented).

## Intent

Make the kit feel alive and give the player controls inside the scene. Eight additions, requested by the author: stick trails, hi-hat pedal visual, hi-hat chick, grab-to-choke, reverb, a physical interactive metronome, an auto-play demo with moving sticks, and a diegetic settings panel like the Unity VR template's.

## Author's decisions

- Demo: **ghost sticks**. Its own two translucent sticks, separate from the real ones, so the player can play along.
- Settings panel: **world-space UI** (uGUI canvas) interacted with through the XR Interaction Toolkit rig (poke or ray), like the VR template. Built from standard uGUI controls.
- Metronome tempo: **grab and slide the weight** along the pendulum arm with grip. A physical text display on the metronome shows the BPM.

## Calls I made (correct any)

- **Trails:** a `TrailRenderer` on each stick tip, emitting only during fast swings. Ghost sticks get them too.
- **Hi-hat pedal visual:** a pedal that tilts, and the hi-hat's cymbal drops 2.5 cm while closed. Animated by smoothing, driven by an event from the hi-hat pad.
- **Chick:** a short sound when the pedal closes an open hat. Uses assigned clips, otherwise a generated one.
- **Choke:** pressing grip with the hand within 10 cm of the crash, ride or an open hi-hat stops its sound, spin and wiggle for as long as grip is held. This takes priority over pulling a stick in. A debug key (C) does it without hand positioning.
- **Grip priority:** cymbal choke, then metronome weight, then stick pickup. Implemented as grip interactables registered with a small static list that `StickGrabber` asks first.
- **Reverb:** one `AudioReverbZone` around the kit (preset Room), and each drum's audio sources get `reverbZoneMix` from a Reverb slider. The metronome click bypasses reverb.
- **Metronome:** a pendulum that swings with a click on each beat (higher click on the first of four), scheduled on the audio clock for accuracy. The weight's height sets tempo, 40 to 208 BPM, higher is slower. Hitting the metronome's base starts or stops it. Also controllable from the settings panel.
- **Demo:** a 4-bar rock beat (closed hi-hat eighths, kick on 1 and 3, snare on 2 and 4, a tom fill in the last bar, crash on the first beat), looping at the metronome BPM, starting the metronome in sync. Ghost sticks pivot from fixed shoulder points, and each tip travels along an arc between its next strikes, touching the pad exactly on the beat. Hits are fired by the demo itself, not by the hit sensor. Kick is played by the demo's foot (no stick).
- **Settings:** master volume, reverb, metronome volume, metronome BPM, metronome on/off, trails on/off, hit sensitivity, demo on/off. Held in one `DrumsetSettings` component other parts read.
- **Panel placement:** a console to the player's left at chest height, tilted toward the player.

## Goals and non-goals

Goals: each feature works in the XR Device/Interaction Simulator; pure logic is unit tested; no per-frame allocations; Quest 2 budget respected (no per-pad reverb filters; one zone).

Non-goals: custom drum patterns or an editor for them, recording/playback, a kick pedal visual, real XR hand-menu behaviour (palm-up), multiple demo songs.

## Risks to check at the checkpoint

- XRI UI wiring (`TrackedDeviceGraphicRaycaster`, `XRUIInputModule`) is version sensitive and cannot be verified here.
- `AudioReverbZone` behaviour on Quest and in the editor.
- Metronome weight dragging needs a hand near the weight, which is awkward with the simulator: the settings panel and debug keys cover tempo.
- Ghost stick motion is tuned by eye; arc height and shoulder positions are Inspector values.

## Left to the builder

Exact dimensions, colors, spring and arc values, panel layout, the click and chick synthesis, and file layout.

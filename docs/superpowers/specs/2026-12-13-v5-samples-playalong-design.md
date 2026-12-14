# v5 design: head label fix, real samples, play-along

Status: draft for approval. Branch `feat/samples-playalong-v5`, cut from the tip of `feat/phone-controllers-v4`.
Kit setup, new instruments and Quest passthrough are a separate later batch (v6).

## Intent

The student has no headset, so everything is judged in the XR Device Simulator and, later maybe, on a Quest.
Three things:

1. The word on each drum head ("SNARE", "VR DRUMS") draws in front of the controller and sticks.
2. Drum sounds are generated; the student wants real recorded drums.
3. A way to practise: the game shows which drum to hit and when, and scores the timing.

## Goals

- Head text is hidden by anything in front of it (controller, sticks, drums).
- Hits play recorded samples with several strengths per drum and no machine-gun repeats, from a free
  public-domain (CC0) kit committed to the repo in small compressed files. Any drum with no samples still plays the
  generated sound, so the game always works.
- Play-along: pick a song, press Start, get a one-bar count-in, then the song plays four times through as targets.
  Each target shows as a ring closing in on its drum. Hits are scored by timing. A score panel shows points, combo,
  accuracy and early or late, and a summary with a letter grade at the end.

## Non-goals

- No MIDI or file import of songs, no multiplayer, no saved high scores.
- No scoring of which hand, hit zone or hit strength; only the drum and the time.
- No hit flash on the pads, no backing track beyond the metronome click.
- No automatic audio-latency calibration (one tunable number).

## Anti-goals

- A change that stops the game working when no samples are present.
- Anything that makes the existing demo, metronome or phone controllers behave differently when play-along is off.

## Constraints

- Unity 6 LTS, assemblies `Drumset.Runtime`, `Drumset.Editor`, `Drumset.Tests` (Edit Mode). No new packages. Nothing
  can be compiled or run where this is written; pure logic gets hand-checked tests.
- Samples are committed as mono OGG, kept small (target under 15 MB in total). Source WAVs and the downloaded
  archive stay outside the repo.
- The `DrumPiece` enum is not changed in this batch (v6 will extend it); sample folders are named after the piece.
- Downloading anything needs the student's explicit yes with filename, source and size, asked at that step.

## Approaches considered

- **Label:** (a) a depth-testing text shader, (b) TextMeshPro 3D, (c) text baked into the head texture, (d) uGUI
  `Text` on a tiny world-space canvas. Chosen: **(d)**. This differs from the shader proposed in chat for the same
  goal. Reason: the built-in world-space UI material already tests depth, there is no shader to get wrong without a
  compiler, and no font-texture binding to break (a custom material on a `TextMesh` has to follow the dynamic font
  atlas). TextMeshPro needs a manual essentials import; baking needs a render step.
- **Samples:** (a) trimmed CC0 kit committed as compressed OGG (chosen), (b) keep samples out of git and let the
  student download them (not reproducible).
- **Play-along:** timed notes judged by timing with approach rings on the pads (chosen), against falling notes on a
  lane panel (pulls the eyes off the kit) and learn mode that waits for the player (no tempo to score).

## Design

### 1. Head label (Task 1)

- In `KitDetailBuilder`, replace `AddHeadText` (a `TextMesh` with the font's material) with a small world-space
  `Canvas` child of the drum container, positioned and rotated exactly as the old text object was:
  canvas `RectTransform` size 200 by 60, local scale 0.001 (so 20 by 6 cm), a child `Text` using
  `LegacyRuntime.ttf` (fall back to `Font.CreateDynamicFontFromOSFont("Arial", 16)`), font size 40, centred,
  colour `(0.25, 0.25, 0.28)`, `raycastTarget` off. No `GraphicRaycaster`, no `CanvasScaler`.
- Remove nothing else. Existing scenes keep their old `TextMesh` until rebuilt.

### 2. Samples (Tasks 2 to 5)

Pure logic (`SampleLayers`, tests):

- `int Layer(float strength, int layerCount)`: 0 for a count of 0 or 1, NaN or negative strength; strength is clamped
  to 0..1; result is `min(count - 1, floor(strength * count))`.
- `float Gain(float strength, int layerCount)`: for a count of 0 or 1 it returns `Clamp01(strength)` (NaN is 0, as
  today). Otherwise it returns `0.6 + 0.4 * p` where `p` is the position inside the chosen layer,
  `p = clamp01(strength * count - layer)`; strength 1 gives `p = 1`.
- `int NextRoundRobin(int count, int last, float random01)`: 0 when `count <= 1`; when `last` is outside
  `0..count-1` it returns `min(count - 1, floor(random01 * count))`; otherwise it picks among the other
  `count - 1` clips: `pick = min(count - 2, floor(random01 * (count - 1)))`, then `pick + 1` if `pick >= last`.

`DrumSoundBank` changes:

- New `[Serializable] class ClipGroup { AudioClip[] clips; }` (all round-robin takes of one layer).
- `Entry` gains `ClipGroup[] layers, openLayers, centreLayers, edgeLayers, rimLayers`, softest layer first. The
  existing flat arrays stay; a non-empty layer array for a variant wins over the flat array of that variant.
- `Get(DrumPiece piece, bool hiHatOpen, HitZone zone, float strength, out bool zoneSpecific, out float gain)`.
  Same variant and fallback order as today (open for the hat, zone array, plain array, generated). `gain` is
  `SampleLayers.Gain` for a layered variant and `Clamp01(strength)` otherwise. The old 4-argument `Get` stays and
  calls the new one with strength 1 (existing tests keep working). The bank remembers the last round-robin index
  per piece, variant and layer.
- `public void SetEntries(Entry[] newEntries)` and `public void SetChickClips(AudioClip[] clips)` for the editor
  importer.
- `DrumPad.Hit` calls the new overload and uses `gain` as the source volume (times the zone volume scale when the
  clip is a stand-in, as today).

Editor (`DrumSampleImporter`):

- `AssetPostprocessor` for audio under `Assets/Drumset/Audio/Kit`: force mono, Vorbis quality 0.5, load type
  "Decompress On Load", preload on, no background load.
- Menu `Tools/Drumset/Fill Sound Bank From Samples` (also called by the scene builder after it creates the bank).
  It scans `Assets/Drumset/Audio/Kit/<PieceName>/` where `<PieceName>` is a `DrumPiece` name. File names are
  `<variant>_<layer>_<take>.ogg` with variant one of `normal, centre, edge, rim, open, chick` and layer and take
  starting at 1. Files that do not match are logged and skipped. It builds the `ClipGroup`s per variant and layer
  and calls `SetEntries`/`SetChickClips`. A piece with no files stays procedural.
- `tools/prepare-samples.sh` (committed): ffmpeg commands that turn a folder of WAVs into mono 44.1 kHz OGG with
  the names above. It documents the mapping from the source kit's file names; it is not run by Unity.
- `Assets/Drumset/Audio/Kit/CREDITS.txt`: kit name, author, licence (CC0 1.0), source URL.

Getting the kit (Task 2): research the CC0 packs (candidates: the trimmed Big Rusty and Swirly Drums packs on
audizer.com, derived from Karoryfer Samples' CC0 kits). Before downloading, state the exact file, URL and size and
get the student's yes. Inspect the pack, keep up to three strength layers and two takes per drum, map names, convert
with ffmpeg, check the committed total size. If the pack lacks a piece (for example an open hat), that piece stays
procedural and this is reported.

### 3. Play-along (Tasks 6 to 10)

Pure logic (all tests hand-computed):

- `enum PlayGrade { Miss, Ok, Good, Perfect }`.
- `PlayAlongWindows` (`PerfectMs = 45`, `GoodMs = 90`, `OkMs = 130`) with `PlayGrade Classify(float absMs)`:
  at or under Perfect is Perfect, at or under Good is Good, at or under Ok is Ok, otherwise Miss.
- `struct PlayTarget { float Beat; DrumPiece Piece; }` and
  `PlayAlongTargets.Build(DemoSong song, int loops, float countInBeats)`: loops clamped to 1..8 and a count-in of
  at least 0; for loop L and each event the target beat is
  `countInBeats + L * song.LengthBeats + event.Beat`; returned sorted by beat, then piece. Hand, strength, zone and
  hi-hat openness are ignored. Also `float TotalBeats(song, loops, countInBeats)`.
- `PlayAlongScorer(PlayTarget[] targets, PlayAlongWindows windows)`:
  - `HitResult OnHit(DrumPiece piece, double beat, float bpm)`: milliseconds offset of the hit from a target is
    `(beat - target.Beat) * 60000 / bpm` (positive means late). Candidates are unresolved targets of that piece with
    absolute offset at or under `OkMs`; the smallest absolute offset wins, ties go to the earlier target. No
    candidate gives `Matched = false` and `Extras++` with no other effect. A match resolves the target, sets the
    grade, increases the combo and adds points. `HitResult` has `Matched`, `Grade`, `OffsetMs`, `TargetIndex`.
  - `int Advance(double beat, float bpm)`: every unresolved target whose offset from `beat` is above `OkMs` is a
    Miss: resolved, `Misses++`, combo reset to 0. Returns how many were newly missed.
  - Points per match: Perfect 100, Good 70, Ok 40, multiplied by `1 + min(3, comboBeforeThisHit / 10)`.
  - Read-only: `Score`, `Combo`, `MaxCombo`, `Perfects`, `Goods`, `Oks`, `Misses`, `Extras`, `Total`, `Resolved`,
    `Finished` (all resolved), `Accuracy` = `(Perfects + 0.7 * Goods + 0.4 * Oks) / Total` (0 when `Total` is 0).
  - `int Upcoming(DrumPiece piece, double beat, float leadBeats, int[] output)`: indices (in beat order) of
    unresolved targets of the piece with `beat >= target.Beat - leadBeats`, filling at most `output.Length`.
    A target that is already missed or matched is never listed. Allocation free.
- `PlayAlongGrades.Letter(float accuracy)`: S at 0.95 or more, A at 0.85, B at 0.70, C at 0.50, otherwise D.
- `PlayAlongCue.Progress(double targetBeat, double beat, float leadBeats)`: `(beat - (targetBeat - leadBeats)) /
  leadBeats`, so 0 when the cue appears, 1 at the target; 0 for a non-positive lead. `RingScale(progress)`:
  linear from 2.2 at 0 to 1.0 at 1, clamped to that range.

Unity glue:

- `DrumsetSettings.PlayAlongRunning` (bool, raises `Changed`). Turning it on turns `DemoPlaying` off, and turning
  `DemoPlaying` on turns `PlayAlongRunning` off (the later request wins).
- `PlayAlong` (MonoBehaviour) follows `PlayAlongRunning`. On start: build targets for `settings.DemoSong` with 4
  loops and a 4 beat count-in, make a scorer, `metronome.Restart()` (beat 0 is the first click, so the song begins
  at beat 4), hide the summary. Each Update while running: `beat = metronome.BeatPhase`, `scorer.Advance(...)` with
  the beat minus the latency offset, refresh every pad's cue rings, update the HUD. It subscribes to the static
  `DrumPad.AnyHit` event; each hit calls `scorer.OnHit(pad.Piece, metronome.BeatPhase - latencyBeats, bpm)`, where
  `latencyBeats = latencyMs / 1000 * bpm / 60`. Hits during the count-in simply match nothing. The session ends
  when every target is resolved and 2 beats have passed, or at `TotalBeats + 2`: it shows the summary, sets
  `PlayAlongRunning` false and leaves the metronome as it is. It also stops, without a summary, if the metronome is
  turned off or another song is chosen. Serialized fields: `latencyMs = 0`, `loops = 4`, `countInBeats = 4`,
  `cueLeadBeats = 2`, the three window values.
- `PadCue` (MonoBehaviour per pad) owns three ring objects. `Refresh(int[] upcoming, count, targets, beat, lead)`
  shows a ring per upcoming target with scale from `PlayAlongCue.RingScale(Progress(...))` and hides unused rings.
- `PlayAlongHud` (world-space canvas with `Text`): a state line (Count-in 4, 3, 2, 1 / Playing / Finished), score,
  combo and multiplier, accuracy percent, and the last judgement with colour (Perfect, Good, Ok, Miss) and the
  offset ("12 ms late"). After the end it shows the summary: score, accuracy, the four counts, extras, max combo and
  the letter.
- Input: a Play along toggle row in the settings panel (the panel grows by one row) and the F9 key in `DebugKeys`.

Editor: `ExtrasBuilder.AddPlayAlong(kit, pads, metronome, settings)` adds the `PlayAlong` object with its HUD, a
`PadCue` with three flat translucent ring meshes (`MeshFactory.Ring`) per pad, coloured per piece and hidden by
default, placed just above each pad's strike point facing up (for the kick, on the front of its head, facing the
player). `DrumsetSceneBuilder.Build` calls it after the demo and panel are added.

### 4. Docs

`docs/SETUP.md` section 5e: where the samples come from, how to refill the bank, how to run a play-along, the
tuning fields (windows, latency, loops, lead), the keys, and a checklist (label hidden behind the controller;
real samples with soft and hard hits sounding different and no repeated-sample feel; play-along count-in, rings,
scoring, summary; no change with play-along off).

## Decisions made on the student's behalf (to check)

- Head label uses uGUI `Text` on a tiny canvas, not a custom shader (see Approaches).
- Samples are committed to the repo, kept small, as mono OGG.
- Judging ignores hand, zone and strength; extra hits are free; windows 45, 90, 130 ms.
- A session is a one-bar count-in plus four passes of the chosen song at the current tempo.
- Latency is one tunable number, default 0.
- Play-along and the demo exclude each other; the most recent request wins.

## Left to the builder

- Exact HUD layout, colours, ring sizes and the HUD position, as long as it is readable from the seat and does not
  overlap the settings panel.
- The mapping of the downloaded kit's file names to drum pieces and strength layers.

## Known risks (cannot be checked here)

- Which pieces the chosen CC0 pack actually covers (open hat, rim hit, ride, toms), and how it sounds.
- `BeatPhase` advances per frame, so a hit's beat has up to one frame of error (about 11 to 16 ms at 60 to 90 fps),
  plus unmeasured audio output latency. The 45 ms Perfect window absorbs most of it; `latencyMs` is the knob.
- The label canvas depth sorting against the head disc and sticks, and text size from the player's seat.
- Ring visibility against the kit's colours, and the kick ring position.

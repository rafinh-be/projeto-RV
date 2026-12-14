# v5: Head Label, Real Samples, Play-along Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (inline execution is this project's default). Steps use checkbox (`- [ ]`) syntax.

**Goal:** Head text hidden behind controllers and sticks, recorded CC0 drum samples with strength layers and round-robin, and a timed-note play-along with scoring.

**Architecture:** Pure C# logic with Edit Mode tests (sample layer choice, sample file names, targets, scorer, cues), thin MonoBehaviours (`PlayAlong`, `PadCue`, `PlayAlongHud`) around it, `DrumSoundBank`/`DrumPad` extended for layers, and editor code (importer, builders). Play-along follows `Metronome.BeatPhase` like the demo and listens to the static `DrumPad.AnyHit` event.

**Tech Stack:** Unity 6 LTS, uGUI (`Text`), Input System, ffmpeg (outside Unity, for converting samples).

**Spec:** `docs/superpowers/specs/2026-12-13-v5-samples-playalong-design.md`

## Working mode

Unity cannot run here. Each task writes tests with the code and commits; hand-check every assertion against the implementation before committing (Python or node may be used to check arithmetic). The author runs the Edit Mode tests at **CHECKPOINT A5** (after Task 7) and the scene at **CHECKPOINT B5** (end). Then one fresh whole-branch review and one fix pass. Execution starts by creating branch `feat/samples-playalong-v5` from the tip of `feat/phone-controllers-v4`.

## Global Constraints

- Unity 6 LTS APIs only. Namespace `Drumset` (editor code `Drumset.EditorTools`). Runtime code in `Assets/Drumset/Scripts/Runtime`, tests in `Assets/Drumset/Tests/EditMode`, editor code in `Assets/Drumset/Editor`.
- Do not change the `DrumPiece` enum. Keep the existing 4-argument `DrumSoundBank.Get`, `ProceduralDrums` and `DemoPatterns` signatures.
- No per-frame allocations in `PlayAlong.Update`, `PadCue.Refresh` or `PlayAlongScorer` (the HUD text is rebuilt only when its content changes, at most 10 times a second).
- With no samples in the project and play-along off, behaviour is exactly as in v4.
- Samples are mono OGG, total committed size under 15 MB; the downloaded archive and source WAVs stay outside the repo. Nothing is downloaded without the author's yes (see Task 5).
- Commits: Angular conventional format, body of 20+ characters, no AI trailer, do not push. Docs under `docs/superpowers/` stay git-ignored. One commit per task.

## Rulings made while planning

- The play-along HUD and cue rings are built by the editor builder, so their exact placement is a builder call (the spec leaves it open).
- `SettingsPanel.Configure` gains a `Toggle` parameter in Task 9 together with its only caller (`ExtrasBuilder.AddSettingsPanel`), so every commit compiles.
- An empty `ClipGroup` falls back to the nearest non-empty layer (spec silent).

## Review Focus

1. Strength NaN, negative or above 1, zero or one layer, an empty layer group: valid clip and gain, no exception. Pinned in Tasks 2 and 3.
2. Round-robin never plays the same take twice in a row when two or more exist. Pinned in Tasks 2 and 3.
3. Bad sample file names and missing folders are skipped without exception; with no samples the generated sounds play. Pinned in Task 4.
4. Scoring: hits outside the window, double hits on one target, the wrong drum, hits during the count-in, tempo other than 60, an empty song, zero targets. Pinned in Tasks 6 and 7.
5. Session lifecycle: metronome turned off, song changed, demo started mid-session, a scene without a metronome stops or ignores play-along cleanly, no NaN or exception. Checked by reading in Task 8.

---

### Task 1: Head label that respects depth

**Files:** Modify `Editor/KitDetailBuilder.cs`

**Interfaces:**
- Consumes: the existing `AddHeadText(Transform container, string label, float y, float faceSign)` call site.
- Produces: same signature, now builds a world-space canvas. No other file changes.

- [ ] **Step 1:** Replace the body of `AddHeadText`. Create a `GameObject "Head Text"` under `container` with a `Canvas` (`renderMode = WorldSpace`), `RectTransform` size `(200, 60)`, local scale `0.001`, local position `(0, y, 0)` and local rotation `Quaternion.Euler(90f * faceSign, 0f, 0f)` as before. Add a child `Text` (`UnityEngine.UI`): font `Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")` (fall back to `Font.CreateDynamicFontFromOSFont("Arial", 16)`), `fontSize = 40`, `alignment = TextAnchor.MiddleCenter`, colour `(0.25, 0.25, 0.28)`, `raycastTarget = false`, `horizontalOverflow = Overflow`, `verticalOverflow = Overflow`, stretched to fill the canvas. No `GraphicRaycaster`, no `CanvasScaler`. Add `using UnityEngine.UI;` if missing.
- [ ] **Step 2: Hand-check** that the rotation and position values equal the removed `TextMesh` code, that no reference to `TextMesh` or `font.material` remains in the file, and that the `Canvas` has no `worldCamera` requirement for rendering.
- [ ] **Step 3: Commit** `fix(kit): draw head labels on a world-space canvas so objects hide them`.

### Task 2: Sample layer maths

**Files:** Create `Scripts/Runtime/SampleLayers.cs`; Test `Tests/EditMode/SampleLayersTests.cs`

**Interfaces:**
- Produces: `static class SampleLayers { int Layer(float strength, int layerCount); float Gain(float strength, int layerCount); int NextRoundRobin(int count, int last, float random01); }` with the rules in the spec section 2.

- [ ] **Step 1: Tests.**
  - `Layer` with count 3: `0f` gives 0, `0.33f` gives 0, `0.34f` gives 1, `0.66f` gives 1, `0.67f` gives 2, `1f` gives 2, `-1f` gives 0, `2f` gives 2, `float.NaN` gives 0. Count 0 and count 1 give 0 for 0.9f.
  - `Gain` count 1 and count 0: `0.5f` gives 0.5, `float.NaN` gives 0, `2f` gives 1. Count 3: `0f` gives 0.6, `0.25f` gives 0.9, `0.5f` gives 0.8, `1f` gives 1.0, `float.NaN` gives 0.6 (tolerance 1e-5).
  - `NextRoundRobin`: count 0 and 1 give 0. Count 3, last 1: random 0.0 gives 0, 0.5 gives 2, 0.99 gives 2, 1.0 gives 2. Count 3, last -1, random 0.5 gives 1. Count 3, last 5 (out of range), random 0.99 gives 2. Count 2: last 0 gives 1 for any random in 0..1, last 1 gives 0. For counts 2 to 6, every `last` in range and random from 0 to 1 in steps of 0.05: result is in `0..count-1` and not equal to `last`.
- [ ] **Step 2: Implement `SampleLayers`.**
- [ ] **Step 3: Hand-check** the 0.34 and 0.67 thresholds (0.34*3 = 1.02, 0.67*3 = 2.01) and the `p` values (0.25*3 = 0.75 gives layer 0, p 0.75, gain 0.9).
- [ ] **Step 4: Commit** `feat(samples): choose a strength layer and a round-robin take`.

### Task 3: Layered clips in the sound bank

**Files:** Modify `Scripts/Runtime/DrumSoundBank.cs`, `Scripts/Runtime/DrumPad.cs`; Test `Tests/EditMode/DrumSoundBankTests.cs`

**Interfaces:**
- Consumes: `SampleLayers` (Task 2).
- Produces:
  - `[Serializable] public class ClipGroup { public AudioClip[] clips; }` (nested in `DrumSoundBank`).
  - `Entry` gains `ClipGroup[] layers, openLayers, centreLayers, edgeLayers, rimLayers`.
  - `AudioClip Get(DrumPiece piece, bool hiHatOpen, HitZone zone, float strength, out bool zoneSpecific, out float gain)`. The existing 4-argument `Get` stays and calls it with strength 1.
  - `void SetEntries(Entry[] newEntries)` and `void SetChickClips(AudioClip[] clips)`.
- Order of preference inside an entry, as today with layers added: hat open (open layers, then open flat), zone layers, zone flat, normal layers, normal flat, generated. `zoneSpecific` as today (true for zone variants, `zone == Normal` for the normal variants). `gain` is `SampleLayers.Gain` for a layered variant and `Clamp01(strength)` (NaN is 0) for flat and generated clips. A chosen empty or all-null group falls back to the nearest non-empty layer. The bank remembers the last take index per piece, variant and layer and uses `NextRoundRobin` with `UnityEngine.Random.value`.
- `DrumPad.Hit(float strength, HitZone zone)` calls the new overload with `volume` as strength and uses `float sourceVolume = zoneSpecific ? gain : Mathf.Clamp01(gain * HitZones.VolumeScale(zone));`.

- [ ] **Step 1: Tests** (`DrumSoundBankTests`, create the bank with `new GameObject().AddComponent<DrumSoundBank>()`, destroy with `DestroyImmediate` in `[TearDown]`, clips from `AudioClip.Create("a", 100, 1, 44100, false)`).
  - Snare entry with 3 layers, one clip each (a, b, c): `Get(Snare, false, Normal, 0.1f)` returns a with gain 0.72, `0.5f` returns b with gain 0.8, `1f` returns c with gain 1.0, `zoneSpecific` true.
  - Snare `rimLayers` with one group (clip r): `Get(Snare, false, Rim, 0.5f)` returns r, `zoneSpecific` true, gain 0.5.
  - Entry with flat `clips = {x}` only: `Get(Snare, false, Normal, 0.4f)` returns x with gain 0.4; zone Edge returns x with `zoneSpecific` false.
  - No entries: returns a non-null clip, gain equal to strength.
  - Strength NaN: layered snare returns clip a with gain 0.6; strength 7 returns c.
  - An empty middle group (layer 1 has no clips): strength 0.5 returns a clip from layer 0 or 2, not null.
  - Group with 3 takes: 30 calls in a row never return the same clip twice consecutively.
  - The 4-argument `Get` still returns the flat clip x for the flat entry.
- [ ] **Step 2: Implement** the bank changes and the `DrumPad` call.
- [ ] **Step 3: Hand-check** the gains (0.1 gives p 0.3 so 0.72; 0.5 gives layer 1, p 0.5 so 0.8) and that every `Get` caller still compiles (grep `\.Get(`).
- [ ] **Step 4: Commit** `feat(samples): pick sample layers and takes in the sound bank`.

### Task 4: Sample file names and the importer

**Files:** Create `Scripts/Runtime/SampleFileName.cs`, `Editor/DrumSampleImporter.cs`, `tools/prepare-samples.sh` (repo root); Modify `Editor/DrumsetSceneBuilder.cs`; Test `Tests/EditMode/SampleFileNameTests.cs`

**Interfaces:**
- Consumes: `DrumSoundBank.SetEntries`, `SetChickClips`, `ClipGroup`, `Entry` (Task 3).
- Produces:
  - `enum SampleVariant { Normal, Centre, Edge, Rim, Open, Chick }` and `static class SampleFileName { bool TryParse(string fileName, out SampleVariant variant, out int layer, out int take); }`. The name is `<variant>_<layer>_<take>` with any extension; variant is case-insensitive and one of `normal, centre, edge, rim, open, chick`; layer and take are integers of 1 or more. Anything else is false.
  - `static class DrumSampleImporter { const string KitFolder = "Assets/Drumset/Audio/Kit"; void Fill(DrumSoundBank bank); [MenuItem("Tools/Drumset/Fill Sound Bank From Samples")] static void FillSceneBank(); }` plus a nested `AssetPostprocessor` that, for audio under `KitFolder`, sets force-to-mono, Vorbis compression quality 0.5, load type `DecompressOnLoad`, preload audio data on, no background load.
  - `Fill`: for each `DrumPiece` name that has a folder `KitFolder/<PieceName>`, load its `AudioClip` assets, parse each file name (log and skip failures), group by variant and layer (clips in take order), build one `Entry` per piece with layers arrays ordered by layer number (missing layer numbers are skipped, not left null), and `chick` clips go to `SetChickClips`. Does nothing, and logs nothing, when `KitFolder` does not exist.

- [ ] **Step 1: Tests** (`SampleFileNameTests`): `normal_1_1.ogg` gives Normal, 1, 1; `Rim_2_3.OGG` gives Rim, 2, 3; `open_1_2` (no extension) gives Open, 1, 2; `chick_1_1.wav` gives Chick; `centre_3_1.ogg` and `edge_1_1.ogg` parse. False for: `foo_1_1.ogg`, `normal_0_1.ogg`, `normal_1_0.ogg`, `normal_a_1.ogg`, `normal_1.ogg`, `normal_1_1_1.ogg`, `` (empty), `null`, `normal__1.ogg`.
- [ ] **Step 2: Implement** `SampleFileName`, the importer and postprocessor, and in `DrumsetSceneBuilder.Build` call `DrumSampleImporter.Fill(bank)` right after the bank is created.
- [ ] **Step 3: `tools/prepare-samples.sh`:** a commented bash script with a function that converts one WAV to `<dest>/<Piece>/<variant>_<layer>_<take>.ogg` using `ffmpeg -i in.wav -ac 1 -ar 44100 -c:a libvorbis -q:a 4 out.ogg`; the kit-specific lines are filled in during Task 5.
- [ ] **Step 4: Hand-check** every parse case above against the implementation.
- [ ] **Step 5: Commit** `feat(samples): add the sample importer and file name convention`.

### Task 5: Get and commit the CC0 kit

**Files:** Create `Assets/Drumset/Audio/Kit/<Piece>/*.ogg`, `Assets/Drumset/Audio/Kit/CREDITS.txt`; Modify `tools/prepare-samples.sh`

- [ ] **Step 1: Research and ASK.** Look at the candidate CC0 packs (the trimmed Big Rusty and Swirly Drums packs at audizer.com, derived from Karoryfer Samples' CC0 kits; check the page states CC0). **Stop and ask the author** for a yes to download one pack, naming the exact file, URL and size. Do not download before the yes. If the author declines or the pack is unsuitable, skip this task, ledger that, and finish the rest.
- [ ] **Step 2:** Download into a directory outside the repo (for example `~/Downloads/drumset-kit/`), unzip, list the files, and map them to the eight pieces, the variants and the strength layers (at most 3 layers and 2 takes per variant; the closed hat is `normal`, the open hat `open`, the pedal sound `chick`). Pieces the pack lacks stay procedural; note which.
- [ ] **Step 3:** Fill the mapping into `tools/prepare-samples.sh` and run it (needs `ffmpeg`, already installed). Write `CREDITS.txt` with the kit name, author, CC0 1.0 and the source URL.
- [ ] **Step 4: Check** the committed size (`du -sh Assets/Drumset/Audio`), under 15 MB; if not, drop takes or layers. Check every output file name with `SampleFileName`'s rules (a quick shell or Python check).
- [ ] **Step 5: Commit** `feat(samples): add a trimmed CC0 drum kit`.

### Task 6: Play-along building blocks

**Files:** Create `Scripts/Runtime/PlayAlongBasics.cs` (holds `PlayGrade`, `PlayAlongWindows`, `PlayTarget`, `PlayAlongTargets`, `PlayAlongGrades`, `PlayAlongCue`); Test `Tests/EditMode/PlayAlongBasicsTests.cs`

**Interfaces:**
- Consumes: `DemoSong`, `DemoEvent` (existing), `DrumPiece`.
- Produces:
  - `enum PlayGrade { Miss, Ok, Good, Perfect }`.
  - `struct PlayAlongWindows { float PerfectMs, GoodMs, OkMs; static PlayAlongWindows Default (45, 90, 130); PlayGrade Classify(float absMs); }` (NaN is Miss).
  - `struct PlayTarget { float Beat; DrumPiece Piece; }`.
  - `static class PlayAlongTargets { PlayTarget[] Build(DemoSong song, int loops, float countInBeats); float TotalBeats(DemoSong song, int loops, float countInBeats); }` per the spec (loops clamped 1..8, negative count-in is 0, null song gives an empty array and 0, sorted by beat then `DrumPiece` order).
  - `static class PlayAlongGrades { string Letter(float accuracy); }` returning `"S"`, `"A"`, `"B"`, `"C"`, `"D"` (thresholds 0.95, 0.85, 0.70, 0.50; NaN is `"D"`).
  - `static class PlayAlongCue { double Progress(double targetBeat, double beat, float leadBeats); float RingScale(double progress); }`.

- [ ] **Step 1: Tests.** `Classify`: 0 and 45 give Perfect, 45.1 and 90 give Good, 90.1 and 130 give Ok, 130.1 and NaN give Miss. `Build` with a 4-beat song `{(0, Kick), (1, Snare), (0.5, HiHat)}`, 2 loops, count-in 4: six targets at beats 4 Kick, 4.5 HiHat, 5 Snare, 8 Kick, 8.5 HiHat, 9 Snare. A tie (Kick and Snare both at beat 0, 1 loop, count-in 0) lists Snare before Kick. Loops 0 gives one pass, 99 gives eight, null song gives empty. `TotalBeats(4-beat song, 2, 4)` is 12. `Letter`: 1.0 S, 0.95 S, 0.949 A, 0.85 A, 0.70 B, 0.50 C, 0.49 D, NaN D. `Progress(10, 8, 2)` is 0, `(10, 9, 2)` 0.5, `(10, 10, 2)` 1, `(10, 7, 2)` -0.5, lead 0 gives 0. `RingScale`: 0 gives 2.2, 0.5 gives 1.6, 1 gives 1.0, -1 gives 2.2, 2 gives 1.0.
- [ ] **Step 2: Implement.**
- [ ] **Step 3: Hand-check** the ordering and the 12-beat total.
- [ ] **Step 4: Commit** `feat(playalong): add targets, timing windows, grades and cue maths`.

### Task 7: The play-along scorer

**Files:** Create `Scripts/Runtime/PlayAlongScorer.cs`; Test `Tests/EditMode/PlayAlongScorerTests.cs`

**Interfaces:**
- Consumes: `PlayTarget`, `PlayAlongWindows`, `PlayGrade` (Task 6).
- Produces: `struct HitResult { bool Matched; PlayGrade Grade; float OffsetMs; int TargetIndex; }` and `class PlayAlongScorer { PlayAlongScorer(PlayTarget[] targets, PlayAlongWindows windows); PlayTarget[] Targets; HitResult OnHit(DrumPiece piece, double beat, float bpm); int Advance(double beat, float bpm); int Upcoming(DrumPiece piece, double beat, float leadBeats, int[] output); bool IsResolved(int index); }` with read-only `Score, Combo, MaxCombo, Perfects, Goods, Oks, Misses, Extras, Total, Resolved, Finished, Accuracy`, all per the spec section 3. A null target array behaves as empty; a non-positive or NaN `bpm` makes `OnHit` unmatched and `Advance` return 0.

- [ ] **Step 1: Tests** (`bpm = 60` so one beat is 1000 ms; targets `{(4, Snare), (5, Snare), (6, Kick)}` unless stated):
  - `OnHit(Snare, 4.02, 60)`: matched, target 0, Perfect, `OffsetMs` about 20, Score 100, Combo 1.
  - `OnHit(Snare, 4.95, 60)`: matched target 1 (offset -50 ms is nearer than +950), Good, Score 70.
  - `OnHit(Kick, 4.0, 60)`: not matched, `Extras` 1, Score 0, Combo 0.
  - `OnHit(Snare, 4.12, 60)` is Ok (+120 ms) and `OnHit(Snare, 4.14, 60)` is not matched (+140 ms, and target 1 is 860 ms away).
  - Nearest wins: targets `{(4, Snare), (4.1, Snare)}`, hit at 4.06 matches target 1 (-40 ms, Perfect); a second hit at 4.06 then matches target 0 (+60 ms, Good).
  - One target, two hits at its time: first matches, second is not matched.
  - `Advance`: one target at 4, `Advance(4.1, 60)` returns 0; `Advance(4.14, 60)` returns 1, `Misses` 1, `Resolved` 1, `Finished` true; a repeated `Advance` returns 0.
  - A miss resets the combo: two on-time hits then an `Advance` that misses a third target gives Combo 0, MaxCombo 2.
  - Points and multiplier: 35 Snare targets at beats 0 to 34, each hit exactly on time: Score 8000 (hits 1 to 10 at 100, 11 to 20 at 200, 21 to 30 at 300, 31 to 35 at 400), Combo 35, MaxCombo 35.
  - Accuracy: four Snare targets at 0, 10, 20, 30; hits at 0.0 (Perfect), 10.06 (Good), 20.12 (Ok) and `Advance(31, 60)` misses the last: Accuracy is `(1 + 0.7 + 0.4) / 4 = 0.525` (tolerance 1e-5), counts 1/1/1/1.
  - `Upcoming` with targets `{(4, Snare), (5, Snare), (5, Kick), (8, Snare)}`, lead 2, beat 3.5: Snare gives indices `{0, 1}`, Kick gives `{2}`; after a hit resolves target 0, Snare gives `{1}`; with an output array of length 1, Snare gives only the first index and the return is 1.
  - Empty and null target arrays: `Total` 0, `Accuracy` 0, `Finished` true, `OnHit` unmatched, `Advance` 0, `Upcoming` 0.
  - `bpm` 0 and NaN: `OnHit` unmatched, `Advance` 0.
- [ ] **Step 2: Implement.** Keep an index of the first unresolved target so `Advance` and `OnHit` do not rescan resolved targets; no allocations after construction.
- [ ] **Step 3: Hand-check** the 8000 total and the 0.525 accuracy with a short Python loop.
- [ ] **Step 4: Commit** `feat(playalong): score hits against targets with combo and accuracy`.

**CHECKPOINT A5 (author):** copy `Assets/Drumset` into the Unity project, Window > General > Test Runner > EditMode > Run All. Report compile errors and failures before continuing.

### Task 8: Play-along controller, cues and HUD

**Files:** Create `Scripts/Runtime/PlayAlong.cs`, `Scripts/Runtime/PadCue.cs`, `Scripts/Runtime/PlayAlongHud.cs`; Modify `Scripts/Runtime/DrumsetSettings.cs`, `Scripts/Runtime/DebugKeys.cs`

**Interfaces:**
- Consumes: Tasks 6 and 7, `Metronome.BeatPhase/Running/Restart()`, `DrumPad.AnyHit`, `DrumPad.Piece`, `DrumsetSettings` (`DemoSong`, `MetronomeBpm`, `MetronomeRunning`, `DemoPlaying`, `Changed`), `DemoPatterns.Songs`.
- Produces:
  - `DrumsetSettings.PlayAlongRunning` (bool, raises `Changed`). Setting it true sets `DemoPlaying` false, and setting `DemoPlaying` true sets `PlayAlongRunning` false (guard against recursion).
  - `PadCue`: `void Configure(Transform[] rings)`, `void Refresh(PlayTarget[] targets, int[] upcoming, int count, double beat, float leadBeats)` (activates one ring per upcoming index with local scale `PlayAlongCue.RingScale(Progress)` times the ring's base scale, hides the rest), `void Hide()`.
  - `PlayAlongHud`: `void Configure(Text text)`, `void Show(string content)` (sets the text only when it differs).
  - `PlayAlong`: `void Configure(DrumPad[] pads, PadCue[] cues, PlayAlongHud hud, Metronome metronome, DrumsetSettings settings)` (`cues` indexed by `DrumPiece`, entries may be null). Serialized fields `float latencyMs = 0`, `int loops = 4`, `float countInBeats = 4`, `float cueLeadBeats = 2`, `float perfectMs = 45`, `float goodMs = 90`, `float okMs = 130`.
- `DebugKeys`: F9 toggles `settings.PlayAlongRunning`; the help line in the overlay mentions F9.

- [ ] **Step 1: `DrumsetSettings`** property and mutual exclusion.
- [ ] **Step 2: `PlayAlong`.**
  - Follows `PlayAlongRunning` in `Update`. Start: if `metronome == null` set `PlayAlongRunning` false and return. Build targets for `settings.DemoSong` (`DemoPatterns.Songs`, index already clamped by the settings) with `loops` and `countInBeats`, create a scorer with the window fields, `metronome.Restart()`, remember the song index, clear the summary.
  - While running: `beat = metronome.BeatPhase`, `bpm = BpmMath.Clamp(settings.MetronomeBpm)`, `latencyBeats = latencyMs / 1000.0 * bpm / 60.0`; `scorer.Advance(beat - latencyBeats, bpm)` (a miss updates the HUD judgement); for each pad's cue, `scorer.Upcoming(piece, beat, cueLeadBeats, _upcoming)` then `cue.Refresh(...)` (a preallocated `int[3]`); update the HUD at most every 0.1 s.
  - `OnEnable`/`OnDisable` subscribe and unsubscribe `DrumPad.AnyHit`; the handler ignores hits when not running and calls `scorer.OnHit(pad.Piece, metronome.BeatPhase - latencyBeats, bpm)` then records the judgement.
  - Stops without a summary when the metronome stops, when `settings.DemoSong` differs from the remembered index, or when `PlayAlongRunning` is turned off; hides all cues. Finishes when `scorer.Finished` and `beat > lastTargetBeat + 2`, or `beat > TotalBeats + 2`: shows the summary (score, accuracy percent, the four counts, extras, max combo, letter) and sets `PlayAlongRunning` false.
  - HUD text: a state line (`Count-in N` for beats below `countInBeats`, then `Playing`), score, `combo xMULT`, accuracy percent, and the last judgement (`Perfect`, `Good`, `Ok`, `Miss` with colour tags, plus `12 ms early/late`).
- [ ] **Step 3: `PadCue` and `PlayAlongHud`.**
- [ ] **Step 4: Hand-check** every exit path (metronome off, song change, demo started, `PlayAlongRunning` false, scene destroyed) hides the cues and unsubscribes, and that no `new` or string building happens per frame outside the throttled HUD update.
- [ ] **Step 5: Commit** `feat(playalong): run timed play-along sessions with cue rings and a score panel`.

### Task 9: Build it into the scene

**Files:** Modify `Scripts/Runtime/SettingsPanel.cs`, `Editor/ExtrasBuilder.cs`, `Editor/DrumsetSceneBuilder.cs`

**Interfaces:**
- Consumes: Task 8 types, `MeshFactory.Ring`, `DrumsetSceneBuilder.MaterialFor`, `ExtrasBuilder.AddToggleRow`.
- Produces: `SettingsPanel.Configure(..., Toggle newPlayAlong)` (a new last parameter; the toggle follows `settings.PlayAlongRunning` both ways, like the demo toggle); `ExtrasBuilder.AddPlayAlong(Transform kit, DrumPad[] pads, Metronome metronome, DrumsetSettings settings)`.

- [ ] **Step 1: `SettingsPanel`:** add the field, the `Configure` parameter, listener and `Refresh` handling mirroring `demo`.
- [ ] **Step 2: `ExtrasBuilder.AddSettingsPanel`:** add a "Play along" toggle row after the Demo row, grow the panel height by one row, pass the toggle to `Configure`.
- [ ] **Step 3: `ExtrasBuilder.AddPlayAlong`:** create a `Play Along` object under `kit` with `PlayAlong`; one `PadCue` per pad with three flat ring objects (`MeshFactory.Ring`, outer radius about 40 percent of the pad diameter, inner about 85 percent of that) just above the pad's strike point facing up (for the kick, in front of its head facing the player), a colour per piece, scale 1 (the cue multiplies it), inactive; and a world-space `Canvas` with the HUD `Text` placed where the player sees it from the seat without covering the settings panel. Call it from `DrumsetSceneBuilder.Build` after `AddDemo` and before `AddSettingsPanel` is fine as long as the settings panel call passes the toggle.
- [ ] **Step 4: Hand-check** that the only caller of `SettingsPanel.Configure` is updated, that every ring and the HUD are children of `kit`, and that the scene builder still refuses a second build.
- [ ] **Step 5: Commit** `feat(playalong): add the cue rings, score panel and settings toggle to the scene`.

### Task 10: Setup guide

**Files:** Modify `docs/SETUP.md`

- [ ] **Step 1:** New section **5e. v5: labels, real samples, play-along** (rebuild note first). Where the samples came from (from `CREDITS.txt`) and how to refill the bank (`Tools > Drumset > Fill Sound Bank From Samples`), how to run a play-along (Play along toggle or F9; count-in; the song is the selected Song; tempo from the BPM slider), the tuning fields on `PlayAlong` (windows, `Latency Ms`, loops, count-in, cue lead) and `DrumSoundBank` entries, the new key F9 (also add it to the debug keys table), and a checklist: label hidden behind the controller and sticks; soft and hard hits sound different and repeated hits are not identical; every drum still sounds if a sample is missing; rings close in on the right drums and the kick; hits score with early or late readout; misses break the combo; the summary and letter show at the end; the demo and play-along exclude each other; nothing changes with play-along off. List what could not be checked without Unity: label depth sorting and text size, the kit's actual drum coverage and loudness balance, ring placement and visibility, and timing accuracy against audio latency.
- [ ] **Step 2: Commit** `docs(setup): describe real samples, head labels and play-along`.

**CHECKPOINT B5 (author):** copy `Assets/Drumset` (including `Audio/Kit`) and `docs/SETUP.md`, rebuild the scene (fresh scene or delete the old kit, rig, simulator and `Phone Controllers`; delete `Assets/Drumset/Materials`, `Meshes`, `Textures` if materials look wrong), press Play and work through section 5e.

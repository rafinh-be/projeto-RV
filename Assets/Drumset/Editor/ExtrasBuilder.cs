using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace Drumset.EditorTools
{
    /// <summary>
    /// Builds the v2 additions of the scene: settings and reverb, stick trails, the hi-hat pedal, the
    /// metronome, the demo's ghost sticks and the world-space settings panel. Called by DrumsetSceneBuilder.
    /// </summary>
    internal static class ExtrasBuilder
    {
        private static readonly Color Wood = new Color(0.45f, 0.3f, 0.18f);
        private static readonly Color DarkWood = new Color(0.25f, 0.16f, 0.1f);
        private static readonly Color Metal = new Color(0.35f, 0.35f, 0.4f);

        // ---------------------------------------------------------------- settings and reverb

        public static DrumsetSettings AddSettings(GameObject root)
        {
            var settings = root.AddComponent<DrumsetSettings>();

            // One reverb zone around the kit. Each drum's sounds get their share through reverbZoneMix.
            var zone = root.AddComponent<AudioReverbZone>();
            zone.minDistance = 10f;
            zone.maxDistance = 12f;
            zone.reverbPreset = AudioReverbPreset.Room;
            return settings;
        }

        // ---------------------------------------------------------------- trails

        public static void AddTrail(GameObject stickRoot, Transform tip)
        {
            var go = new GameObject("Trail");
            go.transform.SetParent(tip, false);

            var trail = go.AddComponent<TrailRenderer>();
            trail.time = 0.25f;
            trail.minVertexDistance = 0.01f;
            trail.startWidth = 0.02f;
            trail.endWidth = 0f;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.sharedMaterial = TransparentMaterialFor("Trail", Color.white);

            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.85f, 0.4f), 0f),
                    new GradientColorKey(new Color(1f, 0.4f, 0.2f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.8f, 0f),
                    new GradientAlphaKey(0f, 1f)
                });
            trail.colorGradient = gradient;
            trail.emitting = false;

            stickRoot.AddComponent<StickTrail>().Configure(trail, tip);
        }

        // ---------------------------------------------------------------- hi-hat pedal

        public static void AddHiHatPedal(Transform kit, DrumPad hiHat)
        {
            Material metal = DrumsetSceneBuilder.MaterialFor("Metal", Metal);
            Material dark = DrumsetSceneBuilder.MaterialFor("DarkWood", DarkWood);

            var root = new GameObject("Hi-Hat Pedal");
            root.transform.SetParent(kit, false);
            root.transform.localPosition = new Vector3(-0.38f, 0f, 0.12f);

            Prim(PrimitiveType.Cube, "Base", root.transform, new Vector3(0f, 0.01f, 0.13f), new Vector3(0.14f, 0.02f, 0.28f), metal, true);

            // The board pivots at its heel and tilts its front down when the pedal is held.
            var pivot = new GameObject("Pedal Pivot").transform;
            pivot.SetParent(root.transform, false);
            pivot.localPosition = new Vector3(0f, 0.03f, 0f);
            Prim(PrimitiveType.Cube, "Board", pivot, new Vector3(0f, 0f, 0.13f), new Vector3(0.12f, 0.015f, 0.26f), dark, true);

            // The stand under the hi-hat cymbal.
            Prim(PrimitiveType.Cylinder, "Hi-Hat Stand", kit, new Vector3(-0.5f, 0.465f, 0.4f), new Vector3(0.02f, 0.465f, 0.02f), metal, false);

            kit.gameObject.AddComponent<HiHatPedalVisual>().Configure(hiHat, pivot, hiHat.transform);
        }

        // ---------------------------------------------------------------- kick pedal, throne and rug

        public static void AddKickPedal(Transform kit, DrumPad kick)
        {
            Material metal = DrumsetSceneBuilder.MaterialFor("Metal", Metal);
            Material dark = DrumsetSceneBuilder.MaterialFor("DarkWood", DarkWood);

            // On the player's side of the kick (its batter head faces the player, at z about 0.55).
            var root = new GameObject("Kick Pedal");
            root.transform.SetParent(kit, false);
            root.transform.localPosition = new Vector3(0.1f, 0f, 0f);

            Prim(PrimitiveType.Cube, "Base", root.transform, new Vector3(0f, 0.01f, 0.25f), new Vector3(0.12f, 0.02f, 0.4f), metal, false);

            // The board pivots at its heel; its toe dips when the kick is struck.
            var boardPivot = new GameObject("Board Pivot").transform;
            boardPivot.SetParent(root.transform, false);
            boardPivot.localPosition = new Vector3(0f, 0.03f, 0.08f);
            Prim(PrimitiveType.Cube, "Board", boardPivot, new Vector3(0f, 0f, 0.14f), new Vector3(0.1f, 0.015f, 0.28f), dark, false);

            // The beater arm hinges just short of the head, leaning back at rest. At the end of its
            // downstroke the ball touches the head's centre.
            Prim(PrimitiveType.Cube, "Beater Post", root.transform, new Vector3(0f, 0.025f, 0.47f), new Vector3(0.05f, 0.05f, 0.05f), metal, false);
            var beaterPivot = new GameObject("Beater Pivot").transform;
            beaterPivot.SetParent(root.transform, false);
            beaterPivot.localPosition = new Vector3(0f, 0.05f, 0.47f);
            beaterPivot.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            Prim(PrimitiveType.Cylinder, "Beater Arm", beaterPivot, new Vector3(0f, 0.125f, 0f), new Vector3(0.012f, 0.125f, 0.012f), metal, false);
            Prim(PrimitiveType.Sphere, "Beater Ball", beaterPivot, new Vector3(0f, 0.26f, 0f), new Vector3(0.04f, 0.04f, 0.04f), dark, false);

            // Two angled spurs on the front of the kick.
            foreach (float side in new[] { -1f, 1f })
            {
                GameObject spur = Prim(
                    PrimitiveType.Cylinder, "Kick Spur", kit, new Vector3(side * 0.22f, 0.1f, 0.93f),
                    new Vector3(0.015f, 0.12f, 0.015f), metal, false);
                spur.transform.localRotation = Quaternion.Euler(0f, 0f, -side * 20f);
            }

            kit.gameObject.AddComponent<KickPedalVisual>().Configure(kick, beaterPivot, boardPivot);
        }

        /// <summary>A round stool behind the stick table. It has no collider: the simulated player may stand in it.</summary>
        public static void AddThrone(Transform kit)
        {
            Material black = DrumsetSceneBuilder.MaterialFor("Black", new Color(0.08f, 0.08f, 0.09f));
            Material metal = DrumsetSceneBuilder.MaterialFor("Metal", Metal);

            var root = new GameObject("Throne").transform;
            root.SetParent(kit, false);
            root.localPosition = new Vector3(0f, 0f, -0.3f);

            Prim(PrimitiveType.Cylinder, "Seat", root, new Vector3(0f, 0.46f, 0f), new Vector3(0.36f, 0.03f, 0.36f), black, false);
            Prim(PrimitiveType.Cylinder, "Post", root, new Vector3(0f, 0.22f, 0f), new Vector3(0.05f, 0.2f, 0.05f), metal, false);

            // Three legs from the foot of the post out to the floor.
            Vector3 top = new Vector3(0f, 0.06f, 0f);
            Vector3 foot = new Vector3(0.25f, 0f, 0f);
            Vector3 direction = foot - top;
            for (int i = 0; i < 3; i++)
            {
                Quaternion around = Quaternion.AngleAxis(120f * i, Vector3.up);
                GameObject leg = Prim(
                    PrimitiveType.Cylinder, "Leg", root, around * ((top + foot) * 0.5f),
                    new Vector3(0.03f, direction.magnitude * 0.5f, 0.03f), metal, false);
                leg.transform.localRotation = around * Quaternion.FromToRotation(Vector3.up, direction);
            }
        }

        public static void AddRug(Transform kit)
        {
            Material rug = DrumsetSceneBuilder.MaterialFor("Rug", new Color(0.35f, 0.08f, 0.1f));
            Prim(PrimitiveType.Cylinder, "Rug", kit, new Vector3(0f, 0.004f, 0.45f), new Vector3(2.4f, 0.003f, 2f), rug, false);
        }

        // ---------------------------------------------------------------- metronome

        public static Metronome AddMetronome(Transform kit, DrumSoundBank bank, DrumsetSettings settings, int padLayer)
        {
            Material wood = DrumsetSceneBuilder.MaterialFor("Wood", Wood);
            Material dark = DrumsetSceneBuilder.MaterialFor("DarkWood", DarkWood);
            Material metal = DrumsetSceneBuilder.MaterialFor("Metal", Metal);

            var root = new GameObject("Metronome");
            root.transform.SetParent(kit, false);
            // Beside the player's right hip, turned so its front (and the BPM display) faces the player.
            root.transform.localPosition = new Vector3(0.45f, 0f, 0.05f);
            root.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            // A stand that brings the metronome to hand height, a body, and the base you hit to start it.
            Prim(PrimitiveType.Cube, "Metronome Stand", root.transform, new Vector3(0f, 0.35f, 0f), new Vector3(0.2f, 0.7f, 0.2f), wood, true);
            Prim(PrimitiveType.Cube, "Body", root.transform, new Vector3(0f, 0.86f, 0f), new Vector3(0.14f, 0.32f, 0.1f), dark, false);

            GameObject baseSlab = Prim(
                PrimitiveType.Cube, "Metronome Base", root.transform, new Vector3(0f, 0.72f, 0f), new Vector3(0.18f, 0.04f, 0.14f), metal, true);
            baseSlab.layer = padLayer;
            baseSlab.GetComponent<BoxCollider>().isTrigger = true;
            MetronomeButton button = baseSlab.AddComponent<MetronomeButton>();

            // The pendulum swings about the front of the body. The weight slides between two marker points.
            var pivot = new GameObject("Pendulum").transform;
            pivot.SetParent(root.transform, false);
            pivot.localPosition = new Vector3(0f, 0.76f, -0.065f);

            Prim(PrimitiveType.Cube, "Arm", pivot, new Vector3(0f, 0.15f, 0f), new Vector3(0.008f, 0.3f, 0.008f), metal, false);

            var armBottom = new GameObject("Arm Bottom").transform;
            armBottom.SetParent(pivot, false);
            armBottom.localPosition = new Vector3(0f, 0.08f, 0f); // kept clear of the base trigger below

            var armTop = new GameObject("Arm Top").transform;
            armTop.SetParent(pivot, false);
            armTop.localPosition = new Vector3(0f, 0.27f, 0f);

            GameObject weight = Prim(PrimitiveType.Cube, "Weight", pivot, new Vector3(0f, 0.1f, 0f), new Vector3(0.04f, 0.03f, 0.025f), wood, false);
            weight.AddComponent<MetronomeWeight>().Configure(armBottom, armTop, settings);

            // The BPM display, on the front of the stand (readable from the player's side).
            RectTransform canvasRect = CreateWorldCanvas(
                root.transform, "BPM Display", new Vector3(0f, 0.5f, -0.101f), Quaternion.identity,
                new Vector2(200f, 130f), 0.001f, false);
            Image background = canvasRect.gameObject.AddComponent<Image>();
            background.color = new Color(0.05f, 0.05f, 0.08f, 1f);
            Text number = CreateText(canvasRect, "BPM Number", "100", 72, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0f, -4f), new Vector2(200f, 84f));
            CreateText(canvasRect, "BPM Label", "BPM", 30, new Color(0.7f, 0.8f, 1f), TextAnchor.MiddleCenter,
                new Vector2(0f, -88f), new Vector2(200f, 36f));

            Metronome metronome = root.AddComponent<Metronome>();
            metronome.Configure(pivot, weight.transform, armBottom, armTop, number, bank, settings);
            button.Configure(metronome);
            weight.GetComponent<MetronomeWeight>().SetMetronome(metronome);
            return metronome;
        }

        // ---------------------------------------------------------------- demo

        public static void AddDemo(Transform kit, DrumPad[] pads, Metronome metronome, DrumsetSettings settings)
        {
            Material ghost = TransparentMaterialFor("Ghost", new Color(0.6f, 0.9f, 1f, 0.45f));

            Transform leftStick = CreateGhostStick(kit, "Ghost Stick Left", ghost);
            Transform rightStick = CreateGhostStick(kit, "Ghost Stick Right", ghost);

            // The invisible drummer's shoulders: the ghost sticks point from here to the drum they strike.
            Transform leftShoulder = CreateMarker(kit, "Ghost Shoulder Left", new Vector3(-0.2f, 1.1f, -0.25f));
            Transform rightShoulder = CreateMarker(kit, "Ghost Shoulder Right", new Vector3(0.2f, 1.1f, -0.25f));

            kit.gameObject.AddComponent<DemoPlayer>().Configure(
                pads, leftStick, rightStick, leftShoulder, rightShoulder, metronome, settings);
        }

        private static Transform CreateGhostStick(Transform parent, string name, Material ghost)
        {
            // Built like a real stick: lies along +Z, centre at the origin, tip at +0.2.
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);

            GameObject visual = Prim(PrimitiveType.Capsule, "Visual", root.transform, Vector3.zero, new Vector3(0.015f, 0.2f, 0.015f), ghost, false);
            visual.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // A translucent hand where the stick is held.
            Prim(PrimitiveType.Sphere, "Ghost Hand", root.transform, new Vector3(0f, 0f, -0.1f), new Vector3(0.09f, 0.09f, 0.09f), ghost, false);

            var tip = new GameObject("Tip").transform;
            tip.SetParent(root.transform, false);
            tip.localPosition = new Vector3(0f, 0f, 0.2f);
            AddTrail(root, tip);

            root.SetActive(false); // the demo player shows the ghost sticks while it plays
            return root.transform;
        }

        private static Transform CreateMarker(Transform parent, string name, Vector3 localPosition)
        {
            var marker = new GameObject(name).transform;
            marker.SetParent(parent, false);
            marker.localPosition = localPosition;
            return marker;
        }

        // ---------------------------------------------------------------- play-along

        private const int CueRingsPerDrum = 3;

        /// <summary>
        /// Adds the play-along session: closing rings on every drum and a score panel above the toms.
        /// The rings and the panel are hidden until a session runs.
        /// </summary>
        public static void AddPlayAlong(Transform kit, DrumPad[] pads, Metronome metronome, DrumsetSettings settings)
        {
            var root = new GameObject("Play Along").transform;
            root.SetParent(kit, false);

            var cues = new PadCue[pads.Length];
            for (int i = 0; i < pads.Length; i++)
            {
                if (pads[i] != null) cues[i] = CreateCue(root, pads[i]);
            }

            PlayAlongHud hud = CreateHud(root);
            root.gameObject.AddComponent<PlayAlong>().Configure(pads, cues, hud, metronome, settings);
        }

        private static PadCue CreateCue(Transform parent, DrumPad pad)
        {
            DrumPiece piece = pad.Piece;
            Transform padTransform = pad.transform;
            float diameter = padTransform.lossyScale.x;       // the pad is a unit cylinder scaled to its size
            float halfHeight = padTransform.lossyScale.y;

            // The face to strike: up for a standing drum, the face toward the player (-Z) for the lying kick.
            Vector3 normal = padTransform.up;
            if (Vector3.Dot(normal, Vector3.up) < 0.5f && normal.z > 0f) normal = -normal;
            Vector3 centre = padTransform.position + normal * (halfHeight + 0.012f);

            // The ring starts at 2.2 times this size. The kick is a big drum at floor level beside the snare, so
            // its ring is smaller to stay clear of the floor and the snare while it closes in.
            float outerFraction = piece == DrumPiece.Kick ? 0.22f : 0.4f;
            Mesh mesh = KitDetailBuilder.SaveMesh(
                MeshFactory.Ring(outerFraction * 0.85f * diameter, outerFraction * diameter, 0.004f), "CueRing_" + piece);
            Material material = TransparentMaterialFor("Cue_" + piece, CueColor(piece));

            var holder = new GameObject("Cue " + piece);
            holder.transform.SetParent(parent, false);
            var rings = new Transform[CueRingsPerDrum];
            for (int i = 0; i < CueRingsPerDrum; i++)
            {
                var ring = new GameObject("Ring " + (i + 1), typeof(MeshFilter), typeof(MeshRenderer));
                ring.transform.SetParent(holder.transform, false);
                ring.transform.SetPositionAndRotation(
                    centre + normal * (0.002f * i), Quaternion.FromToRotation(Vector3.up, normal));
                ring.GetComponent<MeshFilter>().sharedMesh = mesh;

                var renderer = ring.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                rings[i] = ring.transform;
            }

            var cue = holder.AddComponent<PadCue>();
            cue.Configure(rings);
            return cue;
        }

        private static Color CueColor(DrumPiece piece)
        {
            switch (piece)
            {
                case DrumPiece.Snare: return new Color(1f, 0.4f, 0.4f, 0.85f);
                case DrumPiece.HiHat: return new Color(1f, 0.85f, 0.2f, 0.85f);
                case DrumPiece.Tom1: return new Color(0.4f, 0.8f, 1f, 0.85f);
                case DrumPiece.Tom2: return new Color(0.5f, 1f, 0.5f, 0.85f);
                case DrumPiece.FloorTom: return new Color(0.9f, 0.5f, 1f, 0.85f);
                case DrumPiece.Crash: return new Color(1f, 0.6f, 0.2f, 0.85f);
                case DrumPiece.Ride: return new Color(0.4f, 1f, 0.9f, 0.85f);
                default: return new Color(1f, 0.3f, 0.7f, 0.85f);
            }
        }

        private static PlayAlongHud CreateHud(Transform parent)
        {
            // Above the toms, between the crash and the ride, tilted down a little toward the player.
            RectTransform canvasRect = CreateWorldCanvas(
                parent, "Play Along Score", new Vector3(0f, 1.35f, 0.95f), Quaternion.Euler(10f, 0f, 0f),
                new Vector2(720f, 280f), 0.001f, false);

            var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(canvasRect, false);
            var backgroundRect = (RectTransform)background.transform;
            backgroundRect.anchorMin = Vector2.zero;
            backgroundRect.anchorMax = Vector2.one;
            backgroundRect.offsetMin = Vector2.zero;
            backgroundRect.offsetMax = Vector2.zero;
            var image = background.GetComponent<Image>();
            image.color = new Color(0.05f, 0.05f, 0.1f, 0.8f);
            image.raycastTarget = false;

            Text text = CreateText(canvasRect, "Score", string.Empty, 40, Color.white, TextAnchor.MiddleCenter,
                new Vector2(20f, -20f), new Vector2(680f, 240f));
            text.raycastTarget = false;

            var hud = canvasRect.gameObject.AddComponent<PlayAlongHud>();
            hud.Configure(text);
            canvasRect.gameObject.SetActive(false); // shown by a session
            return hud;
        }

        // ---------------------------------------------------------------- settings panel

        public static void AddSettingsPanel(Transform kit, DrumsetSettings settings)
        {
            Material metal = DrumsetSceneBuilder.MaterialFor("Metal", Metal);

            // A console to the player's left at chest height, turned toward the player.
            var console = new GameObject("Settings Console").transform;
            console.SetParent(kit, false);
            console.localPosition = new Vector3(-0.85f, 0f, -0.05f);
            console.localRotation = Quaternion.LookRotation(new Vector3(-0.8f, 0f, 0.05f), Vector3.up);

            Prim(PrimitiveType.Cylinder, "Console Pole", console, new Vector3(0f, 0.45f, 0.03f), new Vector3(0.04f, 0.45f, 0.04f), metal, false);
            Prim(PrimitiveType.Cylinder, "Console Foot", console, new Vector3(0f, 0.01f, 0.03f), new Vector3(0.3f, 0.01f, 0.3f), metal, true);

            const float panelWidth = 560f;
            const float panelHeight = 880f;
            RectTransform canvasRect = CreateWorldCanvas(
                console, "Settings Panel", new Vector3(0f, 1.05f, 0f), Quaternion.Euler(10f, 0f, 0f),
                new Vector2(panelWidth, panelHeight), 0.001f, true);

            DefaultControls.Resources resources = UiResources();

            GameObject panelBackground = DefaultControls.CreatePanel(resources);
            panelBackground.transform.SetParent(canvasRect, false);
            var backgroundRect = (RectTransform)panelBackground.transform;
            backgroundRect.anchorMin = Vector2.zero;
            backgroundRect.anchorMax = Vector2.one;
            backgroundRect.offsetMin = Vector2.zero;
            backgroundRect.offsetMax = Vector2.zero;
            panelBackground.GetComponent<Image>().color = new Color(0.08f, 0.08f, 0.12f, 0.95f);

            CreateText(canvasRect, "Title", "Drumset Settings", 40, Color.white, TextAnchor.MiddleCenter,
                new Vector2(0f, -10f), new Vector2(panelWidth, 56f));

            float y = 84f;
            Slider master = AddSliderRow(canvasRect, resources, "Master volume", y, 0f, 1f, out _); y += 88f;
            Slider reverb = AddSliderRow(canvasRect, resources, "Reverb", y, 0f, 1f, out _); y += 88f;
            Slider metronomeVolume = AddSliderRow(canvasRect, resources, "Metronome volume", y, 0f, 1f, out _); y += 88f;
            Slider bpm = AddSliderRow(canvasRect, resources, "Tempo", y, BpmMath.MinBpm, BpmMath.MaxBpm, out Text bpmLabel); y += 88f;
            Slider sensitivity = AddSliderRow(canvasRect, resources, "Hit sensitivity", y, 0.5f, 2f, out _); y += 96f;

            Toggle metronome = AddToggleRow(canvasRect, resources, "Metronome", y); y += 56f;
            Toggle trails = AddToggleRow(canvasRect, resources, "Stick trails", y); y += 56f;
            Toggle demo = AddToggleRow(canvasRect, resources, "Auto-play demo", y); y += 56f;
            Toggle playAlong = AddToggleRow(canvasRect, resources, "Play along (F9)", y); y += 60f;

            CreateText(canvasRect, "Song Heading", "Demo song", 28, Color.white, TextAnchor.MiddleLeft,
                new Vector2(30f, -y), new Vector2(500f, 34f));
            y += 40f;
            Button songPrevious = AddButton(canvasRect, resources, "Previous Song", "<", 30f, y, 80f, 56f);
            Text songLabel = CreateText(canvasRect, "Song Name", "Rock", 32, Color.white, TextAnchor.MiddleCenter,
                new Vector2(120f, -y), new Vector2(320f, 56f));
            Button songNext = AddButton(canvasRect, resources, "Next Song", ">", 450f, y, 80f, 56f);

            canvasRect.gameObject.AddComponent<SettingsPanel>().Configure(
                settings, master, reverb, metronomeVolume, bpm, sensitivity, trails, metronome, demo, bpmLabel,
                songPrevious, songNext, songLabel, playAlong);
        }

        /// <summary>Makes sure the scene has an EventSystem that uses the XR UI input module.</summary>
        public static void EnsureXrUiInput()
        {
            EventSystem eventSystem = Object.FindFirstObjectByType<EventSystem>();
            if (eventSystem == null)
            {
                var go = new GameObject("EventSystem");
                eventSystem = go.AddComponent<EventSystem>();
                Undo.RegisterCreatedObjectUndo(go, "Build Drumset");
            }

            // Other input modules fight the XR one. Disable them (they may belong to a prefab instance).
            foreach (BaseInputModule module in eventSystem.GetComponents<BaseInputModule>())
            {
                if (!(module is XRUIInputModule) && module.enabled)
                {
                    Undo.RecordObject(module, "Build Drumset");
                    module.enabled = false;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(module); // keep it when the scene is saved
                }
            }
            if (eventSystem.GetComponent<XRUIInputModule>() == null)
            {
                eventSystem.gameObject.AddComponent<XRUIInputModule>();
            }
        }

        private static DefaultControls.Resources UiResources()
        {
            return new DefaultControls.Resources
            {
                standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
                background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
                inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
                knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
                checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
                dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
                mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd")
            };
        }

        private static Slider AddSliderRow(
            RectTransform canvas, DefaultControls.Resources resources, string label, float y,
            float min, float max, out Text labelText)
        {
            labelText = CreateText(canvas, label + " Label", label, 28, Color.white, TextAnchor.MiddleLeft,
                new Vector2(30f, -y), new Vector2(500f, 34f));

            GameObject go = DefaultControls.CreateSlider(resources);
            go.name = label + " Slider";
            go.transform.SetParent(canvas, false);

            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(30f, -(y + 38f));
            rect.sizeDelta = new Vector2(500f, 36f);

            var handle = go.transform.Find("Handle Slide Area/Handle") as RectTransform;
            if (handle != null) handle.sizeDelta = new Vector2(40f, 0f); // a bigger handle is easier to poke

            Slider slider = go.GetComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            return slider;
        }

        private static Button AddButton(
            RectTransform canvas, DefaultControls.Resources resources, string name, string label,
            float x, float y, float width, float height)
        {
            GameObject go = DefaultControls.CreateButton(resources);
            go.name = name;
            go.transform.SetParent(canvas, false);

            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);

            Text text = go.GetComponentInChildren<Text>();
            if (text != null)
            {
                text.text = label;
                text.fontSize = 36;
                text.color = Color.black;
            }
            return go.GetComponent<Button>();
        }

        private static Toggle AddToggleRow(RectTransform canvas, DefaultControls.Resources resources, string label, float y)
        {
            GameObject go = DefaultControls.CreateToggle(resources);
            go.name = label + " Toggle";
            go.transform.SetParent(canvas, false);

            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(30f, -y);
            rect.sizeDelta = new Vector2(500f, 44f);

            var box = go.transform.Find("Background") as RectTransform;
            if (box != null)
            {
                box.anchorMin = new Vector2(0f, 0.5f);
                box.anchorMax = new Vector2(0f, 0.5f);
                box.pivot = new Vector2(0f, 0.5f);
                box.anchoredPosition = Vector2.zero;
                box.sizeDelta = new Vector2(44f, 44f);
            }

            Text text = go.GetComponentInChildren<Text>();
            if (text != null)
            {
                text.text = label;
                text.fontSize = 28;
                text.color = Color.white;
                text.alignment = TextAnchor.MiddleLeft;
                var textRect = (RectTransform)text.transform;
                textRect.offsetMin = new Vector2(56f, 0f);
                textRect.offsetMax = new Vector2(0f, 0f);
            }

            go.GetComponent<Toggle>().isOn = false;
            return go.GetComponent<Toggle>();
        }

        // ---------------------------------------------------------------- shared helpers

        private static RectTransform CreateWorldCanvas(
            Transform parent, string name, Vector3 localPosition, Quaternion localRotation,
            Vector2 pixelSize, float scale, bool xrUi)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation;
            go.transform.localScale = Vector3.one * scale;

            var rect = (RectTransform)go.transform;
            rect.sizeDelta = pixelSize;

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            // Lets the XR rig's pokers and rays click this canvas.
            if (xrUi) go.AddComponent<TrackedDeviceGraphicRaycaster>();
            return rect;
        }

        private static Text CreateText(
            RectTransform parent, string name, string content, int fontSize, Color color,
            TextAnchor alignment, Vector2 anchoredPosition, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);

            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            var text = go.AddComponent<Text>();
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.font = UiFont();
            return text;
        }

        private static Font UiFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font != null ? font : Font.CreateDynamicFontFromOSFont("Arial", 16);
        }

        private static GameObject Prim(
            PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 localScale,
            Material material, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = material;

            if (!keepCollider)
            {
                Collider collider = go.GetComponent<Collider>();
                if (collider != null) Object.DestroyImmediate(collider);
            }
            return go;
        }

        /// <summary>A see-through, unlit material for trails and the ghost sticks.</summary>
        internal static Material TransparentMaterialFor(string name, Color color)
        {
            string path = DrumsetSceneBuilder.MaterialFolder + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            if (!AssetDatabase.IsValidFolder(DrumsetSceneBuilder.MaterialFolder))
            {
                AssetDatabase.CreateFolder("Assets/Drumset", "Materials");
            }

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            if (shader == null) shader = Shader.Find("Standard");

            var material = new Material(shader) { name = name, color = color };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}

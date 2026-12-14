using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Drumset.EditorTools
{
    /// <summary>
    /// Builds the drum kit scene from primitives and instantiates the XR Interaction Toolkit Starter
    /// Assets rig and XR Device Simulator. Run from Tools > Drumset.
    /// </summary>
    public static class DrumsetSceneBuilder
    {
        private const string PadLayerName = "DrumPad";
        private const string StickLayerName = "Stick";
        internal const string MaterialFolder = "Assets/Drumset/Materials";

        // The simulator camera stands at about eye height 1.65 m. The kit is sized for a seated player
        // with eyes at about 1.2 m, so the simulator build raises the whole kit (floor included) by this
        // much. The XR Origin stays at the world origin, so nothing sits below the floor.
        private const float SimulatorKitOffsetY = 0.45f;

        private struct PadSpec
        {
            public DrumPiece Piece;
            public Vector3 Position;
            public float Diameter;
            public float Height;
            public Color Color;
            public bool LyingDown;

            public PadSpec(DrumPiece piece, Vector3 position, float diameter, float height, Color color, bool lyingDown = false)
            {
                Piece = piece;
                Position = position;
                Diameter = diameter;
                Height = height;
                Color = color;
                LyingDown = lyingDown;
            }
        }

        // Cymbals are 6 cm thick (collider and, until the cymbal meshes arrive, visual). A fast swing moves
        // about 4 cm per physics step, so a thinner collider could be skipped.
        private static readonly Color Gold = new Color(0.85f, 0.7f, 0.2f);
        private static readonly Color Shell = new Color(0.75f, 0.1f, 0.1f);
        private static readonly Color White = new Color(0.9f, 0.9f, 0.9f);

        private static readonly PadSpec[] Specs =
        {
            new PadSpec(DrumPiece.Snare, new Vector3(0f, 0.72f, 0.45f), 0.35f, 0.15f, White),
            new PadSpec(DrumPiece.HiHat, new Vector3(-0.5f, 0.95f, 0.4f), 0.35f, 0.06f, Gold),
            new PadSpec(DrumPiece.Tom1, new Vector3(-0.18f, 0.9f, 0.68f), 0.3f, 0.22f, Shell),
            new PadSpec(DrumPiece.Tom2, new Vector3(0.22f, 0.9f, 0.68f), 0.34f, 0.24f, Shell),
            new PadSpec(DrumPiece.FloorTom, new Vector3(0.6f, 0.62f, 0.45f), 0.45f, 0.45f, Shell),
            new PadSpec(DrumPiece.Crash, new Vector3(-0.6f, 1.2f, 0.75f), 0.45f, 0.06f, Gold),
            new PadSpec(DrumPiece.Ride, new Vector3(0.62f, 1.1f, 0.72f), 0.5f, 0.06f, Gold),
            new PadSpec(DrumPiece.Kick, new Vector3(0f, 0.3f, 0.75f), 0.5f, 0.4f, Shell, true)
        };

        [MenuItem("Tools/Drumset/Build Scene")]
        public static void BuildForHeadset()
        {
            Build(false);
        }

        [MenuItem("Tools/Drumset/Build Scene (Simulator seat)")]
        public static void BuildForSimulator()
        {
            Build(true);
        }

        private static void Build(bool simulatorSeat)
        {
            if (!EnsureLayer(PadLayerName, out int padLayer) || !EnsureLayer(StickLayerName, out int stickLayer))
            {
                return;
            }

            if (GameObject.Find("Drumset Kit") != null)
            {
                EditorUtility.DisplayDialog(
                    "Drumset",
                    "This scene already has a 'Drumset Kit'. Delete it, the XR rig and the simulator " +
                    "from the scene (or use a fresh scene) before building again.",
                    "OK");
                return;
            }

            GameObject originPrefab = FindSamplePrefab("Complete XR Origin Set Up", "XR Origin (XR Rig)");
            // The simulator is only for editor testing. It must not be in a build for the headset.
            // Newer XRI versions call it "XR Interaction Simulator"; prefer it, and skip adding one if the
            // scene (for example from a project template) already has a simulator.
            bool sceneHasSimulator =
                GameObject.Find("XR Interaction Simulator") != null || GameObject.Find("XR Device Simulator") != null;
            GameObject simulatorPrefab = simulatorSeat && !sceneHasSimulator
                ? FindSamplePrefab("XR Interaction Simulator", "XR Device Simulator")
                : null;
            if (originPrefab == null || (simulatorSeat && !sceneHasSimulator && simulatorPrefab == null))
            {
                EditorUtility.DisplayDialog(
                    "Drumset",
                    "Could not find the XR rig or simulator prefab under Assets/Samples.\n\n" +
                    "Open Window > Package Manager > XR Interaction Toolkit > Samples and import " +
                    "'Starter Assets' and the simulator sample ('XR Interaction Simulator' or 'XR Device Simulator'), " +
                    "then run this again.",
                    "OK");
                return;
            }

            int padMask = 1 << padLayer;
            int stickMask = 1 << stickLayer;

            var root = new GameObject("Drumset Kit");
            Undo.RegisterCreatedObjectUndo(root, "Build Drumset");
            root.transform.position = new Vector3(0f, simulatorSeat ? SimulatorKitOffsetY : 0f, 0f);
            root.AddComponent<PhysicsRate>();

            DrumSoundBank bank = root.AddComponent<DrumSoundBank>();
            DrumSampleImporter.Fill(bank); // recorded samples, if the project has any
            var padsInOrder = new DrumPad[System.Enum.GetValues(typeof(DrumPiece)).Length];
            foreach (PadSpec spec in Specs)
            {
                padsInOrder[(int)spec.Piece] = CreatePad(root.transform, spec, bank, padLayer);

                if (HitZones.IsCymbal(spec.Piece))
                {
                    KitDetailBuilder.AddCymbal(padsInOrder[(int)spec.Piece], spec.Diameter, spec.Height);
                }
                else
                {
                    string label = spec.Piece == DrumPiece.Snare ? "SNARE" : "VR DRUMS";
                    KitDetailBuilder.AddDrumDetails(
                        padsInOrder[(int)spec.Piece], spec.Diameter, spec.Height, spec.LyingDown, label);
                }
            }

            DrumsetSettings settings = ExtrasBuilder.AddSettings(root);

            PedalInput pedals = root.AddComponent<PedalInput>();
            pedals.Configure(padsInOrder[(int)DrumPiece.Kick], padsInOrder[(int)DrumPiece.HiHat]);
            DebugKeys debugKeys = root.AddComponent<DebugKeys>();
            debugKeys.Configure(padsInOrder);

            CreateEnvironment(root.transform);

            ExtrasBuilder.AddHiHatPedal(root.transform, padsInOrder[(int)DrumPiece.HiHat]);
            ExtrasBuilder.AddKickPedal(root.transform, padsInOrder[(int)DrumPiece.Kick]);
            ExtrasBuilder.AddThrone(root.transform);
            ExtrasBuilder.AddRug(root.transform);
            KitDetailBuilder.AddStands(root.transform, padsInOrder);
            Metronome metronome = ExtrasBuilder.AddMetronome(root.transform, bank, settings, padLayer);
            ExtrasBuilder.AddDemo(root.transform, padsInOrder, metronome, settings);
            ExtrasBuilder.AddPlayAlong(root.transform, padsInOrder, metronome, settings);
            ExtrasBuilder.AddSettingsPanel(root.transform, settings);

            Material stickMaterial = MaterialFor("Stick", new Color(0.8f, 0.65f, 0.4f));
            // The table and sticks sit behind the snare so a stick tip never rests under a pad.
            CreateStick(root.transform, "Stick Left", new Vector3(-0.12f, 0.6f, -0.1f), stickLayer, padMask, stickMaterial);
            CreateStick(root.transform, "Stick Right", new Vector3(0.12f, 0.6f, -0.1f), stickLayer, padMask, stickMaterial);

            GameObject origin = (GameObject)PrefabUtility.InstantiatePrefab(originPrefab);
            Undo.RegisterCreatedObjectUndo(origin, "Build Drumset");
            origin.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            if (simulatorSeat && !sceneHasSimulator)
            {
                GameObject simulator = (GameObject)PrefabUtility.InstantiatePrefab(simulatorPrefab);
                Undo.RegisterCreatedObjectUndo(simulator, "Build Drumset");
            }

            DisableOtherMainCameras(origin);
            DisableLocomotion(origin);
            ExtrasBuilder.EnsureXrUiInput();

            bool leftOk = AddHandComponents(origin, root.transform, "Left Controller", HandSide.Left, padMask, stickMask);
            bool rightOk = AddHandComponents(origin, root.transform, "Right Controller", HandSide.Right, padMask, stickMask);

            // Phone controllers are a simulator-only test aid, so a headset build never gets them.
            if (simulatorSeat) PhoneRigBuilder.Add();

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Selection.activeGameObject = root;

            string warning = leftOk && rightOk
                ? string.Empty
                : "\n\nWarning: could not find 'Left Controller' and/or 'Right Controller' in the rig. " +
                  "Add StickGrabber and HitSource to them by hand (see docs/SETUP.md).";
            EditorUtility.DisplayDialog(
                "Drumset",
                "Scene built. Save it, press Play, and follow the checklist in docs/SETUP.md." + warning,
                "OK");
        }

        private static DrumPad CreatePad(Transform parent, PadSpec spec, DrumSoundBank bank, int padLayer)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = spec.Piece.ToString();
            go.transform.SetParent(parent, false);
            go.transform.localPosition = spec.Position;
            go.transform.localRotation = spec.LyingDown ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.identity;
            go.transform.localScale = new Vector3(spec.Diameter, spec.Height * 0.5f, spec.Diameter);
            go.GetComponent<Renderer>().sharedMaterial = MaterialFor(spec.Piece.ToString(), spec.Color);

            Object.DestroyImmediate(go.GetComponent<Collider>());

            // The kick is played by the pedal only, so it gets no collider and stays on the default layer.
            GameObject surfaceObject = null;
            if (spec.Piece != DrumPiece.Kick)
            {
                go.layer = padLayer;

                // Solid, so a stick rests on the pad instead of passing through. HitSource still finds it
                // (it queries with QueryTriggerInteraction.Collide, which includes solid colliders). The
                // collider sits on a child that DrumPad keeps at a constant world size, so the hit pulse
                // does not move the surface under a resting stick.
                surfaceObject = new GameObject("Surface");
                surfaceObject.transform.SetParent(go.transform, false);
                surfaceObject.layer = padLayer;
                var surface = surfaceObject.AddComponent<MeshCollider>();
                surface.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                surface.convex = true;
                surface.isTrigger = false;
                surface.sharedMaterial = PhysicsMaterialFor("DrumHead", 0.1f, 0.4f);

                // The pad pulses in size and the cymbals tilt, so it moves: that needs a kinematic Rigidbody.
                var body = go.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.useGravity = false;
            }

            DrumPad pad = go.AddComponent<DrumPad>();
            pad.Configure(spec.Piece, bank);
            if (surfaceObject != null) pad.SetSurface(surfaceObject.transform);
            return pad;
        }

        private static void CreateEnvironment(Transform parent)
        {
            Material grey = MaterialFor("Floor", new Color(0.35f, 0.35f, 0.38f));

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(parent, false);
            floor.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            floor.transform.localScale = new Vector3(6f, 0.1f, 6f);
            floor.GetComponent<Renderer>().sharedMaterial = grey;

            GameObject table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.name = "Stick Table";
            table.transform.SetParent(parent, false);
            table.transform.localPosition = new Vector3(0f, 0.56f, -0.05f);
            table.transform.localScale = new Vector3(0.5f, 0.04f, 0.5f);
            table.GetComponent<Renderer>().sharedMaterial = grey;

            if (Object.FindFirstObjectByType<Light>() == null)
            {
                var lightGo = new GameObject("Directional Light");
                lightGo.transform.SetParent(parent, false);
                lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
                lightGo.AddComponent<Light>().type = LightType.Directional;
            }
        }

        private static void CreateStick(
            Transform parent, string name, Vector3 position, int stickLayer, int padMask, Material material)
        {
            // The stick lies along its local +Z axis: butt end at the back, tip at the front.
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "Visual";
            visual.transform.SetParent(root.transform, false);
            visual.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            visual.transform.localScale = new Vector3(0.015f, 0.2f, 0.015f); // 0.4 m long, 1.5 cm wide
            visual.GetComponent<Renderer>().sharedMaterial = material;
            visual.GetComponent<Collider>().sharedMaterial = PhysicsMaterialFor("Stick", 0.1f, 0.4f);

            var grabPoint = new GameObject("GrabPoint").transform;
            grabPoint.SetParent(root.transform, false);
            grabPoint.localPosition = new Vector3(0f, 0f, -0.12f);

            var tip = new GameObject("Tip").transform;
            tip.SetParent(root.transform, false);
            tip.localPosition = new Vector3(0f, 0f, 0.2f);

            var body = root.AddComponent<Rigidbody>();
            body.mass = 0.05f;
            body.linearDamping = 0.05f;
            body.angularDamping = 0.05f;

            var hit = root.AddComponent<HitSource>();
            hit.Configure(tip, 0.015f, padMask, HandSide.None);

            var stick = root.AddComponent<Stick>();
            stick.Configure(grabPoint, tip);
            root.AddComponent<StickRebound>();
            ExtrasBuilder.AddTrail(root, tip);

            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = stickLayer;
            }
        }

        private static bool AddHandComponents(
            GameObject origin, Transform kitRoot, string controllerName, HandSide side, int padMask, int stickMask)
        {
            Transform controller = FindDeep(origin.transform, controllerName);
            if (controller == null)
            {
                Debug.LogWarning("Drumset: could not find '" + controllerName + "' under " + origin.name);
                return false;
            }

            // The anchor is NOT parented to the controller: the grabber drives it with MovePosition so the
            // stick joint feels real hand velocity.
            var anchorGo = new GameObject(side + " Stick Anchor");
            anchorGo.transform.SetParent(kitRoot, true);
            anchorGo.transform.SetPositionAndRotation(controller.position, controller.rotation);
            var anchor = anchorGo.AddComponent<Rigidbody>();
            anchor.isKinematic = true;
            anchor.useGravity = false;

            // The controller is moved by tracking each frame, so its hit source samples per frame.
            var hit = controller.gameObject.AddComponent<HitSource>();
            hit.Configure(controller, 0.04f, padMask, side);
            hit.SetSampleEachFrame(true);

            controller.gameObject.AddComponent<StickGrabber>().Configure(side, anchor, stickMask);
            return true;
        }

        /// <summary>The kit has no locomotion: the player stays at the throne.</summary>
        private static void DisableLocomotion(GameObject origin)
        {
            foreach (CharacterController body in origin.GetComponentsInChildren<CharacterController>(true))
            {
                Undo.RecordObject(body, "Build Drumset");
                body.enabled = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(body);
            }

            foreach (MonoBehaviour behaviour in origin.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null) continue; // a script that failed to load

                string typeName = behaviour.GetType().Name;
                if (typeName.EndsWith("Provider") || typeName.Contains("Locomotion"))
                {
                    Undo.RecordObject(behaviour, "Build Drumset");
                    behaviour.enabled = false;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(behaviour);
                }
            }
        }

        private static void DisableOtherMainCameras(GameObject origin)
        {
            foreach (Camera camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None))
            {
                if (camera.transform.IsChildOf(origin.transform)) continue;
                if (!camera.CompareTag("MainCamera")) continue;

                camera.gameObject.SetActive(false);
                Debug.Log("Drumset: disabled extra main camera '" + camera.name + "'.");
            }
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name) return t;
            }
            return null;
        }

        private static GameObject FindSamplePrefab(params string[] namesInPreferenceOrder)
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
            var byName = new Dictionary<string, string>();
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string fileName = System.IO.Path.GetFileNameWithoutExtension(path);
                if (!byName.ContainsKey(fileName)) byName[fileName] = path;
            }

            foreach (string wanted in namesInPreferenceOrder)
            {
                if (byName.TryGetValue(wanted, out string path))
                {
                    return AssetDatabase.LoadAssetAtPath<GameObject>(path);
                }
            }
            return null;
        }

        private static bool EnsureLayer(string layerName, out int layer)
        {
            layer = LayerMask.NameToLayer(layerName);
            if (layer >= 0) return true;

            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets != null && assets.Length > 0)
            {
                var tagManager = new SerializedObject(assets[0]);
                SerializedProperty layers = tagManager.FindProperty("layers");
                for (int i = 8; i < layers.arraySize; i++)
                {
                    SerializedProperty slot = layers.GetArrayElementAtIndex(i);
                    if (string.IsNullOrEmpty(slot.stringValue))
                    {
                        slot.stringValue = layerName;
                        tagManager.ApplyModifiedProperties();
                        layer = i;
                        return true;
                    }
                }
            }

            EditorUtility.DisplayDialog(
                "Drumset",
                "Could not create the layer '" + layerName + "'. Add it by hand in " +
                "Edit > Project Settings > Tags and Layers, then run this again.",
                "OK");
            return false;
        }

        internal static PhysicsMaterial PhysicsMaterialFor(string name, float bounciness, float friction)
        {
            string path = MaterialFolder + "/" + name + "Physics.asset";
            var existing = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (existing != null) return existing;

            if (!AssetDatabase.IsValidFolder(MaterialFolder))
            {
                AssetDatabase.CreateFolder("Assets/Drumset", "Materials");
            }

            var material = new PhysicsMaterial(name)
            {
                bounciness = bounciness,
                dynamicFriction = friction,
                staticFriction = friction
            };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>A material with a metallic and smoothness setting (for chrome, brass and shiny heads).</summary>
        internal static Material MaterialFor(string name, Color color, float metallic, float smoothness)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            Material material = MaterialFor(name, color);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            else if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static Material MaterialFor(string name, Color color)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            if (!AssetDatabase.IsValidFolder(MaterialFolder))
            {
                AssetDatabase.CreateFolder("Assets/Drumset", "Materials");
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Sprites/Default");

            var material = new Material(shader) { name = name, color = color };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}

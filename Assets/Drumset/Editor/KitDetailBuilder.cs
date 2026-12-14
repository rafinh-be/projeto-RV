using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Drumset.EditorTools
{
    /// <summary>
    /// Builds the visual detail of the kit: stands, hoops, lugs, heads and cymbal shapes. Everything here is
    /// decoration without colliders; the drums keep their own collider, audio and hit pulse.
    /// </summary>
    internal static class KitDetailBuilder
    {
        // The floor is at y = 0 in kit space.
        private const float FloorY = 0f;

        // Cymbal shape, shared by the cymbal meshes and the hi-hat's bottom cymbal.
        private const float CymbalBellHeight = 0.03f;
        private const float CymbalDroop = 0.012f;
        private const float CymbalThickness = 0.003f;

        internal static Material Chrome => DrumsetSceneBuilder.MaterialFor("Chrome", new Color(0.8f, 0.8f, 0.85f), 1f, 0.85f);
        internal static Material Brass => DrumsetSceneBuilder.MaterialFor("Brass", new Color(0.85f, 0.65f, 0.25f), 1f, 0.7f);

        // ---------------------------------------------------------------- stands

        /// <summary>Stands and legs for every drum and cymbal. Sizes and places come from the pads themselves.</summary>
        public static void AddStands(Transform kit, DrumPad[] pads)
        {
            Material chrome = Chrome;
            var root = new GameObject("Stands").transform;
            root.SetParent(kit, false);

            AddSnareStand(root, pads[(int)DrumPiece.Snare].transform, chrome);
            AddTomMount(root, pads[(int)DrumPiece.Kick].transform, pads[(int)DrumPiece.Tom1].transform,
                pads[(int)DrumPiece.Tom2].transform, chrome);
            AddFloorTomLegs(root, pads[(int)DrumPiece.FloorTom].transform, chrome);
            AddBoomStand(root, "Crash Stand", pads[(int)DrumPiece.Crash].transform, chrome);
            AddBoomStand(root, "Ride Stand", pads[(int)DrumPiece.Ride].transform, chrome);
            AddHiHatBase(root, pads[(int)DrumPiece.HiHat].transform, chrome);
        }

        private static float BottomOf(Transform pad)
        {
            return pad.localPosition.y - pad.localScale.y; // the cylinder primitive is 2 units tall
        }

        private static void AddSnareStand(Transform parent, Transform snare, Material chrome)
        {
            Vector3 p = snare.localPosition;
            float bottom = BottomOf(snare);
            float hub = FloorY + 0.12f;

            Pole(parent, "Snare Pole", new Vector3(p.x, hub, p.z), new Vector3(p.x, bottom - 0.01f, p.z), 0.012f, chrome);
            Tripod(parent, "Snare Tripod", new Vector3(p.x, FloorY, p.z), hub, 0.3f, 0.01f, 0f, chrome);

            // The basket the snare sits in.
            GameObject basket = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            basket.name = "Snare Basket";
            basket.transform.SetParent(parent, false);
            basket.transform.localPosition = new Vector3(p.x, bottom - 0.012f, p.z);
            basket.transform.localScale = new Vector3(snare.localScale.x * 0.8f, 0.004f, snare.localScale.z * 0.8f);
            basket.GetComponent<Renderer>().sharedMaterial = chrome;
            Object.DestroyImmediate(basket.GetComponent<Collider>());
        }

        /// <summary>One post up from the top of the kick, a crossbar under the toms and an arm to each.</summary>
        private static void AddTomMount(Transform parent, Transform kick, Transform tom1, Transform tom2, Material chrome)
        {
            float kickTop = kick.localPosition.y + kick.localScale.x * 0.5f; // the kick lies on its side
            float barY = Mathf.Min(BottomOf(tom1), BottomOf(tom2)) - 0.04f;
            float barZ = (tom1.localPosition.z + tom2.localPosition.z) * 0.5f;
            float postX = (tom1.localPosition.x + tom2.localPosition.x) * 0.5f;

            Pole(parent, "Tom Post", new Vector3(postX, kickTop, barZ), new Vector3(postX, barY, barZ), 0.015f, chrome);
            Pole(parent, "Tom Crossbar",
                new Vector3(tom1.localPosition.x, barY, barZ), new Vector3(tom2.localPosition.x, barY, barZ), 0.01f, chrome);

            foreach (Transform tom in new[] { tom1, tom2 })
            {
                Pole(parent, "Tom Arm",
                    new Vector3(tom.localPosition.x, barY, barZ),
                    new Vector3(tom.localPosition.x, BottomOf(tom) + 0.01f, tom.localPosition.z), 0.012f, chrome);
            }
        }

        private static void AddFloorTomLegs(Transform parent, Transform floorTom, Material chrome)
        {
            Vector3 p = floorTom.localPosition;
            float radius = floorTom.localScale.x * 0.5f;
            float bottom = BottomOf(floorTom);

            for (int i = 0; i < 3; i++)
            {
                float angle = Mathf.Deg2Rad * (90f + 120f * i);
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 top = p + direction * (radius - 0.02f);
                top.y = bottom + 0.12f;
                Vector3 foot = p + direction * (radius + 0.04f);
                foot.y = FloorY;
                Pole(parent, "Floor Tom Leg", top, foot, 0.012f, chrome);
            }
        }

        /// <summary>A straight pole beside the cymbal, a tripod base, and a boom arm that reaches under it.</summary>
        private static void AddBoomStand(Transform parent, string name, Transform cymbal, Material chrome)
        {
            Vector3 p = cymbal.localPosition;
            Vector2 outward = new Vector2(p.x, p.z - 0.55f); // away from the middle of the kit
            outward = outward.sqrMagnitude > 1e-4f ? outward.normalized : Vector2.right;

            var baseXZ = new Vector3(p.x + outward.x * 0.28f, 0f, p.z + outward.y * 0.28f);
            float hub = FloorY + 0.1f;
            float poleTop = p.y + 0.1f;

            var stand = new GameObject(name).transform;
            stand.SetParent(parent, false);
            Pole(stand, name + " Pole", new Vector3(baseXZ.x, hub, baseXZ.z), new Vector3(baseXZ.x, poleTop, baseXZ.z), 0.014f, chrome);
            Pole(stand, name + " Boom", new Vector3(baseXZ.x, poleTop, baseXZ.z), new Vector3(p.x, p.y - 0.04f, p.z), 0.01f, chrome);
            Tripod(stand, name + " Tripod", new Vector3(baseXZ.x, FloorY, baseXZ.z), hub, 0.3f, 0.01f, 0f, chrome);
        }

        /// <summary>The hi-hat already has a pole; add its tripod and the bottom cymbal the top one closes onto.</summary>
        private static void AddHiHatBase(Transform parent, Transform hiHat, Material chrome)
        {
            Vector3 p = hiHat.localPosition;
            Tripod(parent, "Hi-Hat Tripod", new Vector3(p.x, FloorY, p.z), FloorY + 0.08f, 0.25f, 0.01f, 0f, chrome);

            // The pad (top cymbal) drops 2.5 cm when closed; the fixed bottom cymbal sits just under that.
            GameObject bottom = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bottom.name = "Hi-Hat Bottom Cymbal";
            bottom.transform.SetParent(parent, false);
            // The visible top cymbal's edge underside, once the pad has dropped 2.5 cm (see AddCymbal for originY).
            float height = hiHat.localScale.y * 2f;
            float originY = height * 0.5f + CymbalDroop * 0.3f;
            float closedEdgeUnderside = p.y + originY - CymbalDroop - CymbalThickness - 0.025f;
            bottom.transform.localPosition = new Vector3(p.x, closedEdgeUnderside - 0.003f, p.z);
            bottom.transform.localScale = new Vector3(hiHat.localScale.x * 0.95f, 0.006f, hiHat.localScale.z * 0.95f);
            bottom.GetComponent<Renderer>().sharedMaterial = Brass;
            Object.DestroyImmediate(bottom.GetComponent<Collider>());
        }

        // ---------------------------------------------------------------- drum details

        private const string MeshFolder = "Assets/Drumset/Meshes";
        private const string TextureFolder = "Assets/Drumset/Textures";

        /// <summary>
        /// Adds hoops, lugs with tension rods, a textured head and a name on the head to a drum. The details
        /// sit under a container whose scale cancels the pad's own scale, so sizes here are in metres. The
        /// batter head is the pad's +Y face, or its -Y face (toward the player) for the lying kick.
        /// </summary>
        public static void AddDrumDetails(DrumPad pad, float diameter, float height, bool lyingDown, string label)
        {
            Material chrome = Chrome;
            float radius = diameter * 0.5f;
            float faceSign = lyingDown ? -1f : 1f;
            float faceY = faceSign * height * 0.5f;
            string id = pad.Piece.ToString();

            var container = new GameObject("Details").transform;
            container.SetParent(pad.transform, false);
            container.localScale = new Vector3(1f / diameter, 2f / height, 1f / diameter);

            // Hoops on both faces. The mesh stands on y = 0, so the far hoop is flipped over.
            Mesh hoop = SaveMesh(MeshFactory.Ring(radius - 0.006f, radius + 0.012f, 0.014f), "Hoop_" + id);
            AddMeshObject(container, "Batter Hoop", hoop, chrome,
                new Vector3(0f, faceY - faceSign * 0.002f, 0f), faceSign > 0f ? Quaternion.identity : Quaternion.Euler(180f, 0f, 0f));
            AddMeshObject(container, "Far Hoop", hoop, chrome,
                new Vector3(0f, -faceY + faceSign * 0.002f, 0f), faceSign > 0f ? Quaternion.Euler(180f, 0f, 0f) : Quaternion.identity);

            // Lugs and tension rods, combined into one mesh.
            int lugs = pad.Piece == DrumPiece.Snare || pad.Piece == DrumPiece.Kick ? 8 : 6;
            Mesh hardware = SaveMesh(BuildHardware(radius, height, lugs), "Hardware_" + id);
            AddMeshObject(container, "Hardware", hardware, chrome, Vector3.zero, Quaternion.identity);

            // The head: a flat disc with a generated texture, just above the shell's face.
            Mesh disc = SaveMesh(MeshFactory.Disc(radius - 0.01f), "Head_" + id);
            Material headMaterial = DrumsetSceneBuilder.MaterialFor("HeadWhite", new Color(0.93f, 0.93f, 0.9f), 0f, 0.3f);
            ApplyTexture(headMaterial, HeadTexture());
            AddMeshObject(container, "Head", disc, headMaterial,
                new Vector3(0f, faceY + faceSign * 0.001f, 0f), faceSign > 0f ? Quaternion.identity : Quaternion.Euler(180f, 0f, 0f));

            AddHeadText(container, label, faceY + faceSign * 0.0025f, faceSign);
        }

        private static void AddHeadText(Transform container, string label, float y, float faceSign)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 16);

            // A tiny world-space canvas instead of a TextMesh: the TextMesh font material ignores depth, so the
            // word drew over controllers and sticks. World-space UI is depth tested like any other geometry.
            var go = new GameObject("Head Text", typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(container, false);
            go.transform.localPosition = new Vector3(0f, y, 0f);
            // Faces -Z by default. Turn it to face out of the head, with its top pointing away from the
            // player (for the kick, up in the world).
            go.transform.localRotation = Quaternion.Euler(90f * faceSign, 0f, 0f);
            go.transform.localScale = Vector3.one * 0.001f; // 200 x 60 canvas units are 20 x 6 cm

            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(200f, 60f);

            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(go.transform, false);
            var rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var text = labelObject.GetComponent<Text>();
            text.text = label;
            text.font = font;
            text.fontSize = 40; // about 4 cm tall letters
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.25f, 0.25f, 0.28f);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
        }

        private static Mesh BuildHardware(float radius, float height, int lugs)
        {
            Mesh cube = PrimitiveMesh(PrimitiveType.Cube);
            var parts = new List<CombineInstance>();

            for (int face = 0; face < 2; face++)
            {
                float sign = face == 0 ? 1f : -1f;
                float faceY = sign * height * 0.5f;

                for (int i = 0; i < lugs; i++)
                {
                    float angle = 360f * i / lugs;
                    Quaternion rotation = Quaternion.Euler(0f, -angle, 0f);
                    Vector3 outward = rotation * Vector3.right;

                    // A lug on the shell near the hoop, and a rod from it up to the hoop.
                    parts.Add(new CombineInstance
                    {
                        mesh = cube,
                        transform = Matrix4x4.TRS(
                            outward * (radius + 0.012f) + Vector3.up * (faceY - sign * 0.03f),
                            rotation, new Vector3(0.012f, 0.04f, 0.02f))
                    });
                    parts.Add(new CombineInstance
                    {
                        mesh = cube,
                        transform = Matrix4x4.TRS(
                            outward * (radius + 0.008f) + Vector3.up * (faceY + sign * 0.005f),
                            rotation, new Vector3(0.006f, 0.03f, 0.006f))
                    });
                }
            }

            var combined = new Mesh { name = "Hardware" };
            combined.CombineMeshes(parts.ToArray(), true, true);
            return combined;
        }

        private static Mesh PrimitiveMesh(PrimitiveType type)
        {
            GameObject temp = GameObject.CreatePrimitive(type);
            Mesh mesh = temp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(temp);
            return mesh;
        }

        private static GameObject AddMeshObject(
            Transform parent, string name, Mesh mesh, Material material, Vector3 localPosition, Quaternion localRotation)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>Saves a generated mesh as an asset so the scene keeps a reference to it.</summary>
        internal static Mesh SaveMesh(Mesh mesh, string name)
        {
            if (!AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.CreateFolder("Assets/Drumset", "Meshes");

            string path = MeshFolder + "/" + name + ".asset";
            AssetDatabase.DeleteAsset(path);
            mesh.name = name;
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static void ApplyTexture(Material material, Texture2D texture)
        {
            if (texture == null) return;

            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            EditorUtility.SetDirty(material);
        }

        /// <summary>An off-white head with a faint ring and a little grain, generated once and kept as a PNG.</summary>
        internal static Texture2D HeadTexture()
        {
            const string path = TextureFolder + "/DrumHead.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;

            if (!AssetDatabase.IsValidFolder(TextureFolder)) AssetDatabase.CreateFolder("Assets/Drumset", "Textures");

            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var random = new System.Random(7);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - (size - 1) * 0.5f) / (size * 0.5f);
                    float dy = (y - (size - 1) * 0.5f) / (size * 0.5f);
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    float grain = random.Next(-6, 7) / 255f;
                    var color = new Color(0.92f + grain, 0.92f + grain, 0.9f + grain, 1f);
                    if (Mathf.Abs(r - 0.82f) < 2f / (size * 0.5f)) color = new Color(0.45f, 0.45f, 0.45f, 1f);
                    pixels[y * size + x] = color;
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();

            File.WriteAllBytes(Application.dataPath + "/Drumset/Textures/DrumHead.png", texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---------------------------------------------------------------- cymbals

        /// <summary>
        /// Swaps a cymbal's flat disc for a shaped one: a bell dome and a drooping bow with real thickness,
        /// on a spindle with a felt. The pad keeps its 6 cm collider (so fast swings cannot skip it) and gets a
        /// small solid collider on the bell. The bow is placed so a stick stopped by the collider looks as if
        /// it rests on the cymbal.
        /// </summary>
        public static void AddCymbal(DrumPad pad, float diameter, float height)
        {
            var renderer = pad.GetComponent<MeshRenderer>();
            if (renderer != null) renderer.enabled = false;

            const float bellHeight = CymbalBellHeight;
            const float droop = CymbalDroop;
            const float thickness = CymbalThickness;
            float radius = diameter * 0.5f;
            float bellRadius = pad.Piece == DrumPiece.Ride ? 0.05f : pad.Piece == DrumPiece.HiHat ? 0.035f : 0.04f;
            float originY = height * 0.5f + droop * 0.3f; // the middle of the bow sits at the collider's top

            var container = new GameObject("Details").transform;
            container.SetParent(pad.transform, false);
            container.localScale = new Vector3(1f / diameter, 2f / height, 1f / diameter);

            Mesh mesh = SaveMesh(
                MeshFactory.Cymbal(radius, bellRadius, bellHeight, droop, thickness), "Cymbal_" + pad.Piece);
            AddMeshObject(container, "Cymbal", mesh, Brass, new Vector3(0f, originY, 0f), Quaternion.identity);

            // A solid bell: the flat collider alone would let a stick sink into the dome.
            var bell = new GameObject("Bell Collider");
            bell.transform.SetParent(container, false);
            bell.layer = pad.gameObject.layer;
            var sphere = bell.AddComponent<SphereCollider>();
            sphere.radius = bellRadius * 1.05f;
            sphere.sharedMaterial = DrumsetSceneBuilder.PhysicsMaterialFor("DrumHead", 0.1f, 0.4f);
            bell.transform.localPosition = new Vector3(0f, originY + bellHeight - sphere.radius, 0f);

            // The spindle up from the boom, and a felt on top of the bell.
            Material chrome = Chrome;
            float bellTop = originY + bellHeight;
            Pole(container, "Spindle", new Vector3(0f, -0.04f, 0f), new Vector3(0f, bellTop + 0.012f, 0f), 0.005f, chrome);
            Material felt = DrumsetSceneBuilder.MaterialFor("Felt", new Color(0.12f, 0.12f, 0.13f));
            Pole(container, "Felt", new Vector3(0f, bellTop, 0f), new Vector3(0f, bellTop + 0.008f, 0f), 0.02f, felt);
        }

        // ---------------------------------------------------------------- parts

        /// <summary>Three legs from a hub above the floor point out to the floor, 120 degrees apart.</summary>
        private static void Tripod(
            Transform parent, string name, Vector3 floorPoint, float hubHeight, float spread, float radius,
            float yawDegrees, Material material)
        {
            var hub = new Vector3(floorPoint.x, hubHeight, floorPoint.z);
            for (int i = 0; i < 3; i++)
            {
                float angle = Mathf.Deg2Rad * (yawDegrees + 120f * i);
                var foot = new Vector3(
                    floorPoint.x + Mathf.Cos(angle) * spread, FloorY, floorPoint.z + Mathf.Sin(angle) * spread);
                Pole(parent, name, hub, foot, radius, material);
            }
        }

        internal static GameObject Pole(
            Transform parent, string name, Vector3 from, Vector3 to, float radius, Material material)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);

            PoleTransform pole = PoleMath.Between(from, to, radius);
            go.transform.localPosition = pole.Position;
            go.transform.localRotation = pole.Rotation;
            go.transform.localScale = pole.Scale;
            go.GetComponent<Renderer>().sharedMaterial = material;

            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }
    }
}

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Drumset.EditorTools
{
    /// <summary>
    /// Adds the phone controller server and one PhoneHand per hand to a scene that already has the kit.
    /// The simulator-seat build calls it; the menu item adds it to an existing scene. It is never added
    /// by the headset build.
    /// </summary>
    public static class PhoneRigBuilder
    {
        private const string ObjectName = "Phone Controllers";

        [MenuItem("Tools/Drumset/Add Phone Controllers")]
        public static void AddToScene()
        {
            Add();
        }

        /// <summary>Returns true when the phone controllers were added.</summary>
        public static bool Add()
        {
            GameObject existing = GameObject.Find(ObjectName);
            if (existing != null)
            {
                // After the rig was deleted and rebuilt, the old phone hands point at controllers that are
                // gone. Replace them; keep a rig that still works.
                bool orphaned = true;
                foreach (PhoneHand phoneHand in existing.GetComponents<PhoneHand>())
                {
                    if (!phoneHand.IsOrphaned) orphaned = false;
                }

                if (!orphaned)
                {
                    EditorUtility.DisplayDialog("Drumset", "This scene already has '" + ObjectName + "'.", "OK");
                    return false;
                }

                Undo.DestroyObjectImmediate(existing);
            }

            StickGrabber[] grabbers = Object.FindObjectsByType<StickGrabber>(FindObjectsSortMode.None);
            if (grabbers.Length == 0)
            {
                EditorUtility.DisplayDialog(
                    "Drumset",
                    "No hands found. Build the scene first (Tools > Drumset > Build Scene (Simulator seat)).",
                    "OK");
                return false;
            }

            var root = new GameObject(ObjectName);
            Undo.RegisterCreatedObjectUndo(root, "Add Phone Controllers");
            PhoneServer server = root.AddComponent<PhoneServer>();
            foreach (StickGrabber grabber in grabbers)
            {
                root.AddComponent<PhoneHand>().Configure(grabber.Hand, grabber.transform, server);
            }

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            return true;
        }
    }
}

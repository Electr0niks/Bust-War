using BustWars.Game.Bust;
using UnityEditor;
using UnityEngine;

namespace BustWars.Editor
{
    /// <summary>
    /// M6: Bustus (GDD section 11.1, mockup docs/art/empire_bust.png): square jaw, huge nose, laurels, toga.
    /// Looks only: the hit zones are the colliders made by <see cref="PropBuilder"/>. The model looks along +Z;
    /// moving face parts are separate objects driven by <see cref="BustusFace"/>.
    /// </summary>
    public static class BustusBuilder
    {
        /// <summary>What is seen of a bust, without its colliders and scripts (main menu, icon).</summary>
        public static void CopyLook(GameObject bust, Transform parent)
        {
            foreach (MeshRenderer source in bust.GetComponentsInChildren<MeshRenderer>())
            {
                var part = new GameObject(source.name);
                part.transform.SetParent(parent, false);
                part.transform.localPosition = bust.transform.InverseTransformPoint(source.transform.position);
                part.transform.localRotation = Quaternion.Inverse(bust.transform.rotation) * source.transform.rotation;
                part.transform.localScale = source.transform.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
                part.AddComponent<MeshRenderer>().sharedMaterials = source.sharedMaterials;
            }
        }

        public static void AddModel(GameObject bust, Material marble, Material team, string teamName, float yawDeg)
        {
            Material shade = GreyboxKit.GetMaterial("Bustus_Shade", new Color(0.84f, 0.83f, 0.82f));
            Material dark = GreyboxKit.GetMaterial("Bustus_Mouth", new Color(0.2f, 0.16f, 0.18f));
            Material white = GreyboxKit.GetMaterial("Eye_White", Color.white);
            Material black = GreyboxKit.GetMaterial("Eye_Pupil", new Color(0.05f, 0.05f, 0.06f));
            Material sweatMat = GreyboxKit.GetMaterial("Bustus_Sweat", new Color(0.45f, 0.78f, 1f));
            Material glow = GreyboxKit.GetMaterial("Bustus_Cracks", new Color(0.9f, 0.35f, 0.1f));
            glow.SetColor("_EmissionColor", new Color(2.2f, 0.8f, 0.2f)); // above 1: the bloom catches it
            EditorUtility.SetDirty(glow);
            string id = "Bustus_" + teamName + "_";

            var model = new GameObject("Model").transform;
            model.SetParent(bust.transform, false);
            model.localRotation = Quaternion.Euler(0f, yawDeg, 0f);

            // Chest, as wide as the "shoulders" hit zone, with the team's toga thrown over one shoulder.
            new LowPolyModel()
                .Frustum(marble, new Vector3(0f, 0.75f, 0f), 1.8f, 1.5f, 1.5f, 8, default, new Vector3(1f, 1f, 0.92f))
                .Frustum(marble, new Vector3(0f, 1.56f, 0f), 1.5f, 0.75f, 0.16f, 8, default, new Vector3(1f, 1f, 0.92f))
                .Ball(marble, new Vector3(1.3f, 1.2f, 0f), new Vector3(0.5f, 0.45f, 0.7f))
                .Box(team, new Vector3(-0.2f, 0.78f, 0f), new Vector3(0.75f, 1.75f, 3.2f), new Vector3(0f, 0f, 28f), 0.12f)
                .Ball(team, new Vector3(-0.95f, 1.22f, 0f), new Vector3(0.8f, 0.58f, 1.1f))
                .Frustum(marble, new Vector3(0f, 1.85f, 0f), 0.55f, 0.45f, 0.6f, 7)
                .Build(model, "Torso", id + "Torso");

            // Head: pivot in the middle of the "head" hit zone, chin up.
            var head = new GameObject("Head").transform;
            head.SetParent(model, false);
            head.localPosition = new Vector3(0f, 2.75f, 0f);
            head.localRotation = Quaternion.Euler(-7f, 0f, 0f);

            LowPolyModel skull = AddSkull(new LowPolyModel(), marble, shade, team, teamName == "Orange");
            skull.Build(head, "Skull", id + "Skull");

            Renderer chin = new LowPolyModel()
                .Box(marble, Vector3.zero, new Vector3(0.85f, 0.36f, 0.42f), default, 0.08f)
                .Build(head, "Chin", "Bustus_Chin", new Vector3(0f, -0.82f, 0.72f));
            Renderer nose = new LowPolyModel()
                .Frustum(marble, new Vector3(0f, 0f, 0.36f), 0.38f, 0.13f, 0.95f, 4, new Vector3(116f, 0f, 0f), new Vector3(0.85f, 1f, 1.1f))
                .Build(head, "Nose", "Bustus_Nose", new Vector3(0f, 0.02f, 0.62f));
            Renderer mouth = new LowPolyModel()
                .Box(dark, new Vector3(0f, -0.5f, 0f), new Vector3(1f, 1f, 0.12f), default, 0.02f) // unit size, hung from its top edge
                .Build(head, "Mouth", "Bustus_Mouth", new Vector3(0f, -0.42f, 0.71f));

            mouth.transform.localScale = new Vector3(0.55f, 0.07f, 1f); // closed until BustusFace drives it

            var eyes = new Object[2];
            var lids = new Object[2];
            var brows = new Object[2];
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                string s = i == 0 ? "_L" : "_R";
                Renderer eye = new LowPolyModel()
                    .Ball(white, Vector3.zero, Vector3.one * 0.19f, 10, 6)
                    .Frustum(team, new Vector3(0f, 0f, 0.175f), 0.115f, 0.095f, 0.05f, 10, new Vector3(90f, 0f, 0f))
                    .Frustum(black, new Vector3(0f, 0f, 0.2f), 0.06f, 0.05f, 0.03f, 8, new Vector3(90f, 0f, 0f))
                    .Build(head, "Eye" + s, id + "Eye", new Vector3(side * 0.34f, 0.24f, 0.62f));
                Renderer lid = new LowPolyModel()
                    .Box(shade, new Vector3(0f, -0.5f, 0f), new Vector3(0.44f, 1f, 0.3f), default, 0.03f) // scaled down as it opens
                    .Build(head, "Lid" + s, "Bustus_Lid", new Vector3(side * 0.34f, 0.45f, 0.72f));
                Renderer brow = new LowPolyModel()
                    .Box(shade, Vector3.zero, new Vector3(0.5f, 0.13f, 0.22f), default, 0.03f)
                    .Build(head, "Brow" + s, "Bustus_Brow", new Vector3(side * 0.34f, 0.5f, 0.74f));
                lid.transform.localScale = new Vector3(1f, 0.18f, 1f);
                eyes[i] = eye.transform;
                lids[i] = lid.transform;
                brows[i] = brow.transform;
            }

            var drops = new Object[4];
            for (int i = 0; i < drops.Length; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                drops[i] = new LowPolyModel()
                    .Ball(sweatMat, Vector3.zero, new Vector3(0.07f, 0.07f, 0.05f), 6, 4)
                    .Frustum(sweatMat, new Vector3(0f, 0.09f, 0f), 0.055f, 0f, 0.12f, 6)
                    .Build(head, "Sweat_" + i, "Bustus_Sweat", new Vector3(side * (i < 2 ? 0.56f : 0.12f), 0.55f, 0.7f)).transform;
                ((Transform)drops[i]).gameObject.SetActive(false);
            }

            // Glowing cracks, in sudden death.
            GameObject cracks = new LowPolyModel()
                .Box(glow, new Vector3(0.75f, 0.5f, 1.45f), new Vector3(0.06f, 0.5f, 0.12f), new Vector3(0f, 15f, 25f), 0.01f)
                .Box(glow, new Vector3(0.78f, 0.9f, 1.36f), new Vector3(0.06f, 0.45f, 0.12f), new Vector3(0f, 15f, -30f), 0.01f)
                .Box(glow, new Vector3(0.98f, 0.72f, 1.3f), new Vector3(0.05f, 0.35f, 0.12f), new Vector3(0f, 25f, 70f), 0.01f)
                .Box(glow, new Vector3(-1.05f, 0.4f, 1.3f), new Vector3(0.05f, 0.5f, 0.12f), new Vector3(0f, -25f, 15f), 0.01f)
                .Box(glow, new Vector3(1.55f, 0.6f, 0.4f), new Vector3(0.12f, 0.6f, 0.05f), new Vector3(20f, 0f, 0f), 0.01f)
                .Box(glow, new Vector3(-1.6f, 0.6f, -0.3f), new Vector3(0.12f, 0.6f, 0.05f), new Vector3(-25f, 0f, 0f), 0.01f)
                .Build(model, "Cracks", "Bustus_Cracks").gameObject;
            cracks.SetActive(false);

            // What is left of the torso after the fall (the head stays whole, it is funnier).
            var pieces = new GameObject("Pieces").transform;
            pieces.SetParent(model, false);
            new LowPolyModel().Box(marble, Vector3.zero, new Vector3(1.5f, 1.1f, 1.5f), new Vector3(0f, 20f, 8f), 0.3f)
                .Build(pieces, "Piece_0", "Bustus_Piece_0", new Vector3(0.9f, 0.7f, 0.3f));
            new LowPolyModel().Box(marble, Vector3.zero, new Vector3(1.2f, 1.3f, 1.1f), new Vector3(10f, 45f, 0f), 0.35f)
                .Build(pieces, "Piece_1", "Bustus_Piece_1", new Vector3(-0.2f, 0.6f, -0.8f));
            new LowPolyModel().Box(team, Vector3.zero, new Vector3(0.8f, 1.6f, 1.4f), new Vector3(0f, 0f, 28f), 0.15f)
                .Build(pieces, "Piece_2", id + "Piece_2", new Vector3(-0.9f, 0.9f, 0.5f));
            new LowPolyModel().Frustum(marble, Vector3.zero, 0.55f, 0.45f, 0.6f, 7)
                .Build(pieces, "Piece_3", "Bustus_Piece_3", new Vector3(0f, 1.85f, 0f));
            pieces.gameObject.SetActive(false);

            var face = bust.AddComponent<BustusFace>();
            GreyboxKit.SetRef(face, "head", head);
            GreyboxKit.SetRef(face, "nose", nose.transform);
            GreyboxKit.SetRef(face, "mouth", mouth.transform);
            GreyboxKit.SetRef(face, "chin", chin.transform);
            GreyboxKit.SetRef(face, "cracks", cracks);
            var so = new SerializedObject(face);
            SetArray(so.FindProperty("eyes"), eyes);
            SetArray(so.FindProperty("lids"), lids);
            SetArray(so.FindProperty("brows"), brows);
            SetArray(so.FindProperty("sweat"), drops);
            so.ApplyModifiedPropertiesWithoutUndo();

            var shatter = bust.AddComponent<BustusShatter>();
            GreyboxKit.SetRef(shatter, "model", model);
            GreyboxKit.SetRef(shatter, "head", head);
            GreyboxKit.SetRef(shatter, "pieces", pieces);
        }

        /// <summary>
        /// Skull, jaw, ears and laurels, shared with his statues (DecorBuilder). Blue wears pointed leaves, orange
        /// broad blunt ones: the teams differ by more than their color (docs/QUALITY.md, section 7).
        /// </summary>
        public static LowPolyModel AddSkull(LowPolyModel skull, Material stone, Material shade, Material laurel, bool broadLeaves = false)
        {
            skull
                .Box(stone, new Vector3(0f, 0.2f, 0f), new Vector3(1.3f, 1.35f, 1.35f), default, 0.14f)
                .Box(stone, new Vector3(0f, -0.55f, 0.1f), new Vector3(1.6f, 0.72f, 1.25f), default, 0.12f)
                .Box(shade, new Vector3(0.7f, 0.1f, -0.05f), new Vector3(0.16f, 0.4f, 0.3f))
                .Box(shade, new Vector3(-0.7f, 0.1f, -0.05f), new Vector3(0.16f, 0.4f, 0.3f));
            const int leaves = 16;
            for (int i = 0; i < leaves; i++)
            {
                float a = (i + 0.5f) / leaves * 360f;
                if (Mathf.Abs(Mathf.DeltaAngle(a, 0f)) < 20f) continue; // the wreath is open at the front
                Vector3 around = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                var at = new Vector3(around.x * 0.8f, 0.78f + 0.05f * (i % 2), around.z * 0.82f);
                var turn = new Vector3(62f, a + 35f, 0f);
                if (broadLeaves) skull.Frustum(laurel, at, 0.07f, 0.2f, 0.36f, 6, turn, new Vector3(1f, 1f, 0.45f));
                else skull.Frustum(laurel, at, 0.16f, 0f, 0.5f, 3, turn);
            }
            return skull;
        }

        private static void SetArray(SerializedProperty array, Object[] values)
        {
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}

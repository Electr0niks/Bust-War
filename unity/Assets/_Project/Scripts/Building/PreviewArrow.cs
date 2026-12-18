using BustWars.Core.Building;
using BustWars.Core.Config;
using UnityEngine;

namespace BustWars.Game.Building
{
    /// <summary>
    /// On the building preview of a piece that acts along its facing (fan, slippery floor, trampoline: GDD
    /// section 9), an arrow shows which way it will push. It turns with the preview when R is pressed.
    /// </summary>
    public static class PreviewArrow
    {
        public const string PartName = "DirectionArrow";

        /// <summary>True for the pieces whose effect has a direction.</summary>
        public static bool Needed(StructureKind kind) =>
            kind == StructureKind.Fan || kind == StructureKind.SlipperyFloor || kind == StructureKind.Trampoline;

        /// <summary>Adds the arrow under the preview root. bounds: the piece in local space.</summary>
        public static void Build(Transform root, StructureKind kind, Bounds bounds, DefensesConfig cfg, float lengthM, float widthM)
        {
            var arrow = new GameObject(PartName).transform;
            arrow.SetParent(root, false);
            float length = lengthM;
            switch (kind)
            {
                case StructureKind.Fan: // along the floor, from the front face, as far as it blows
                    arrow.localPosition = new Vector3(bounds.center.x, bounds.min.y + 0.05f, bounds.max.z + 0.15f);
                    length = Mathf.Max(lengthM, cfg.fanRangeM - 0.15f);
                    break;
                case StructureKind.SlipperyFloor: // flat on top, across the piece
                    arrow.localPosition = new Vector3(bounds.center.x, bounds.max.y + 0.03f, bounds.min.z + 0.1f);
                    length = Mathf.Max(0.5f, bounds.size.z - 0.2f);
                    break;
                default: // trampoline: up from the top, at the launch angle
                    arrow.localPosition = new Vector3(bounds.center.x, bounds.max.y + 0.05f, bounds.center.z);
                    arrow.localRotation = Quaternion.Euler(-cfg.trampolineAngleDeg, 0f, 0f);
                    break;
            }
            float head = Mathf.Min(length * 0.35f, widthM * 4f);
            Part(arrow, new Vector3(0f, 0f, (length - head * 0.5f) * 0.5f), new Vector3(widthM, widthM * 0.4f, length - head * 0.5f), Quaternion.identity);
            foreach (float side in new[] { -1f, 1f })
            {
                Quaternion turn = Quaternion.Euler(0f, side * 35f, 0f);
                Vector3 tip = new Vector3(0f, 0f, length);
                Part(arrow, tip - turn * new Vector3(0f, 0f, head * 0.5f), new Vector3(widthM, widthM * 0.4f, head), turn);
            }
        }

        private static void Part(Transform arrow, Vector3 center, Vector3 size, Quaternion rotation)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(part.GetComponent<Collider>());
            part.name = PartName;
            part.transform.SetParent(arrow, false);
            part.transform.localPosition = center;
            part.transform.localRotation = rotation;
            part.transform.localScale = size;
            part.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}

using BustWars.Game.Audio;
using BustWars.Game.Feel;
using UnityEngine;

namespace BustWars.Game.Building
{
    /// <summary>
    /// M4: a slippery floor (GDD section 9). The slide itself is in the movement simulation (DefenseField);
    /// this shows the way it pushes (light chevrons on top) and plays the slide when an enemy steps on it.
    /// </summary>
    [RequireComponent(typeof(Structure))]
    public sealed class SlipperyFloor : MonoBehaviour
    {
        [SerializeField] private Material chevronMaterial;

        private void Start()
        {
            var piece = GetComponent<Structure>();
            if (piece.Visual == null) return;
            float top = piece.Visual.GetComponentInChildren<Renderer>().bounds.max.y - transform.position.y + 0.005f;
            for (int i = 0; i < 2; i++)
            {
                float z = -0.35f + i * 0.7f;
                Chevron(piece.Visual, new Vector3(-0.25f, top, z), 45f);
                Chevron(piece.Visual, new Vector3(0.25f, top, z), -45f);
            }
        }

        // One arm of a ">" pointing along +Z (the push).
        private void Chevron(Transform parent, Vector3 at, float yaw)
        {
            var arm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(arm.GetComponent<Collider>());
            arm.name = "Chevron";
            arm.transform.SetParent(parent, false);
            arm.transform.localPosition = at;
            arm.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            arm.transform.localScale = new Vector3(0.12f, 0.01f, 0.7f);
            var r = arm.GetComponent<Renderer>();
            if (chevronMaterial != null) r.sharedMaterial = chevronMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>An enemy starts sliding (played where the movement is simulated: the host and that player).</summary>
        public void PlaySlide(Vector3 feet)
        {
            SfxPlayer.PlayAt(Sfx.Slip, feet, 0.7f);
            ImpactFx.Emit(Fx.Dust, feet, 6, new Color(0.75f, 0.9f, 1f, 0.7f));
        }
    }
}

using UnityEngine;

namespace BustWars.Game.Network
{
    /// <summary>
    /// Switches a player between "controlled here" (input, camera, own sounds and HUD binding on; own body
    /// hidden) and "someone else" (only the body is seen, moved by the network). The prefab is saved in the
    /// "someone else" state, so a remote player never runs local code, even for one frame.
    /// </summary>
    public sealed class PlayerRigToggle : MonoBehaviour
    {
        [SerializeField] private Behaviour[] localOnlyBehaviours = new Behaviour[0];
        [SerializeField] private GameObject[] localOnlyObjects = new GameObject[0];
        [SerializeField] private Renderer[] bodyRenderers = new Renderer[0];

        public bool IsLocal { get; private set; }

        public void SetLocal(bool local)
        {
            IsLocal = local;
            foreach (GameObject go in localOnlyObjects) if (go != null) go.SetActive(local);
            foreach (Behaviour b in localOnlyBehaviours) if (b != null) b.enabled = local;
            // Our own body only casts a shadow: it would block the first-person view.
            foreach (Renderer r in bodyRenderers)
                if (r != null) r.shadowCastingMode = local ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
            if (local) LocalPlayer.Set(gameObject);
            else LocalPlayer.Clear(gameObject);
        }

        private void OnDestroy() => LocalPlayer.Clear(gameObject);
    }
}

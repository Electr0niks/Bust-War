using BustWars.Game.Network;
using UnityEngine;

namespace BustWars.Game.UI
{
    /// <summary>
    /// Hides the whole HUD while this machine has no player (main menu, connecting): every canvas under this
    /// object is switched off and back on together. The views themselves keep running.
    /// </summary>
    [DefaultExecutionOrder(1000)] // after the views built their canvases
    public sealed class HudVisibility : MonoBehaviour
    {
        private bool? _shown;

        private void LateUpdate()
        {
            bool show = LocalPlayer.Root != null;
            if (show == _shown) return;
            _shown = show;
            foreach (Canvas canvas in GetComponentsInChildren<Canvas>(true)) canvas.enabled = show;
        }
    }
}

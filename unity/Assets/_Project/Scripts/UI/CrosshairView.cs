using BustWars.Game.Inventory;
using BustWars.Game.Network;
using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.UI
{
    /// <summary>
    /// Center dot, the charge ring that fills while a throw is charged (docs/AUDIO_VFX.md), and a hint
    /// ring when an object can be picked up under the crosshair.
    /// </summary>
    public sealed class CrosshairView : MonoBehaviour
    {
        private Image _dot;
        private Image _charge;
        private Image _pickupHint;
        private Sprite _disc;
        private Sprite _ring;
        private float _hintCheckAt;

        private void Start()
        {
            Canvas canvas = UiFactory.CreateCanvas(transform, "CrosshairCanvas", 5);
            _disc = UiFactory.RoundSprite(32, 0f);
            _ring = UiFactory.RoundSprite(128, 0.82f);
            var center = new Vector2(0.5f, 0.5f);
            _dot = UiFactory.Image(canvas.transform, "Dot", center, Vector2.zero, new Vector2(6f, 6f), new Color(1f, 1f, 1f, 0.9f), _disc);
            _pickupHint = UiFactory.Image(canvas.transform, "PickupHint", center, Vector2.zero, new Vector2(30f, 30f),
                new Color(1f, 1f, 1f, 0.5f), _ring);
            _charge = UiFactory.Image(canvas.transform, "ChargeRing", center, Vector2.zero, new Vector2(46f, 46f),
                new Color(1f, 0.8f, 0.25f, 0.95f), _ring);
            _charge.type = Image.Type.Filled;
            _charge.fillMethod = Image.FillMethod.Radial360;
            _charge.fillOrigin = (int)Image.Origin360.Top;
            _charge.fillClockwise = true;
        }

        private void OnDestroy()
        {
            if (_disc != null) { Destroy(_disc.texture); Destroy(_disc); }
            if (_ring != null) { Destroy(_ring.texture); Destroy(_ring); }
        }

        private void Update()
        {
            ItemThrower thrower = LocalPlayer.Thrower;
            PlayerInventoryHolder holder = LocalPlayer.Holder;
            _dot.enabled = thrower != null;
            if (thrower == null) { _charge.enabled = false; _pickupHint.enabled = false; return; }
            float charge = thrower.Charge01;
            _charge.enabled = charge > 0f;
            _charge.fillAmount = charge;
            _charge.color = charge >= 1f ? new Color(1f, 0.45f, 0.2f, 1f) : new Color(1f, 0.8f, 0.25f, 0.95f);

            // The raycast for the hint runs 10 times a second, not every frame.
            if (Time.unscaledTime >= _hintCheckAt)
            {
                _hintCheckAt = Time.unscaledTime + 0.1f;
                _pickupHint.enabled = charge <= 0f && holder.ItemUnderCrosshair() != null;
            }
        }
    }
}

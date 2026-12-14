using UnityEngine;

namespace BustWars.Game.Inventory
{
    /// <summary>
    /// Pickup feedback (docs/AUDIO_VFX.md): the object flies to the camera while shrinking, then disappears.
    /// The item stops being physical at once, so it can never be picked up twice.
    /// </summary>
    public sealed class PickupFlight : MonoBehaviour
    {
        private const float DurationSec = 0.15f;

        private Transform _target;
        private Vector3 _from;
        private Vector3 _scale;
        private float _t;

        public static void Begin(WorldItem item, Transform target)
        {
            item.enabled = false;
            item.Body.isKinematic = true;
            foreach (Collider c in item.GetComponentsInChildren<Collider>()) c.enabled = false;
            var flight = item.gameObject.AddComponent<PickupFlight>();
            flight._target = target;
            flight._from = item.transform.position;
            flight._scale = item.transform.localScale;
        }

        private void Update()
        {
            _t += Time.deltaTime / DurationSec;
            if (_t >= 1f || _target == null)
            {
                Destroy(gameObject);
                return;
            }
            Vector3 end = _target.position + _target.forward * 0.4f - _target.up * 0.3f;
            transform.position = Vector3.Lerp(_from, end, _t * _t);
            transform.localScale = _scale * (1f - _t);
        }
    }
}

using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.Ambient
{
    /// <summary>One bird: its wings, and the list of those in the air (Bustus looks at them). Moved by its flock or its perch.</summary>
    [NoAutoStaticsCleanup] // Reset by ResetStatics below.
    public sealed class Bird : MonoBehaviour
    {
        [SerializeField] private Transform leftWing;
        [SerializeField] private Transform rightWing;
        [SerializeField] private float flapDeg = 38f;
        [SerializeField] private float foldDeg = 82f;

        private static readonly List<Bird> Flying = new List<Bird>();

        private bool _flies;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Flying.Clear();

        /// <summary>The closest bird in the air within range, or null.</summary>
        public static Transform NearestFlying(Vector3 from, float range)
        {
            Transform nearest = null;
            float best = range * range;
            for (int i = 0; i < Flying.Count; i++)
            {
                float d = (Flying[i].transform.position - from).sqrMagnitude;
                if (d < best) { best = d; nearest = Flying[i].transform; }
            }
            return nearest;
        }

        private void OnDisable() => SetFlying(false);

        /// <summary>Wings beating: phase in turns, strength 0 (gliding) to 1.</summary>
        public void Flap(float phase, float strength)
        {
            SetFlying(true);
            float up = 8f + Mathf.Sin(phase * Mathf.PI * 2f) * flapDeg * strength;
            leftWing.localRotation = Quaternion.Euler(0f, 0f, -up);
            rightWing.localRotation = Quaternion.Euler(0f, 0f, up);
        }

        /// <summary>Wings along the body, standing.</summary>
        public void Fold()
        {
            SetFlying(false);
            leftWing.localRotation = Quaternion.Euler(0f, -foldDeg, 0f);
            rightWing.localRotation = Quaternion.Euler(0f, foldDeg, 0f);
        }

        private void SetFlying(bool flies)
        {
            if (_flies == flies) return;
            _flies = flies;
            if (flies) Flying.Add(this);
            else Flying.Remove(this);
        }
    }
}

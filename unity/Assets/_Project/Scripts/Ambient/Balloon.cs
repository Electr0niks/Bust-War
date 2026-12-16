using BustWars.Game.Match;
using UnityEngine;

namespace BustWars.Game.Ambient
{
    /// <summary>A hot air balloon with the face of Bustus, slowly going around the map, far away. The storm chases it.</summary>
    public sealed class Balloon : MonoBehaviour
    {
        [SerializeField] private Transform flame;
        [SerializeField] private float radiusM = 92f;
        [SerializeField] private float stormRadiusM = 280f;
        [SerializeField] private float heightM = 30f;
        [SerializeField] private float bobM = 3f;
        [SerializeField] private float degPerSec = 0.8f;
        [SerializeField] private float startDeg = 35f;

        private void Update()
        {
            float a = (startDeg + Time.time * degPerSec) * Mathf.Deg2Rad;
            float away = Mathf.SmoothStep(0f, 1f, PhaseAmbience.MoodNow - 1f);
            float r = Mathf.Lerp(radiusM, stormRadiusM, away);
            float climb = Time.time * 0.21f;
            transform.position = new Vector3(Mathf.Sin(a) * r, heightM + Mathf.Sin(climb) * bobM, Mathf.Cos(a) * r);
            // He looks at the battle from above, swinging a little.
            float yaw = a * Mathf.Rad2Deg + 180f + Mathf.Sin(Time.time * 0.13f) * 25f;
            transform.rotation = Quaternion.Euler(Mathf.Sin(Time.time * 0.5f) * 2f, yaw, Mathf.Sin(Time.time * 0.37f) * 3f);
            // The burner fires while it climbs.
            float burn = Mathf.Cos(climb) > 0.3f ? 1f + 0.25f * Mathf.Sin(Time.time * 31f) : 0f;
            flame.localScale = Vector3.one * Mathf.MoveTowards(flame.localScale.x, burn, Time.deltaTime * 6f);
        }
    }
}

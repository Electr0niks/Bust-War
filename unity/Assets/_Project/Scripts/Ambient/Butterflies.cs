using BustWars.Game.Match;
using UnityEngine;

namespace BustWars.Game.Ambient
{
    /// <summary>Butterflies wandering over the flowers in daylight; only those near the camera are shown.</summary>
    public sealed class Butterflies : MonoBehaviour
    {
        [Tooltip("One per color: first child left wing, second right.")]
        [SerializeField] private Transform[] templates = new Transform[0];
        [SerializeField] private Vector3[] gardens = new Vector3[0];
        [SerializeField] private float roamM = 1.8f;
        [SerializeField] private float seenWithinM = 28f;

        private Transform[] _all;

        private void Start()
        {
            _all = new Transform[gardens.Length];
            for (int i = 0; i < _all.Length; i++) _all[i] = Instantiate(templates[i % templates.Length], gardens[i], Quaternion.identity, transform);
        }

        private void Update()
        {
            Transform view = Viewpoint.Current;
            bool day = PhaseAmbience.MoodNow < 0.6f;
            for (int i = 0; i < _all.Length; i++)
            {
                Transform b = _all[i];
                bool show = day && view != null && (view.position - gardens[i]).sqrMagnitude < seenWithinM * seenWithinM;
                if (b.gameObject.activeSelf != show) b.gameObject.SetActive(show);
                if (!show) continue;
                float t = Time.time * 0.55f + i * 13.7f;
                Vector3 at = gardens[i] + new Vector3(Mathf.Sin(t) + 0.5f * Mathf.Sin(t * 2.3f), 0f, Mathf.Cos(t * 0.8f) + 0.5f * Mathf.Sin(t * 1.9f)) * (roamM * 0.7f);
                at.y += 0.65f + 0.3f * Mathf.Sin(t * 1.7f) + 0.06f * Mathf.Sin(Time.time * 9f + i);
                Vector3 step = at - b.position;
                step.y = 0f;
                if (step.sqrMagnitude > 1e-7f) b.rotation = Quaternion.Slerp(b.rotation, Quaternion.LookRotation(step), 1f - Mathf.Exp(-Time.deltaTime * 6f));
                b.position = at;
                float open = 12f + 62f * Mathf.Abs(Mathf.Sin(Time.time * 13f + i * 2f));
                b.GetChild(0).localRotation = Quaternion.Euler(0f, 0f, -open);
                b.GetChild(1).localRotation = Quaternion.Euler(0f, 0f, open);
            }
        }
    }
}

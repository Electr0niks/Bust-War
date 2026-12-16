using BustWars.Game.Audio;
using BustWars.Game.Match;
using UnityEngine;

namespace BustWars.Game.Ambient
{
    /// <summary>Torches of the gates and columns: lit one after the other as the sun goes down, bent by the storm.</summary>
    public sealed class Torches : MonoBehaviour
    {
        [SerializeField] private Transform[] flames = new Transform[0];
        [SerializeField] private float firstAtMood = 0.3f;
        [SerializeField] private float lastAtMood = 0.8f;
        [SerializeField] private float stormLeanDeg = 28f;

        private float[] _lit;

        private void Start()
        {
            _lit = new float[flames.Length];
            foreach (Transform flame in flames) flame.gameObject.SetActive(false);
        }

        private void Update()
        {
            float mood = PhaseAmbience.MoodNow;
            float wind = Mathf.Clamp01(mood - 1f);
            for (int i = 0; i < flames.Length; i++)
            {
                bool burns = mood > Mathf.Lerp(firstAtMood, lastAtMood, (float)i / flames.Length);
                if (!burns && _lit[i] <= 0f) continue;
                if (_lit[i] <= 0f)
                {
                    flames[i].gameObject.SetActive(true);
                    SfxPlayer.PlayAt(Sfx.TorchLight, flames[i].position, 0.5f);
                }
                _lit[i] = Mathf.MoveTowards(_lit[i], burns ? 1f : 0f, Time.deltaTime * 2.5f);
                if (_lit[i] <= 0f) { flames[i].gameObject.SetActive(false); continue; }
                float t = Time.time * 9f + i * 5.3f;
                float dance = Mathf.Sin(t) * 0.1f + Mathf.Sin(t * 2.3f) * 0.07f;
                flames[i].localScale = new Vector3(1f - dance * 0.6f, 1f + dance * 1.6f, 1f - dance * 0.6f) * _lit[i];
                float lean = -stormLeanDeg * wind * (0.8f + dance);
                flames[i].localRotation = Quaternion.Euler(Mathf.Sin(t * 0.7f) * 6f, 0f, lean + Mathf.Sin(t * 0.9f) * 5f);
            }
        }
    }
}

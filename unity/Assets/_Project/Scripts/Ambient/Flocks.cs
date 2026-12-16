using BustWars.Game.Audio;
using BustWars.Game.Match;
using UnityEngine;

namespace BustWars.Game.Ambient
{
    /// <summary>
    /// Birds crossing the sky in a V, beside and above the map (never at the height of a player). More of them go
    /// home at sunset, none leaves in the storm. Only for show, on each machine.
    /// </summary>
    public sealed class Flocks : MonoBehaviour
    {
        [SerializeField] private Bird birdTemplate;
        [SerializeField] private int flockCount = 2;
        [SerializeField] private int birdsPerFlock = 7;
        [SerializeField] private float birdScale = 4f;
        [SerializeField] private float speed = 10f;
        [SerializeField] private float halfPathM = 170f;
        [SerializeField] private Vector2 besideM = new Vector2(30f, 75f);
        [SerializeField] private Vector2 heightM = new Vector2(24f, 42f);
        [SerializeField] private Vector2 pauseSec = new Vector2(14f, 40f);
        [SerializeField] private float sunsetPauseFactor = 0.35f;
        [SerializeField] private float spacingM = 4.2f;
        [SerializeField] private float cryDistanceM = 70f;

        private sealed class Flock
        {
            public Bird[] Birds;
            public Vector3 Middle, Along;
            public float Travelled, LeavesAt, CriesAt;
            public bool InTheAir;
        }

        private Flock[] _flocks;

        private void Start()
        {
            _flocks = new Flock[flockCount];
            for (int f = 0; f < flockCount; f++)
            {
                var flock = new Flock { Birds = new Bird[birdsPerFlock], LeavesAt = Time.time + 2f + f * 12f };
                for (int i = 0; i < birdsPerFlock; i++)
                {
                    flock.Birds[i] = Instantiate(birdTemplate, transform);
                    flock.Birds[i].transform.localScale = Vector3.one * (birdScale * Random.Range(0.9f, 1.1f));
                }
                _flocks[f] = flock;
            }
        }

        private void Update()
        {
            float mood = PhaseAmbience.MoodNow;
            foreach (Flock flock in _flocks)
            {
                if (flock.InTheAir) Fly(flock, mood);
                else if (Time.time >= flock.LeavesAt && mood < 1.2f) Leave(flock);
            }
        }

        private void Leave(Flock flock)
        {
            Vector3 along = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            Vector3 beside = Vector3.Cross(Vector3.up, along) * (Random.Range(besideM.x, besideM.y) * (Random.value < 0.5f ? -1f : 1f));
            flock.Along = along;
            flock.Middle = beside + Vector3.up * Random.Range(heightM.x, heightM.y);
            flock.Travelled = -halfPathM;
            flock.CriesAt = Time.time + halfPathM / speed * Random.Range(0.6f, 1f);
            flock.InTheAir = true;
            foreach (Bird bird in flock.Birds)
            {
                bird.transform.rotation = Quaternion.LookRotation(along);
                bird.gameObject.SetActive(true);
            }
        }

        private void Fly(Flock flock, float mood)
        {
            flock.Travelled += speed * Time.deltaTime;
            Vector3 right = Vector3.Cross(Vector3.up, flock.Along);
            Vector3 head = flock.Middle + flock.Along * flock.Travelled;
            for (int i = 0; i < flock.Birds.Length; i++)
            {
                int row = (i + 1) / 2;
                float side = i % 2 == 0 ? 1f : -1f;
                float t = Time.time + i * 1.7f;
                Vector3 place = right * (side * row * spacingM) - flock.Along * (row * spacingM * 0.9f);
                place += new Vector3(Mathf.Sin(t * 0.7f), Mathf.Sin(t * 0.9f) * 0.7f, Mathf.Cos(t * 0.6f)) * 0.5f;
                flock.Birds[i].transform.position = head + place;
                // A few strokes, then a glide.
                flock.Birds[i].Flap(t * 1.9f, Mathf.Clamp01(Mathf.Sin(t * 0.8f) * 2f + 0.9f));
            }
            if (Time.time >= flock.CriesAt)
            {
                flock.CriesAt = float.MaxValue;
                Transform view = Viewpoint.Current;
                if (view != null && (view.position - head).magnitude < cryDistanceM) SfxPlayer.Play2D(Sfx.BirdCry, 0.16f);
            }
            if (flock.Travelled < halfPathM) return;
            flock.InTheAir = false;
            float pause = Random.Range(pauseSec.x, pauseSec.y);
            flock.LeavesAt = Time.time + (mood > 0.3f ? pause * sunsetPauseFactor : pause);
            foreach (Bird bird in flock.Birds) bird.gameObject.SetActive(false);
        }
    }
}

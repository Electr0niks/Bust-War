using BustWars.Game.Audio;
using BustWars.Game.Match;
using BustWars.Game.Settings;
using UnityEngine;

namespace BustWars.Game.Ambient
{
    /// <summary>
    /// The storm of the sudden death (GDD section 11): lightning drawn far away with its thunder a moment later, rain
    /// that stops on roofs and walls, stronger wind in plants and cloth. Only for show, on each machine.
    /// </summary>
    public sealed class Storm : MonoBehaviour
    {
        [Header("Rain")]
        [SerializeField] private ParticleSystem drops;
        [SerializeField] private ParticleSystem splashes;
        [SerializeField] private float dropsPerSec = 1700f;
        [SerializeField] private float aroundM = 15f;
        [Tooltip("No drop falls closer to the eyes: it would be a thick bar across the screen.")]
        [SerializeField] private float clearM = 2.2f;
        [SerializeField] private float fromAboveM = 13f;
        [SerializeField] private Vector3 fall = new Vector3(5f, -26f, 2f);
        [SerializeField] private AudioSource rainSource;
        [SerializeField] private float rainVolume = 0.3f;
        [Header("Lightning")]
        [Tooltip("The trunk, then its branches.")]
        [SerializeField] private LineRenderer[] bolts = new LineRenderer[0];
        [SerializeField] private Vector2 distanceM = new Vector2(105f, 150f);
        [SerializeField] private float topM = 95f;
        [SerializeField] private float bottomM = -30f;
        [SerializeField] private float jitterM = 7f;
        [SerializeField] private float boltSec = 0.45f;
        [SerializeField] private Vector2 thunderAfterSec = new Vector2(0.4f, 1.8f);

        private struct Splash
        {
            public Vector3 At;
            public float When;
        }

        private static readonly int WindId = Shader.PropertyToID("_WindStorm");
        private readonly Splash[] _splashes = new Splash[1024];
        private readonly Vector3[] _points = new Vector3[16];
        private int _splashFirst, _splashCount;
        private float _owed, _struckAt = -10f, _thunderAt = -1f, _thunderVolume;
        private AudioClip _rainClip;
        private PhaseAmbience _sky;

        private void Start()
        {
            _rainClip = ProceduralSfx.WaterLoop(3f, 0.35f);
            rainSource.clip = _rainClip;
            rainSource.loop = true;
            _sky = PhaseAmbience.Current;
            if (_sky != null) _sky.Struck += OnStruck;
            foreach (LineRenderer bolt in bolts) bolt.enabled = false;
        }

        private void OnDestroy()
        {
            if (_sky != null) _sky.Struck -= OnStruck;
            if (_rainClip != null) Destroy(_rainClip);
            Shader.SetGlobalFloat(WindId, 0f); // the editor keeps it after Play mode
        }

        private void Update()
        {
            float strength = Mathf.Clamp01(PhaseAmbience.MoodNow - 1f);
            Shader.SetGlobalFloat(WindId, strength);
            float rain = Mathf.Clamp01(strength * 2f - 1f); // the wind first, then the rain
            rainSource.volume = rain * rainVolume * AudioLevels.Effects;
            if (rain > 0f && !rainSource.isPlaying) rainSource.Play();
            else if (rain <= 0f && rainSource.isPlaying) rainSource.Stop();
            if (rain > 0f) Rain(rain);
            ShowSplashes();
            ShowBolt();
            if (_thunderAt < 0f || Time.time < _thunderAt) return;
            _thunderAt = -1f;
            SfxPlayer.Play2D(Sfx.Thunder, _thunderVolume);
        }

        private void Rain(float rain)
        {
            Transform view = Viewpoint.Current;
            if (view == null) return;
            float rate = dropsPerSec * rain * (SettingsStore.Current.graphicsQuality == 0 ? 0.5f : 1f);
            _owed = Mathf.Min(_owed + rate * Time.deltaTime, 60f);
            float speed = fall.magnitude;
            Vector3 dir = fall / speed;
            // Drops fall slanted: start upwind, so they are around the camera at its height.
            Vector3 above = view.position - dir * (fromAboveM / -dir.y);
            float longest = fromAboveM * 2f;
            for (; _owed >= 1f; _owed -= 1f)
            {
                Vector2 spot = Random.insideUnitCircle * aroundM;
                if (spot.sqrMagnitude < clearM * clearM) continue;
                Vector3 from = above + new Vector3(spot.x, 0f, spot.y);
                // Each drop knows where it ends: dry under the temple, wet on its roof.
                float length = longest;
                if (Physics.Raycast(from, dir, out RaycastHit hit, longest, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    length = hit.distance;
                    if (hit.normal.y > 0.5f) Remember(hit.point, Time.time + length / speed);
                }
                if (length < 0.5f) continue;
                drops.Emit(new ParticleSystem.EmitParams { position = from, velocity = fall, startLifetime = length / speed }, 1);
            }
        }

        private void Remember(Vector3 at, float when)
        {
            if (_splashCount == _splashes.Length) return;
            _splashes[(_splashFirst + _splashCount++) % _splashes.Length] = new Splash { At = at, When = when };
        }

        private void ShowSplashes()
        {
            // Almost in order: drops take nearly the same time to land.
            while (_splashCount > 0 && _splashes[_splashFirst].When <= Time.time)
            {
                splashes.Emit(new ParticleSystem.EmitParams { position = _splashes[_splashFirst].At + Vector3.up * 0.03f, applyShapeToPosition = true }, 2);
                _splashFirst = (_splashFirst + 1) % _splashes.Length;
                _splashCount--;
            }
        }

        private void OnStruck()
        {
            Transform view = Viewpoint.Current;
            if (view == null) return;
            // Mostly where the player looks: no bolt is lost behind.
            float yaw = view.eulerAngles.y + Random.Range(-70f, 70f);
            float distance = Random.Range(distanceM.x, distanceM.y);
            Vector3 foot = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * distance;
            Vector3 top = foot + new Vector3(Random.Range(-18f, 18f), topM, Random.Range(-18f, 18f));
            foot.y = bottomM;
            Draw(bolts[0], top, foot, jitterM, _points.Length);
            for (int b = 1; b < bolts.Length; b++)
            {
                Vector3 start = bolts[0].GetPosition(Random.Range(3, 9));
                Vector3 aside = Quaternion.Euler(0f, yaw + (b % 2 == 0 ? 90f : -90f), 0f) * Vector3.forward;
                Draw(bolts[b], start, start + aside * Random.Range(14f, 30f) + Vector3.down * Random.Range(20f, 42f), jitterM * 0.5f, 8);
            }
            _struckAt = Time.time;
            float far = Mathf.InverseLerp(distanceM.x, distanceM.y, distance);
            _thunderAt = Time.time + Mathf.Lerp(thunderAfterSec.x, thunderAfterSec.y, far);
            _thunderVolume = Mathf.Lerp(0.75f, 0.45f, far);
        }

        private void Draw(LineRenderer bolt, Vector3 from, Vector3 to, float jitter, int count)
        {
            for (int i = 0; i < count; i++)
                _points[i] = Vector3.Lerp(from, to, (float)i / (count - 1)) + (i == 0 ? Vector3.zero : Random.insideUnitSphere * jitter);
            bolt.positionCount = count;
            bolt.SetPositions(_points);
        }

        private void ShowBolt()
        {
            float k = (Time.time - _struckAt) / boltSec;
            bool show = k < 1f;
            // Two quick strokes; a single soft one for those who asked for fewer flashes.
            float light = 1f - k;
            if (SettingsStore.Current.reduceFlashes) light *= 0.3f;
            else if (k > 0.2f && k < 0.35f) light *= 0.15f;
            var color = new Color(1f, 1f, 1f, light);
            foreach (LineRenderer bolt in bolts)
            {
                if (bolt.enabled != show) bolt.enabled = show;
                if (!show) continue;
                bolt.startColor = color;
                bolt.endColor = color;
            }
        }
    }
}

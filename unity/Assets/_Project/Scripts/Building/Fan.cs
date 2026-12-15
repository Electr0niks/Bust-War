using BustWars.Core.Building;
using BustWars.Core.Config;
using BustWars.Game.Audio;
using BustWars.Game.Config;
using BustWars.Game.Feel;
using BustWars.Game.Network;
using UnityEngine;

namespace BustWars.Game.Building
{
    /// <summary>
    /// M4: a fan (GDD section 9) blows straight ahead on everyone. Players are pushed inside the movement
    /// simulation (DefenseField); here the host pushes free objects, and every machine spins the blades,
    /// hums and shows puffs of air along the stream.
    /// </summary>
    [RequireComponent(typeof(Structure))]
    public sealed class Fan : MonoBehaviour
    {
        private const float SpinDegPerSec = 900f;
        private const float PuffEverySec = 0.12f;
        private const float HumVolume = 0.25f;

        [SerializeField] private Material bladeMaterial;

        private readonly Collider[] _inside = new Collider[48];
        private Structure _piece;
        private BalanceConfig _cfg;
        private Transform _rotor;
        private AudioSource _hum;
        private float _nextPuff;

        private void Start()
        {
            _piece = GetComponent<Structure>();
            _cfg = BalanceLoader.Current;
            if (_cfg == null || _piece.Visual == null) return;
            BuildRotor();
            _hum = gameObject.AddComponent<AudioSource>();
            _hum.clip = ProceduralSfx.WindLoop();
            _hum.loop = true;
            _hum.spatialBlend = 1f;
            _hum.volume = HumVolume * AudioLevels.Effects;
            _hum.minDistance = 2f;
            _hum.maxDistance = 18f;
            _hum.rolloffMode = AudioRolloffMode.Linear;
            _hum.Play();
        }

        private void OnDestroy()
        {
            if (_hum != null && _hum.clip != null) Destroy(_hum.clip);
        }

        // A hub and three blades on the front face.
        private void BuildRotor()
        {
            PieceSize s = Pieces.Size(_cfg, StructureKind.Fan);
            _rotor = new GameObject("Rotor").transform;
            _rotor.SetParent(_piece.Visual, false);
            _rotor.localPosition = new Vector3(0f, s.HeightM * 0.5f, s.DepthM * 0.5f + 0.04f);
            Blade(Vector3.zero, 0f, new Vector3(0.18f, 0.18f, 0.06f));
            for (int i = 0; i < 3; i++)
                Blade(Quaternion.Euler(0f, 0f, i * 120f) * new Vector3(0f, 0.22f, 0f), i * 120f, new Vector3(0.16f, 0.4f, 0.03f));
        }

        private void Blade(Vector3 at, float roll, Vector3 size)
        {
            var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(blade.GetComponent<Collider>());
            blade.name = "Blade";
            blade.transform.SetParent(_rotor, false);
            blade.transform.localPosition = at;
            blade.transform.localRotation = Quaternion.Euler(0f, 0f, roll);
            blade.transform.localScale = size;
            if (bladeMaterial != null) blade.GetComponent<Renderer>().sharedMaterial = bladeMaterial;
        }

        private void Update()
        {
            if (_hum != null) _hum.volume = HumVolume * AudioLevels.Effects;
            if (_rotor == null || !_rotor.gameObject.activeInHierarchy)
            {
                if (_hum != null && _hum.isPlaying) _hum.Stop(); // broken
                return;
            }
            _rotor.Rotate(0f, 0f, SpinDegPerSec * Time.deltaTime, Space.Self);
            if (Time.time < _nextPuff) return;
            _nextPuff = Time.time + PuffEverySec;
            // A puff somewhere along the stream: shows where it blows and how far.
            Vector3 at = DefenseField.FanMouth(_cfg, _piece) + transform.forward * Random.Range(0.3f, _cfg.defenses.fanRangeM)
                + transform.right * Random.Range(-0.4f, 0.4f) + Vector3.up * Random.Range(-0.4f, 0.4f);
            ImpactFx.Emit(Fx.Dust, at, 1, new Color(0.9f, 0.95f, 1f, 0.35f));
        }

        // The host pushes the free objects in the stream (players are pushed by their own simulation).
        private void FixedUpdate()
        {
            if (!Net.HasAuthority || _cfg == null || _rotor == null || !_rotor.gameObject.activeInHierarchy) return;
            PieceSize s = Pieces.Size(_cfg, StructureKind.Fan);
            float range = _cfg.defenses.fanRangeM;
            Vector3 center = DefenseField.FanMouth(_cfg, _piece) + transform.forward * (range * 0.5f);
            Vector3 half = new Vector3(s.WidthM * 0.5f, s.HeightM * 0.5f, range * 0.5f);
            int n = Physics.OverlapBoxNonAlloc(center, half, _inside, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Rigidbody body = _inside[i].attachedRigidbody;
                if (body == null || body.isKinematic || body.GetComponentInParent<Bust.BustController>() != null) continue; // the bust only falls to hits
                if (!DefenseField.InStream(_cfg, _piece, body.worldCenterOfMass, 0f, 0.3f)) continue;
                body.AddForce(transform.forward * _cfg.defenses.fanObjectAccel, ForceMode.Acceleration);
            }
        }
    }
}

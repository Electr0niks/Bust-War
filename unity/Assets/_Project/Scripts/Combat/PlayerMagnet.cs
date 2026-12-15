using BustWars.Core.Config;
using BustWars.Game.Audio;
using BustWars.Game.Config;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using UnityEngine;

namespace BustWars.Game.Combat
{
    /// <summary>
    /// M3 step 4: the giant magnet (GDD section 7), single use. For rareItems.magnet.durationSec it pulls every
    /// free object within radiusM toward its carrier (coins, crates, bricks, weapons on the ground), never players
    /// or buildings. Pulled coins are then picked up by walking (PlayerWallet). Seen by everyone: red sparks
    /// orbiting the carrier and a hum.
    /// </summary>
    public sealed class PlayerMagnet : MonoBehaviour
    {
        [SerializeField] private int sparkCount = 8;
        [SerializeField] private float sparkRadiusM = 1.1f;
        [SerializeField] private Material sparkMaterial;

        private BalanceConfig _balance;
        private PlayerVitals _vitals;
        private float _activeUntil = -1f;
        private float _shownUntil = -1f;
        private Transform[] _sparks;
        private AudioSource _hum;
        private const float HumVolume = 0.5f;
        private bool _wasActive;
        private bool _pulledGold; // gold pulled during this activation (Steam marker "magnet stole gold")

        public bool IsActive => Time.time < _activeUntil;

        private void Awake()
        {
            _balance = BalanceLoader.Current;
            _vitals = GetComponent<PlayerVitals>();
            BuildSparks();
        }

        /// <summary>Rules: the magnet starts pulling.</summary>
        public void AuthorityActivate()
        {
            if (_balance == null) return;
            _activeUntil = Time.time + _balance.rareItems.magnet.durationSec;
        }

        /// <summary>Every machine: sparks and hum for the duration.</summary>
        public void PlayActive(float durationSec)
        {
            _shownUntil = Time.time + durationSec;
            if (_hum != null)
            {
                _hum.clip = SfxPlayer.Clip(Sfx.MagnetHum);
                _hum.loop = true;
                _hum.Play();
            }
        }

        private void FixedUpdate()
        {
            if (_vitals != null && _vitals.IsDead) _activeUntil = -1f; // knocked out: the magnet is lost
            if (!Net.HasAuthority) return;
            if (_wasActive && !IsActive && _pulledGold)
                Match.MatchMoments.AuthorityReport(Core.Match.MomentKind.MagnetGold, _vitals);
            if (!IsActive) { _wasActive = false; _pulledGold = false; return; }
            _wasActive = true;
            MagnetConfig m = _balance.rareItems.magnet;
            Vector3 center = transform.position + Vector3.up * 1f;
            float r2 = m.radiusM * m.radiusM;
            float step = m.pullSpeed * 3f * Time.fixedDeltaTime; // reaches the pull speed in about a third of a second
            var items = WorldItem.Active;
            for (int i = 0; i < items.Count; i++)
            {
                WorldItem item = items[i];
                Rigidbody body = item.Body;
                if (body == null || body.isKinematic || item.Locked) continue;
                Vector3 to = center - item.transform.position;
                if (to.sqrMagnitude > r2 || to.sqrMagnitude < 0.25f) continue;
                body.linearVelocity = Vector3.MoveTowards(body.linearVelocity, to.normalized * m.pullSpeed, step);
                if (item.ItemId == Core.Inventory.ItemIds.Gold) _pulledGold = true;
                body.WakeUp();
            }
        }

        private void Update()
        {
            if (_vitals != null && _vitals.IsDead) _shownUntil = -1f;
            bool shown = Time.time < _shownUntil;
            for (int i = 0; i < _sparks.Length; i++)
            {
                _sparks[i].gameObject.SetActive(shown);
                if (!shown) continue;
                float a = Time.time * 300f + i * (360f / _sparks.Length);
                float y = 1f + 0.4f * Mathf.Sin(Time.time * 4f + i);
                _sparks[i].localPosition = Quaternion.Euler(0f, a, 0f) * Vector3.forward * sparkRadiusM + Vector3.up * y;
            }
            if (_hum == null) return;
            _hum.volume = HumVolume * AudioLevels.Effects;
            if (!shown && _hum.isPlaying) _hum.Stop();
        }

        // Small glowing cubes orbiting the carrier, built at runtime (purely visual, no collider).
        private void BuildSparks()
        {
            var root = new GameObject("MagnetSparks").transform;
            root.SetParent(transform, false);
            _sparks = new Transform[sparkCount];
            for (int i = 0; i < sparkCount; i++)
            {
                var spark = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(spark.GetComponent<Collider>());
                spark.transform.SetParent(root, false);
                spark.transform.localScale = Vector3.one * 0.12f;
                var r = spark.GetComponent<Renderer>();
                if (sparkMaterial != null) r.sharedMaterial = sparkMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                spark.SetActive(false);
                _sparks[i] = spark.transform;
            }
            _hum = root.gameObject.AddComponent<AudioSource>();
            _hum.playOnAwake = false;
            _hum.spatialBlend = 1f;
            _hum.minDistance = 3f;
            _hum.maxDistance = 30f;
        }
    }
}

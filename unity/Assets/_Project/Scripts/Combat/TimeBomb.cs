using BustWars.Core.Bust;
using BustWars.Core.Config;
using BustWars.Game.Audio;
using BustWars.Game.Bust;
using BustWars.Game.Config;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using UnityEngine;

namespace BustWars.Game.Combat
{
    /// <summary>
    /// M3 step 4: the time bomb (GDD section 6), thrown or dropped (G). Once it leaves a hand it is lit: it blinks
    /// faster and faster, nobody can pick it up, and after weapons.bomb.fuseSec it explodes: 50 damage and a very
    /// strong knockback to every player within the radius (teammates only pushed), +bust.bombDeg on a bust within
    /// bust.bombRangeM, and a blast on loose objects. A bomb dropped at death is not lit.
    /// </summary>
    [RequireComponent(typeof(WorldItem))]
    public sealed class TimeBomb : MonoBehaviour
    {
        [SerializeField] private Renderer blinkRenderer;
        [SerializeField] private Color blinkColor = new Color(1f, 0.15f, 0.1f);
        [SerializeField] private float blastForce = 14f;

        private readonly Collider[] _hits = new Collider[64];
        private BalanceConfig _balance;
        private WorldItem _item;
        private NetworkRareItem _net;
        private float _explodeAt = -1f;
        private float _litAt;
        private float _nextTick;
        private MaterialPropertyBlock _block;
        private Color _baseColor;

        private void Awake()
        {
            _balance = BalanceLoader.Current;
            _item = GetComponent<WorldItem>();
            _net = GetComponent<NetworkRareItem>();
            _block = new MaterialPropertyBlock();
            if (blinkRenderer != null) _baseColor = blinkRenderer.sharedMaterial.color;
            _item.Thrown += Light;
        }

        private void OnDestroy() => _item.Thrown -= Light;

        private void OnEnable()
        {
            _explodeAt = -1f;
            ShowBlink(false);
        }

        private bool LitHere => _explodeAt >= 0f || (_net != null && _net.IsSpawned && _net.Lit);

        // Rules side: the fuse starts as the bomb leaves the hand.
        private void Light()
        {
            if (!Net.HasAuthority || _balance == null || _explodeAt >= 0f) return;
            _explodeAt = Time.time + _balance.weapons.bomb.fuseSec;
            _item.Locked = true;
            if (_net != null && _net.IsSpawned) _net.SetLit(true);
        }

        private void Update()
        {
            bool lit = LitHere;
            if (lit && _litAt <= 0f) _litAt = Time.time;
            if (!lit) _litAt = 0f;
            if (lit)
            {
                // Blinks 2 to 10 times a second, with a tick on every flash.
                float t = Time.time - _litAt;
                float hz = Mathf.Lerp(2f, 10f, Mathf.Clamp01(t / Mathf.Max(0.1f, _balance != null ? _balance.weapons.bomb.fuseSec : 3f)));
                bool on = Mathf.Repeat(t * hz, 1f) < 0.5f;
                // Photosensitivity: no blinking, the bomb stays lit and the ticks speed up all the same.
                ShowBlink(on || Settings.SettingsStore.Current.reduceFlashes);
                if (Time.time >= _nextTick)
                {
                    _nextTick = Time.time + 1f / hz;
                    SfxPlayer.PlayAt(Sfx.Fuse, transform.position, 0.5f);
                }
            }
            if (_explodeAt >= 0f && Time.time >= _explodeAt && Net.HasAuthority) Explode();
        }

        private void ShowBlink(bool on)
        {
            if (blinkRenderer == null) return;
            _block.SetColor("_BaseColor", on ? blinkColor : _baseColor);
            blinkRenderer.SetPropertyBlock(_block);
        }

        private void Explode()
        {
            _explodeAt = -1f;
            Vector3 c = transform.position;
            BombConfig bomb = _balance.weapons.bomb;
            PlayerVitals thrower = _item.Thrower;

            // Each body counted once, however many colliders it has.
            int n = Physics.OverlapSphereNonAlloc(c, bomb.radiusM, _hits, ~0, QueryTriggerInteraction.Ignore);
            var seenPlayers = new System.Collections.Generic.HashSet<PlayerVitals>();
            var seenBodies = new System.Collections.Generic.HashSet<Rigidbody>();
            var seenPieces = new System.Collections.Generic.HashSet<Building.Structure>();
            for (int i = 0; i < n; i++)
            {
                Collider col = _hits[i];
                var player = col.GetComponentInParent<PlayerVitals>();
                if (player != null)
                {
                    if (!seenPlayers.Add(player)) continue;
                    Vector3 push = player.transform.position - c;
                    push.y = 0f;
                    if (push.sqrMagnitude < 1e-4f) push = Vector3.forward;
                    // Its own thrower is only pushed, like a teammate.
                    player.AuthorityHit(player == thrower ? 0f : bomb.damage, push.normalized, bomb.knockbackM, thrower, c);
                    continue;
                }
                var piece = col.GetComponentInParent<Building.Structure>();
                if (piece != null)
                {
                    if (seenPieces.Add(piece)) piece.AuthorityHit(Core.Building.DamageSource.Bomb, col.ClosestPoint(c), thrower);
                    continue;
                }
                Rigidbody body = col.attachedRigidbody;
                if (body == null || body.isKinematic || body.gameObject == gameObject || !seenBodies.Add(body)) continue;
                body.AddExplosionForce(blastForce, c, bomb.radiusM, 0.6f, ForceMode.VelocityChange);
            }
            // The bust only feels it when the bomb is right next to it.
            foreach (BustController bust in FindObjectsByType<BustController>())
            {
                Vector3 toBust = bust.transform.position - c;
                Vector3 closest = bust.GetComponentInChildren<Collider>() is Collider bc ? bc.ClosestPoint(c) : bust.transform.position;
                if ((closest - c).magnitude > _balance.bust.bombRangeM) continue;
                toBust.y = 0f;
                bust.AuthorityRefreshSafetyNet(); // a net this bomb just broke does not save the bust
                bust.ApplyHit(BustHitKind.Bomb, toBust.sqrMagnitude > 1e-4f ? toBust : Vector3.forward, closest, thrower);
            }
            RareItemFx.Announce(gameObject, RareFx.Explosion, c, c);
            if (_net != null && _net.IsSpawned) _net.SetLit(false); // pooled: comes back unlit
            Net.Despawn(gameObject);
        }
    }
}

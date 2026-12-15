using System;
using System.Collections.Generic;
using BustWars.Core.Building;
using BustWars.Core.Bust;
using BustWars.Core.Config;
using BustWars.Core.Match;
using BustWars.Core.Math;
using BustWars.Game.Building;
using BustWars.Game.Audio;
using BustWars.Game.Config;
using BustWars.Game.Feel;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using BustWars.Game.Player;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.Bust
{
    /// <summary>
    /// M1 steps 8 and 9: one team's bust. Rules live in Core.Bust.BustTilt (tilt per hit, push back,
    /// recovery after 20 s, fall at 35°); this script shows the lean and turns the bust into a falling
    /// rigidbody when it goes over. The pivot sits at the base of the bust, on top of the pedestal.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [NoAutoStaticsCleanup] // All is cleared by ResetStatics below.
    public sealed class BustController : MonoBehaviour
    {
        private const float SameObjectCooldownSec = 0.5f;

        private static readonly List<BustController> AllList = new List<BustController>(2);
        private readonly List<FlatVector> _wedgeDirs = new List<FlatVector>(8);

        /// <summary>Both busts (wedges, bells and nets look for theirs).</summary>
        public static IReadOnlyList<BustController> All => AllList;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => AllList.Clear();

        [SerializeField] private float leanSmoothing = 14f;
        [SerializeField] private float fallPushSpeed = 3f;

        private WorldItem _lastItem;
        private float _lastItemTime;
        private bool _fallShown;
        private Transform _cracks;

        private BalanceConfig _balance;
        private BustTilt _tilt;
        private Rigidbody _body;
        private Vector3 _homePosition;
        private Quaternion _homeRotation;
        private Quaternion _shownLean = Quaternion.identity;

        private NetworkBust _net;

        // Online clients show what the host publishes; offline and on the host, the rules answer.
        private bool ShowsHostState => _net != null && !Net.HasAuthority;
        public float Angle => ShowsHostState ? _net.Angle : _tilt?.Angle ?? 0f;
        public float FallAngle => _balance?.bust.fallAngleDeg ?? 35f;
        public bool HasFallen => ShowsHostState ? _net.Fallen : _tilt != null && _tilt.HasFallen;

        /// <summary>The team whose base the bust stands in (the same on every machine).</summary>
        public Team Team { get; private set; }

        /// <summary>Bottom center of the pedestal (the bust's pivot is on top of it).</summary>
        public Vector3 PedestalBase => _homePosition - Vector3.up * (_balance != null ? _balance.building.pedestalHeightM : 1f);

        /// <summary>Flat direction from the map's middle out to this bust: where the void behind it is.</summary>
        public Vector3 Outward
        {
            get
            {
                Vector3 o = new Vector3(_homePosition.x, 0f, _homePosition.z);
                return o.sqrMagnitude > 1e-4f ? o.normalized : Vector3.forward;
            }
        }

        public static BustController Of(Team team)
        {
            for (int i = 0; i < AllList.Count; i++)
                if (AllList[i].Team == team) return AllList[i];
            return null;
        }

        /// <summary>A hit changed the tilt: result and world point.</summary>
        public event Action<BustHitResult, Vector3> Hit;
        public event Action Fallen;
        public event Action WasReset;

        private void Awake()
        {
            _balance = BalanceLoader.Current;
            if (_balance == null) { enabled = false; return; }
            _body = GetComponent<Rigidbody>();
            _body.isKinematic = true;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _homePosition = transform.position;
            _homeRotation = transform.rotation;
            _tilt = new BustTilt(_balance);
            _net = GetComponent<NetworkBust>();
            SpawnPoint home = SpawnPoint.Nearest(transform.position);
            Team = home != null ? home.Team : Team.Blue;
        }

        private void OnEnable() => AllList.Add(this);
        private void OnDisable() => AllList.Remove(this);

        /// <summary>Where this bust's glass bell or safety net goes (GDD section 9).</summary>
        public Placement AnchorFor(StructureKind kind)
        {
            Vector3 b = PedestalBase;
            if (kind != StructureKind.SafetyNet) return new Placement(kind, b, 0f);
            Vector3 o = Outward;
            float yaw = Mathf.Repeat(Mathf.Atan2(o.x, o.z) * Mathf.Rad2Deg, 360f);
            return new Placement(kind, b + o * _balance.building.safetyNetOffsetM, yaw);
        }

        /// <summary>
        /// Rules: a bomb that destroyed the net no longer counts it. The bell stays as it was until the next
        /// step (GDD section 9: the explosion that breaks the bell does not tilt the bust).
        /// </summary>
        public void AuthorityRefreshSafetyNet()
        {
            if (!Net.HasAuthority || _tilt == null) return;
            bool bell = _tilt.GlassBellIntact;
            RefreshDefenses();
            _tilt.GlassBellIntact = bell;
        }

        // Rules: what protects the bust right now (planks against the pedestal, an intact bell, a net).
        private void RefreshDefenses()
        {
            BuildingConfig bc = _balance.building;
            Vector3 b = PedestalBase;
            float wedgeReach = bc.pedestalRadiusM + bc.plankThicknessM + bc.wedgeContactM;
            Vector3 netSpot = AnchorFor(StructureKind.SafetyNet).Position;
            bool bell = false, net = false;
            _wedgeDirs.Clear();
            var pieces = Structure.Active;
            for (int i = 0; i < pieces.Count; i++)
            {
                Structure s = pieces[i];
                Vector3 p = s.transform.position;
                Vector3 flat = new Vector3(p.x - b.x, 0f, p.z - b.z);
                switch (s.Kind)
                {
                    case StructureKind.Plank:
                        // Standing against the pedestal (the top of the plank above its base).
                        if (flat.magnitude <= wedgeReach && p.y <= b.y + bc.pedestalHeightM * 0.5f && p.y + bc.plankHeightM > b.y)
                            _wedgeDirs.Add(new FlatVector(flat.x, flat.z));
                        break;
                    case StructureKind.GlassBell:
                        if (flat.magnitude <= bc.bustPieceAttachM) bell = true;
                        break;
                    case StructureKind.SafetyNet:
                        if ((p - netSpot).magnitude <= bc.bustPieceAttachM) net = true;
                        break;
                }
            }
            _tilt.SetWedges(_wedgeDirs);
            _tilt.GlassBellIntact = bell;
            _tilt.HasSafetyNet = net;
        }

        // The net that just caught the bust is used up.
        private void ConsumeSafetyNet()
        {
            Vector3 netSpot = AnchorFor(StructureKind.SafetyNet).Position;
            var pieces = Structure.Active;
            for (int i = pieces.Count - 1; i >= 0; i--)
            {
                Structure s = pieces[i];
                if (s.Kind != StructureKind.SafetyNet || (s.transform.position - netSpot).magnitude > _balance.building.bustPieceAttachM) continue;
                s.AuthorityBreak();
                return;
            }
        }

        /// <summary>A hit pushing the bust along a flat direction (from the attacker toward the bust). Rules only run offline or on the host.</summary>
        public BustHitResult ApplyHit(BustHitKind kind, Vector3 direction, Vector3 point, Combat.PlayerVitals by = null)
        {
            if (!Net.HasAuthority || _tilt.HasFallen) return BustHitResult.Ignored;
            float before = _tilt.Angle;
            BustHitResult result = _tilt.ApplyHit(kind, new FlatVector(direction.x, direction.z));
            if (result == BustHitResult.Ignored) return result;
            Match.MatchStats.BustHit(this, by, before, _tilt.Angle, result == BustHitResult.Fallen);
            if (result == BustHitResult.SafetyNetTriggered) ConsumeSafetyNet();
            ReportMoment(result, before, by);

            Publish();
            if (Net.IsOnline && _net != null) _net.AnnounceHit(result, point);
            else PlayHitFeedback(result, point);
            if (result == BustHitResult.Fallen) Fall();
            return result;
        }

        // Steam timeline markers (GDD section 11.2): the fall, a save by the net, the alarm angle crossed.
        private void ReportMoment(BustHitResult result, float before, Combat.PlayerVitals by)
        {
            if (result == BustHitResult.Fallen) Match.MatchMoments.AuthorityReport(MomentKind.BustFell, by, null, Team);
            else if (result == BustHitResult.SafetyNetTriggered) Match.MatchMoments.AuthorityReport(MomentKind.SafetyNetSaved, by, null, Team);
            else
            {
                float alarm = TimelineMarkers.AlarmAngleDeg(_balance.bust);
                if (before < alarm && _tilt.Angle >= alarm) Match.MatchMoments.AuthorityReport(MomentKind.BustAlarm, by, null, Team);
            }
        }

        /// <summary>Bonk, marble chips and a small shake, on every machine.</summary>
        public void PlayHitFeedback(BustHitResult result, Vector3 point)
        {
            SfxPlayer.PlayAt(Sfx.Bonk, point);
            ImpactFx.Emit(Fx.Chips, point, 10, new Color(0.93f, 0.92f, 0.88f));
            if (result == BustHitResult.SafetyNetTriggered)
            {
                SfxPlayer.PlayAt(Sfx.NetSave, transform.position + Vector3.up);
                GameFeel.Heavy();
            }
            Hit?.Invoke(result, point);
            if (result != BustHitResult.Fallen) GameFeel.Light();
        }

        private void Publish()
        {
            if (Net.IsOnline && _net != null) _net.Publish(_tilt.Angle, _tilt.HasFallen);
        }

        // A thrown object hitting any part fast enough (bust.minHitSpeed) is a light hit, pushed from the
        // impact point toward the bust's center. One object rattling against the bust only counts once.
        private void OnCollisionEnter(Collision collision)
        {
            if (collision.rigidbody == null || !Net.HasAuthority) return;
            var item = collision.rigidbody.GetComponent<WorldItem>();
            if (item == null || item.ItemId == Core.Inventory.ItemIds.Gold) return; // a coin never tilts a bust
            if (Core.Inventory.ItemIds.IsRare(item.ItemId)) return;          // rare items resolve their own effect
            if (collision.relativeVelocity.magnitude < _balance.bust.minHitSpeed) return;
            if (item == _lastItem && Time.time - _lastItemTime < SameObjectCooldownSec) return;
            _lastItem = item;
            _lastItemTime = Time.time;

            Vector3 point = collision.GetContact(0).point;
            Vector3 dir = transform.position - point;
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) dir = -collision.relativeVelocity;
            ApplyHit(BustHitKind.Light, dir, point, item.Thrower);
        }

        /// <summary>A player leaning on the bust straightens it (only ever reduces the tilt).</summary>
        public void Push(float deltaSec, Combat.PlayerVitals by = null)
        {
            if (!Net.HasAuthority) return;
            float before = _tilt.Angle;
            _tilt.ApplyPush(deltaSec);
            Match.MatchStats.BustPushed(this, by, before - _tilt.Angle);
            Publish();
        }

        /// <summary>Rules: the team bought the reinforced pedestal (each hit tilts the bust less, GDD section 8).</summary>
        public void SetReinforced(bool reinforced)
        {
            if (_tilt != null) _tilt.Reinforced = reinforced;
        }

        public bool Reinforced => _tilt != null && _tilt.Reinforced;

        /// <summary>Rules: sudden death (no recovery, hits count double, the reinforced pedestal stops counting).</summary>
        public void SetSuddenDeath(bool on)
        {
            if (_tilt != null) _tilt.SuddenDeath = on;
        }

        /// <summary>Every machine: the pedestal is whole again (rematch).</summary>
        public void ClearCrumble()
        {
            if (_cracks == null) return;
            Destroy(_cracks.gameObject);
            _cracks = null;
        }

        /// <summary>Every machine: sudden death cracks the pedestal (docs/AUDIO_VFX.md), with a puff of dust.</summary>
        public void PlayCrumble()
        {
            if (_cracks != null || _balance == null) return;
            Renderer source = GetComponentInChildren<Renderer>();
            if (source == null) return;
            _cracks = new GameObject("PedestalCracks").transform;
            _cracks.position = PedestalBase;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", new Color(0.18f, 0.16f, 0.15f));
            float r = _balance.building.pedestalRadiusM;
            float h = _balance.building.pedestalHeightM;
            for (int i = 0; i < 9; i++)
            {
                float yaw = i * 40f + 13f;
                Vector3 side = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                var crack = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(crack.GetComponent<Collider>());
                crack.name = "Crack";
                crack.transform.SetParent(_cracks, false);
                crack.transform.position = PedestalBase + side * (r + 0.01f) + Vector3.up * (h * (0.35f + 0.1f * (i % 3)));
                crack.transform.rotation = Quaternion.LookRotation(side) * Quaternion.Euler(0f, 0f, 25f + 35f * (i % 4));
                crack.transform.localScale = new Vector3(0.05f, h * 0.7f, 0.03f);
                var mr = crack.GetComponent<MeshRenderer>();
                mr.sharedMaterial = source.sharedMaterial;
                mr.SetPropertyBlock(block);
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            ImpactFx.Emit(Fx.Dust, PedestalBase + Vector3.up * h, 20, new Color(0.75f, 0.7f, 0.62f, 0.8f));
        }

        /// <summary>Debug (F6, host or offline): stands the bust back up, untilted.</summary>
        public void ResetBust()
        {
            if (!Net.HasAuthority) return;
            bool reinforced = _tilt.Reinforced; // a team purchase survives the debug reset
            _tilt = new BustTilt(_balance) { Reinforced = reinforced, SuddenDeath = _tilt.SuddenDeath };
            RefreshDefenses();
            _body.isKinematic = true;
            _body.position = _homePosition;
            _body.rotation = _homeRotation;
            transform.SetPositionAndRotation(_homePosition, _homeRotation);
            _shownLean = Quaternion.identity;
            Publish();
            if (Net.IsOnline && _net != null) _net.AnnounceReset();
            else RaiseReset();
        }

        public void RaiseReset()
        {
            _fallShown = false;
            WasReset?.Invoke();
        }

        private void FixedUpdate()
        {
            // Online clients: the host's NetworkTransform moves the bust.
            if (!Net.HasAuthority || _tilt.HasFallen) return;
            RefreshDefenses();
            float before = _tilt.Angle;
            _tilt.Tick(Time.fixedDeltaTime);
            if (!Mathf.Approximately(before, _tilt.Angle)) Publish();

            // Lean: rotate around the horizontal axis perpendicular to the tilt direction.
            FlatVector t = _tilt.Tilt;
            Quaternion target = Quaternion.identity;
            if (t.Magnitude > 1e-3f)
            {
                Vector3 dir = new Vector3(t.X, 0f, t.Z).normalized;
                target = Quaternion.AngleAxis(t.Magnitude, Vector3.Cross(Vector3.up, dir));
            }
            _shownLean = Quaternion.Slerp(_shownLean, target, 1f - Mathf.Exp(-Time.fixedDeltaTime * leanSmoothing));
            _body.MoveRotation(_shownLean * _homeRotation);
        }

        private void Fall()
        {
            FlatVector t = _tilt.Tilt;
            Vector3 dir = new Vector3(t.X, 0f, t.Z).normalized;
            _body.rotation = Quaternion.AngleAxis(t.Magnitude, Vector3.Cross(Vector3.up, dir)) * _homeRotation;
            _body.isKinematic = false;
            _body.AddForce(dir * fallPushSpeed, ForceMode.VelocityChange);
            _body.AddTorque(Vector3.Cross(Vector3.up, dir) * 1.5f, ForceMode.VelocityChange);
            if (Net.IsOnline && _net != null) _net.AnnounceFall();
            else PlayFallFeedback();
        }

        /// <summary>
        /// Crash, jingle, dust, a heavy hit-stop and the Fallen event (victory banner), on every machine.
        /// Once per fall: online it can come both from the announcement and from the synced state.
        /// </summary>
        public void PlayFallFeedback()
        {
            if (_fallShown) return;
            _fallShown = true;
            SfxPlayer.PlayAt(Sfx.Crash, transform.position);
            SfxPlayer.Play2D(Sfx.Jingle, 0.8f);
            ImpactFx.Emit(Fx.Dust, transform.position + Vector3.up, 30, new Color(0.9f, 0.88f, 0.82f, 0.7f));
            GameFeel.Heavy();
            Fallen?.Invoke();
        }
    }
}

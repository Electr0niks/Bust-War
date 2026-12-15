using System.Collections.Generic;
using BustWars.Core.Building;
using BustWars.Core.Config;
using BustWars.Core.Match;
using BustWars.Game.Audio;
using BustWars.Game.Config;
using BustWars.Game.Network;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.Building
{
    /// <summary>
    /// M4: a placed piece (GDD section 9). Static while it stands: its colliders and visuals are built from
    /// balance.json (PieceShapes), a strip of its team's color runs along it. It lands with a little squash
    /// and a wood or stone knock, seen and heard by everyone.
    /// </summary>
    [NoAutoStaticsCleanup] // Active is cleared by ResetStatics below.
    public sealed class Structure : MonoBehaviour
    {
        private const float TrimM = 0.06f;
        private const float SquashSec = 0.18f;

        private static readonly List<Structure> ActiveList = new List<Structure>(320);

        [SerializeField] private StructureKind kind;
        [SerializeField] private Material material;
        [SerializeField] private Material trimMaterial;
        [SerializeField] private Color blueColor = new Color(0.25f, 0.5f, 1f);
        [SerializeField] private Color orangeColor = new Color(1f, 0.55f, 0.15f);

        private Team _team;
        private NetworkStructure _net;
        private FishNet.Object.NetworkObject _netObject;
        private Transform _visual;
        private Renderer _trim;
        private MaterialPropertyBlock _block;
        private float _squashUntil = -1f;

        public static IReadOnlyList<Structure> Active => ActiveList;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ActiveList.Clear();

        public StructureKind Kind => kind;
        public Team Team => _net != null && _netObject != null && _netObject.IsSpawned && !Net.HasAuthority ? _net.Team : _team;

        public static int CountOf(Team team)
        {
            int n = 0;
            for (int i = 0; i < ActiveList.Count; i++)
                if (ActiveList[i].Team == team) n++;
            return n;
        }

        private void Awake()
        {
            _net = GetComponent<NetworkStructure>();
            _netObject = GetComponent<FishNet.Object.NetworkObject>();
            _block = new MaterialPropertyBlock();
            BalanceConfig cfg = BalanceLoader.Current;
            if (cfg != null) Build(cfg);
        }

        private void OnEnable() => ActiveList.Add(this);
        private void OnDisable() => ActiveList.Remove(this);

        // Colliders stay put; only the visual squashes when the piece lands.
        private void Build(BalanceConfig cfg)
        {
            var colliders = new GameObject("Colliders").transform;
            colliders.SetParent(transform, false);
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            foreach (PieceBox box in PieceShapes.Boxes(cfg, kind))
            {
                var col = new GameObject("Box").transform;
                col.SetParent(colliders, false);
                col.localPosition = box.Center;
                col.localRotation = box.Rotation;
                col.gameObject.AddComponent<BoxCollider>().size = box.Size;
                Part(_visual, "Part", box.Center, box.Rotation, box.Size, material);
            }
            // The team strip: along the top edge, or across the high end of a ramp.
            PieceSize s = Pieces.Size(cfg, kind);
            Vector3 at = kind == StructureKind.Ramp ? new Vector3(0f, s.HeightM + TrimM * 0.5f, s.DepthM * 0.5f - 0.05f)
                                                    : new Vector3(0f, s.HeightM + TrimM * 0.5f, 0f);
            Vector3 size = kind == StructureKind.Ramp ? new Vector3(s.WidthM, TrimM, 0.1f)
                                                      : new Vector3(s.WidthM + 0.01f, TrimM, Mathf.Min(s.DepthM + 0.01f, 0.3f));
            _trim = Part(_visual, "TeamTrim", at, Quaternion.identity, size, trimMaterial);
        }

        private static Renderer Part(Transform parent, string name, Vector3 at, Quaternion rot, Vector3 size, Material mat)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(part.GetComponent<Collider>());
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = at;
            part.transform.localRotation = rot;
            part.transform.localScale = size;
            var r = part.GetComponent<Renderer>();
            if (mat != null) r.sharedMaterial = mat;
            return r;
        }

        /// <summary>Rules side: the builder's team owns the piece.</summary>
        public void AuthoritySetTeam(Team team)
        {
            _team = team;
            if (_net != null && _netObject != null && _netObject.IsSpawned) _net.SetTeam(team);
            ApplyTeam();
        }

        /// <summary>Every machine: the strip takes the team's color.</summary>
        public void ApplyTeam()
        {
            if (_trim == null) return;
            _block.SetColor("_BaseColor", Team == Team.Blue ? blueColor : orangeColor);
            _trim.SetPropertyBlock(_block);
        }

        /// <summary>Rules side: everyone sees and hears the piece land.</summary>
        public void AnnouncePlaced()
        {
            if (_net != null && _netObject != null && _netObject.IsSpawned) _net.AnnouncePlaced();
            else PlayPlaced();
        }

        public void PlayPlaced()
        {
            ApplyTeam();
            _squashUntil = Time.time + SquashSec;
            SfxPlayer.PlayAt(kind == StructureKind.StoneWall ? Sfx.PlaceStone : Sfx.PlaceWood, transform.position + Vector3.up * 0.5f);
        }

        private void Update()
        {
            if (_visual == null) return;
            if (Time.time >= _squashUntil)
            {
                if (_visual.localScale != Vector3.one) _visual.localScale = Vector3.one;
                return;
            }
            // Lands a little flattened, then springs back.
            float t = 1f - (_squashUntil - Time.time) / SquashSec;
            float squash = Mathf.Sin(t * Mathf.PI) * 0.15f;
            _visual.localScale = new Vector3(1f + squash * 0.5f, 1f - squash, 1f + squash * 0.5f);
        }
    }
}

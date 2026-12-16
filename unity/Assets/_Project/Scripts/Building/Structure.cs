using System.Collections.Generic;
using BustWars.Core.Building;
using BustWars.Core.Config;
using BustWars.Core.Match;
using BustWars.Game.Audio;
using BustWars.Game.Config;
using BustWars.Game.Feel;
using BustWars.Game.Network;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.Building
{
    /// <summary>
    /// M4: a placed piece (GDD section 9). Static while it stands: its colliders and visuals are built from
    /// balance.json (PieceShapes), a strip of its team's color runs along it. It lands with a little squash
    /// and a wood or stone knock, seen and heard by everyone. Every hit takes resistance away (section 9):
    /// cracks spread as it weakens, and at zero it bursts into short-lived pieces with a crash.
    /// </summary>
    [NoAutoStaticsCleanup] // Active and the tinted materials are cleared by ResetStatics below.
    public sealed class Structure : MonoBehaviour
    {
        private const float TrimM = 0.06f;
        private const float SquashSec = 0.18f;
        private const int CrackCount = 8;
        private const int DebrisCount = 8;
        private const float DebrisLifeSec = 2.5f;
        private const float DespawnDelaySec = 0.3f; // the break announcement reaches everyone first

        private static readonly List<Structure> ActiveList = new List<Structure>(320);
        private static readonly Dictionary<Color, Material> TintedMaterials = new Dictionary<Color, Material>();

        [SerializeField] private StructureKind kind;
        [SerializeField] private Material material;
        [SerializeField] private Material trimMaterial;
        [Tooltip("The detailed look, in the piece's frame, the size of its colliders. Without it: plain boxes.")]
        [SerializeField] private Mesh model;
        [SerializeField] private Material[] modelMaterials = new Material[0];
        [SerializeField] private Color blueColor = new Color(0.25f, 0.5f, 1f);
        [SerializeField] private Color orangeColor = new Color(1f, 0.55f, 0.15f);

        private Team _team;
        private NetworkStructure _net;
        private FishNet.Object.NetworkObject _netObject;
        private Transform _visual;
        [Tooltip("Ring or diamond on both faces: the team without its color. Radius 1, facing Z.")]
        [SerializeField] private Mesh blueSign;
        [SerializeField] private Mesh orangeSign;
        private readonly List<MeshFilter> _signs = new List<MeshFilter>();
        private Renderer _trim;
        private Transform _colliders;
        private Collider _doorPanel;
        private Renderer _doorPanelVisual;
        private readonly List<Renderer> _parts = new List<Renderer>();
        private readonly List<GameObject> _cracks = new List<GameObject>();
        private MaterialPropertyBlock _partBlock;
        private BalanceConfig _cfg;
        private StructureHealth _health; // the rules: offline or host
        private float _shownFraction = 1f;
        private float _squashUntil = -1f;
        private bool _broken;
        private float _despawnAt = -1f;

        public static IReadOnlyList<Structure> Active => ActiveList;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ActiveList.Clear();
            foreach (Material m in TintedMaterials.Values)
                if (m != null) DestroyImmediate(m); // the editor keeps them between two plays otherwise
            TintedMaterials.Clear();
        }

        public StructureKind Kind => kind;
        /// <summary>Everything seen of the piece (hidden when it breaks): effects add their parts here.</summary>
        public Transform Visual => _visual;
        public Collider DoorPanel => _doorPanel;
        public Renderer DoorPanelVisual => _doorPanelVisual;
        public Team Team => _net != null && _netObject != null && _netObject.IsSpawned && !Net.HasAuthority ? _net.Team : _team;

        /// <summary>Resistance left, 0..1, on every machine.</summary>
        public float Fraction => Net.HasAuthority || _net == null || _netObject == null || !_netObject.IsSpawned
            ? (_health != null && _cfg != null ? StructureRules.Fraction(_cfg, kind, _health.Hp) : 1f)
            : _net.Fraction;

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
            _partBlock = new MaterialPropertyBlock();
            _cfg = BalanceLoader.Current;
            if (_cfg != null) Build(_cfg);
        }

        private void OnEnable()
        {
            ActiveList.Add(this);
            if (_cfg != null) _health = new StructureHealth(_cfg, kind);
        }

        private void OnDisable() => ActiveList.Remove(this);

        // Colliders stay put; only the visual squashes when the piece lands.
        private void Build(BalanceConfig cfg)
        {
            var colliders = new GameObject("Colliders").transform;
            colliders.SetParent(transform, false);
            _colliders = colliders;
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            if (model != null) AddModel();
            foreach (PieceBox box in PieceShapes.Boxes(cfg, kind))
            {
                var col = new GameObject("Box").transform;
                col.SetParent(colliders, false);
                col.localPosition = box.Center;
                col.localRotation = box.Rotation;
                var boxCollider = col.gameObject.AddComponent<BoxCollider>();
                boxCollider.size = box.Size;
                if (box.DoorPanel)
                {
                    col.name = "Panel";
                    _doorPanel = boxCollider;
                    _doorPanelVisual = Part(_visual, "Panel", box.Center, box.Rotation, box.Size, trimMaterial);
                    continue;
                }
                if (model == null) _parts.Add(Part(_visual, "Part", box.Center, box.Rotation, box.Size, material));
                AddCracks(box);
            }
            // The team strip: along the top edge, or across the high end of a ramp.
            PieceSize s = Pieces.Size(cfg, kind);
            Vector3 at = kind == StructureKind.Ramp ? new Vector3(0f, s.HeightM + TrimM * 0.5f, s.DepthM * 0.5f - 0.05f)
                                                    : new Vector3(0f, s.HeightM + TrimM * 0.5f, 0f);
            Vector3 size = kind == StructureKind.Ramp ? new Vector3(s.WidthM, TrimM, 0.1f)
                                                      : new Vector3(s.WidthM + 0.01f, TrimM, Mathf.Min(s.DepthM + 0.01f, 0.3f));
            _trim = Part(_visual, "TeamTrim", at, Quaternion.identity, size, trimMaterial);
            AddSigns(PieceShapes.Boxes(cfg, kind));
        }

        // The team sign on both large faces of the widest box (the panel for a door).
        private void AddSigns(IEnumerable<PieceBox> boxes)
        {
            PieceBox widest = default;
            float best = -1f;
            foreach (PieceBox box in boxes)
            {
                Vector3 b = box.Size;
                float face = b.x * b.y * b.z / Mathf.Min(b.x, b.y, b.z) + (box.DoorPanel ? 100f : 0f);
                if (face <= best) continue;
                best = face;
                widest = box;
            }
            if (best < 0f) return;
            Vector3 s = widest.Size;
            int thin = s.x <= s.y && s.x <= s.z ? 0 : (s.y <= s.z ? 1 : 2);
            float radius = Mathf.Min(0.3f, 0.35f * Mathf.Min(s[(thin + 1) % 3], s[(thin + 2) % 3]));
            Vector3 axis = Vector3.zero;
            axis[thin] = 1f;
            for (int side = -1; side <= 1; side += 2)
            {
                var sign = new GameObject("TeamSign");
                sign.transform.SetParent(_visual, false);
                sign.transform.localPosition = widest.Center + widest.Rotation * (axis * (side * s[thin] * 0.5f));
                sign.transform.localRotation = widest.Rotation * Quaternion.FromToRotation(Vector3.forward, axis);
                sign.transform.localScale = new Vector3(radius, radius, 0.1f);
                _signs.Add(sign.AddComponent<MeshFilter>());
                var face = sign.AddComponent<MeshRenderer>();
                face.sharedMaterial = trimMaterial;
                face.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        private void AddModel()
        {
            var look = new GameObject("Model");
            look.transform.SetParent(_visual, false);
            look.AddComponent<MeshFilter>().sharedMesh = model;
            var r = look.AddComponent<MeshRenderer>();
            r.sharedMaterials = modelMaterials;
            _parts.Add(r);
        }

        // Pieces that cover each other in part have faces on the same plane: a hair of shift, steady for each place,
        // keeps them from flickering.
        private Vector3 Shift()
        {
            Vector3 p = transform.position;
            int n = Mathf.RoundToInt(p.x) + 2 * Mathf.RoundToInt(p.z) + (Mathf.Abs(transform.forward.x) > 0.5f ? 2 : 0);
            return Vector3.one * (((n % 4) + 4) % 4 * 0.003f);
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

        // Dark strips on both large faces of a box, hidden until the piece weakens (always the same pattern).
        private void AddCracks(PieceBox box)
        {
            var pivot = new GameObject("Cracks").transform;
            pivot.SetParent(_visual, false);
            pivot.localPosition = box.Center;
            pivot.localRotation = box.Rotation;
            Vector3 s = box.Size;
            int thin = s.x <= s.y && s.x <= s.z ? 0 : (s.y <= s.z ? 1 : 2); // the axis through the large faces
            int a = (thin + 1) % 3, b = (thin + 2) % 3;
            var rng = new System.Random(17 + (int)kind);
            for (int i = 0; i < CrackCount; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                Vector3 at = Vector3.zero, size = Vector3.zero;
                at[thin] = side * (s[thin] * 0.5f + 0.006f);
                at[a] = ((float)rng.NextDouble() - 0.5f) * s[a] * 0.7f;
                at[b] = ((float)rng.NextDouble() - 0.5f) * s[b] * 0.7f;
                size[thin] = 0.01f;
                size[a] = s[a] * (0.25f + 0.3f * (float)rng.NextDouble());
                size[b] = 0.05f;
                Vector3 axis = Vector3.zero;
                axis[thin] = 1f;
                Renderer crack = Part(pivot, "Crack", at, Quaternion.AngleAxis(-35f + 70f * (float)rng.NextDouble(), axis), size, trimMaterial);
                crack.SetPropertyBlock(CrackBlock());
                crack.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                crack.gameObject.SetActive(false);
                _cracks.Add(crack.gameObject);
            }
        }

        private static MaterialPropertyBlock CrackBlock()
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", new Color(0.12f, 0.1f, 0.09f));
            return block;
        }

        // ---- Resistance (rules: offline or host) ----

        /// <summary>A hit on this piece. Returns true on the hit that breaks it.</summary>
        public bool AuthorityHit(DamageSource source, Vector3 point, Combat.PlayerVitals by = null)
        {
            if (!Net.HasAuthority || _broken || _health == null) return false;
            bool broke = _health.ApplyHit(source);
            if (broke) Match.MatchStats.PieceBroken(this, by);
            float fraction = StructureRules.Fraction(_cfg, kind, _health.Hp);
            if (_net != null && _netObject != null && _netObject.IsSpawned)
            {
                _net.SetFraction(fraction);
                if (broke) _net.AnnounceBreak();
                else _net.AnnounceHit(point);
            }
            else if (broke) PlayBreak();
            else PlayHit(point);
            if (broke)
            {
                StopCounting();
                _despawnAt = Time.time + DespawnDelaySec;
            }
            return broke;
        }

        /// <summary>Rules side: the piece breaks at once, whatever its resistance (a safety net that caught its bust).</summary>
        public void AuthorityBreak()
        {
            if (!Net.HasAuthority || _broken) return;
            StopCounting();
            _despawnAt = Time.time + DespawnDelaySec;
            if (_net != null && _netObject != null && _netObject.IsSpawned)
            {
                _net.SetFraction(0f);
                _net.AnnounceBreak();
            }
            else PlayBreak();
        }

        /// <summary>Rules side: the piece hit by a collider, if any, takes the hit.</summary>
        public static bool TryHit(Collider collider, DamageSource source, Vector3 point, Combat.PlayerVitals by = null)
        {
            Structure piece = collider != null ? collider.GetComponentInParent<Structure>() : null;
            if (piece == null) return false;
            piece.AuthorityHit(source, point, by);
            return true;
        }

        // ---- Feedback (every machine) ----

        public void PlayHit(Vector3 point)
        {
            bool stone = kind == StructureKind.StoneWall;
            SfxPlayer.PlayAt(Sfx.Crack, point, 0.8f);
            ImpactFx.Emit(Fx.Chips, point, 5, stone ? new Color(0.6f, 0.6f, 0.64f) : new Color(0.8f, 0.65f, 0.42f));
            ShowDamage();
        }

        // The piece disappears at once (it no longer counts, nothing collides with it) and bursts into pieces.
        public void PlayBreak()
        {
            if (_visual == null || !_visual.gameObject.activeSelf) return;
            StopCounting();
            _visual.gameObject.SetActive(false);
            bool stone = kind == StructureKind.StoneWall;
            Vector3 center = transform.position + Vector3.up * (_cfg != null ? Pieces.Size(_cfg, kind).HeightM * 0.5f : 0.5f);
            SfxPlayer.PlayAt(stone ? Sfx.BreakStone : Sfx.BreakWood, center);
            ImpactFx.Emit(Fx.Dust, center, 14, stone ? new Color(0.7f, 0.7f, 0.72f, 0.8f) : new Color(0.75f, 0.62f, 0.45f, 0.7f));
            SpawnDebris(center);
        }

        // Short-lived chunks, local to each machine (not networked): they never matter to the game.
        private void SpawnDebris(Vector3 center)
        {
            if (_cfg == null) return;
            PieceSize s = Pieces.Size(_cfg, kind);
            float chunk = Mathf.Clamp(Mathf.Min(s.WidthM, Mathf.Max(s.HeightM, s.DepthM)) * 0.35f, 0.12f, 0.45f);
            var rng = new System.Random(Mathf.RoundToInt(transform.position.x * 73f + transform.position.z * 31f + transform.position.y * 7f));
            for (int i = 0; i < DebrisCount; i++)
            {
                Vector3 offset = transform.rotation * new Vector3(((float)rng.NextDouble() - 0.5f) * s.WidthM,
                    ((float)rng.NextDouble() - 0.5f) * s.HeightM, ((float)rng.NextDouble() - 0.5f) * s.DepthM);
                var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = "Debris";
                piece.transform.SetPositionAndRotation(center + offset, Random.rotation);
                piece.transform.localScale = Vector3.one * chunk * (0.6f + 0.6f * (float)rng.NextDouble());
                var r = piece.GetComponent<Renderer>();
                if (material != null) r.sharedMaterial = material;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var body = piece.AddComponent<Rigidbody>();
                body.mass = 0.5f;
                body.linearVelocity = offset.normalized * 3f + Vector3.up * 2.5f;
                body.angularVelocity = Random.insideUnitSphere * 8f;
                Destroy(piece, DebrisLifeSec + (float)rng.NextDouble() * 0.5f);
            }
        }

        // Gone for the rules at once: no longer counted in the 150, nothing collides with it.
        private void StopCounting()
        {
            _broken = true;
            ActiveList.Remove(this);
            if (_colliders != null) _colliders.gameObject.SetActive(false);
        }

        // More cracks and a darker tone as resistance goes down.
        public void ShowDamage()
        {
            float f = Fraction;
            if (Mathf.Approximately(f, _shownFraction)) return;
            _shownFraction = f;
            int shown = Mathf.Clamp(Mathf.CeilToInt((1f - f) * CrackCount), 0, CrackCount);
            for (int i = 0; i < _cracks.Count; i++) _cracks[i].SetActive(i < shown);
            float k = Mathf.Lerp(0.65f, 1f, f);
            foreach (Renderer r in _parts)
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    Color c = mats[i].color;
                    _partBlock.SetColor("_BaseColor", new Color(c.r * k, c.g * k, c.b * k, c.a)); // glass keeps its transparency
                    r.SetPropertyBlock(f < 1f ? _partBlock : null, i); // intact pieces are drawn together
                }
            }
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
            _visual.localPosition = Shift();
            Color team = Team == Team.Blue ? blueColor : orangeColor;
            Material trim = Tinted(trimMaterial, team);
            _trim.sharedMaterial = trim;
            Material onFace = _doorPanelVisual != null ? Tinted(trimMaterial, Color.white) : trim; // a panel already has the team's color
            foreach (MeshFilter sign in _signs)
            {
                sign.sharedMesh = Team == Team.Blue ? blueSign : orangeSign;
                sign.GetComponent<Renderer>().sharedMaterial = onFace;
            }
            if (_doorPanelVisual == null) return;
            _doorPanelVisual.sharedMaterial = Tinted(trimMaterial, new Color(team.r * 0.75f, team.g * 0.75f, team.b * 0.75f));
        }

        // One material per color, shared by every piece: the renderer draws them together. A property block on each
        // strip cost a draw of its own (300 pieces: 415 material changes per frame, docs/QUALITY.md section 3).
        private static Material Tinted(Material source, Color color)
        {
            if (source == null) return null;
            if (TintedMaterials.TryGetValue(color, out Material mat) && mat != null) return mat;
            mat = new Material(source) { name = source.name + " (team)", hideFlags = HideFlags.DontSave };
            mat.SetColor("_BaseColor", color);
            TintedMaterials[color] = mat;
            return mat;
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
            Squash();
            SfxPlayer.PlayAt(kind == StructureKind.StoneWall ? Sfx.PlaceStone : Sfx.PlaceWood, transform.position + Vector3.up * 0.5f);
        }

        /// <summary>A short flattening of the visual (landing, a bounce on a trampoline).</summary>
        public void Squash() => _squashUntil = Time.time + SquashSec;

        private void Update()
        {
            if (_despawnAt >= 0f && Time.time >= _despawnAt && Net.HasAuthority)
            {
                _despawnAt = -1f;
                Net.Despawn(gameObject);
                return;
            }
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

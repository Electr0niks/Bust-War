using System.Collections.Generic;
using BustWars.Core.Building;
using BustWars.Core.Config;
using BustWars.Core.Inventory;
using BustWars.Core.Match;
using BustWars.Core.Math;
using BustWars.Game.Audio;
using BustWars.Game.Combat;
using BustWars.Game.Config;
using BustWars.Game.Economy;
using BustWars.Game.Inventory;
using BustWars.Game.Network;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.Building
{
    /// <summary>
    /// M4 (GDD section 9): building straight from the hotbar, no separate mode. With a piece in hand a
    /// see-through preview follows the crosshair, green if it can go there, red otherwise with the reason
    /// under the crosshair. Left click places it at once; R turns it a quarter. The host checks again and
    /// places it for everyone (the same rules run offline).
    /// </summary>
    public sealed class PlayerBuilder : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerInventoryHolder holder;
        [SerializeField] private Transform view;
        [SerializeField] private HeldItemView held;
        [SerializeField] private ItemCatalog catalog;
        [SerializeField] private Material ghostMaterial;
        [SerializeField] private Color okColor = new Color(0.3f, 1f, 0.4f, 0.4f);
        [SerializeField] private Color refusedColor = new Color(1f, 0.25f, 0.2f, 0.4f);
        [Tooltip("Direction arrow on the preview of a fan, slippery floor or trampoline: length and width (m), opacity.")]
        [SerializeField] private float arrowLengthM = 1.5f;
        [SerializeField] private float arrowWidthM = 0.2f;
        [SerializeField, Range(0f, 1f)] private float arrowAlpha = 0.85f;

        private readonly Dictionary<StructureKind, GameObject> _ghosts = new Dictionary<StructureKind, GameObject>();
        private readonly List<FlatVector> _protected = new List<FlatVector>();
        private BalanceConfig _balance;
        private CharacterController _body;
        private PlayerVitals _vitals;
        private PlayerActions _actions;
        private MaterialPropertyBlock _block;
        private MaterialPropertyBlock _arrowBlock;
        private GameObject _shown;
        private int _extraSteps;

        /// <summary>Text key under the crosshair (the hint, or why not), null when nothing to place.</summary>
        public string HintKey { get; private set; }
        public bool HintIsRefusal { get; private set; }

        private void Awake()
        {
            _balance = BalanceLoader.Current;
            if (_balance == null) { enabled = false; return; }
            _body = GetComponent<CharacterController>();
            _vitals = GetComponent<PlayerVitals>();
            _actions = GetComponent<PlayerActions>();
            _block = new MaterialPropertyBlock();
            _arrowBlock = new MaterialPropertyBlock();
        }

        private void OnDisable() => Show(null, false);

        private Team MyTeam => _vitals != null ? _vitals.Team : Team.Blue;

        // Spawn points, shops and launch pads never move: read once (the host also uses this for remote players).
        private List<FlatVector> ProtectedPoints()
        {
            if (_protected.Count > 0) return _protected;
            foreach (SpawnPoint s in FindObjectsByType<SpawnPoint>()) _protected.Add(Flat(s.transform.position));
            foreach (ShopCounter c in FindObjectsByType<ShopCounter>()) _protected.Add(Flat(c.transform.position));
            foreach (LaunchPad l in FindObjectsByType<LaunchPad>()) _protected.Add(Flat(l.transform.position));
            return _protected;
        }

        private static FlatVector Flat(Vector3 v) => new FlatVector(v.x, v.z);

        private void Update()
        {
            string id = holder.Inventory != null ? holder.Inventory.Selected.ItemId : null;
            bool dead = _vitals != null && _vitals.IsDead;
            if (!Pieces.TryKindOf(id, out StructureKind kind) || dead || input.MenuOpen)
            {
                Show(null, false);
                HintKey = null;
                return;
            }
            if (input.RotatePressed)
            {
                _extraSteps = (_extraSteps + 1) % 4;
                SfxPlayer.Play2D(Sfx.Rotate, 0.5f);
            }
            if (!Aim(kind, view.forward, _extraSteps, out Placement p, out PlacementResult result))
            {
                Show(null, false);
                HintKey = null;
                return;
            }
            bool ok = result == PlacementResult.Ok;
            if (result == PlacementResult.NotNearOwnBust && Bust.BustController.Of(MyTeam) == null) Show(null, false); // nowhere to show it
            else
            {
                Show(Ghost(kind), ok);
                _shown.transform.SetPositionAndRotation(p.Position, p.Rotation);
            }
            HintKey = !ok ? PlacementSolver.ReasonKey(result) : p.Wedge ? "build.wedge" : "build.hint";
            HintIsRefusal = !ok;

            if (!input.AttackPressed) return;
            if (!ok)
            {
                SfxPlayer.Play2D(Sfx.Denied, 0.5f);
                return;
            }
            int slot = holder.Inventory.SelectedIndex;
            if (held != null) held.PlaySwing();
            if (Net.HasAuthority) AuthorityPlace(slot, p.Position, p.YawDeg);
            else
            {
                // The piece leaves the hand at once; the host's inventory snapshot puts it back if refused.
                holder.Inventory.TakeOneFromSelected();
                holder.OnContentsChanged(-1);
                _actions.RequestPlace(slot, p.Position, p.YawDeg);
            }
        }

#if UNITY_EDITOR || DEBUG
        // Test only: "-bwautoplace 30" makes the local player place the first piece of its hotbar 30 s after
        // joining, 2 m ahead (automated network tests). The result goes to the log.
        private float _autoPlaceAt = float.MaxValue;

        private void Start()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-bwautoplace" && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out float sec))
                    _autoPlaceAt = Time.time + sec;
        }

        private void LateUpdate()
        {
            if (Time.time < _autoPlaceAt) return;
            _autoPlaceAt = float.MaxValue;
            var inv = holder.Inventory;
            for (int i = 0; i < inv.SlotCount; i++)
            {
                if (!Pieces.TryKindOf(inv[i].ItemId, out StructureKind kind)) continue;
                Vector3 flat = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
                Vector3 look = (flat * 2f + Vector3.down * 1.6f).normalized;
                if (!Aim(kind, look, 0, out Placement p, out PlacementResult result))
                {
                    Debug.Log("autoplace: nothing aimed");
                    return;
                }
                Debug.Log($"autoplace: {kind} at {p.Position} yaw {p.YawDeg} -> {result}");
                if (result != PlacementResult.Ok) return;
                inv.Select(i);
                if (Net.HasAuthority) AuthorityPlace(i, p.Position, p.YawDeg);
                else
                {
                    inv.TakeOneFromSelected();
                    holder.OnContentsChanged(-1);
                    _actions.RequestPlace(i, p.Position, p.YawDeg);
                }
                return;
            }
        }
#endif

        // Where the piece would go and whether it can: aimed, or fitted onto the team's bust (bell, net).
        private bool Aim(StructureKind kind, Vector3 look, int extraSteps, out Placement p, out PlacementResult result)
        {
            result = PlacementResult.Ok;
            if (Pieces.AttachesToBust(kind))
            {
                if (!PlacementSolver.TryBustAnchor(_balance, kind, MyTeam, transform.position, out p, out bool near)) return false;
                result = near ? PlacementSolver.Check(_balance, p, MyTeam, ProtectedPoints()) : PlacementResult.NotNearOwnBust;
                return true;
            }
            if (!PlacementSolver.TryAim(_balance, kind, view.position, look, extraSteps, _body, out p)) return false;
            result = PlacementSolver.Check(_balance, p, MyTeam, ProtectedPoints());
            return true;
        }

        /// <summary>
        /// Rules of a placement (offline or host), from the position and yaw the builder's preview showed:
        /// within reach, the piece in that slot, the limits and nothing in the way. Returns whether it was placed.
        /// </summary>
        public bool AuthorityPlace(int slot, Vector3 position, float yawDeg)
        {
            var inv = holder.Inventory;
            if (slot < 0 || slot >= inv.SlotCount || (_vitals != null && _vitals.IsDead)) return false;
            string id = inv[slot].ItemId;
            if (!Pieces.TryKindOf(id, out StructureKind kind)) return false;
            Placement p;
            PlacementResult result;
            if (Pieces.AttachesToBust(kind))
            {
                // Never where the client says: always the team's own bust, if the builder is close enough.
                if (!PlacementSolver.TryBustAnchor(_balance, kind, MyTeam, transform.position, out p, out bool near)) return false;
                result = near ? PlacementSolver.Check(_balance, p, MyTeam, ProtectedPoints()) : PlacementResult.NotNearOwnBust;
            }
            else
            {
                float reach = Mathf.Max(_balance.building.reachM, _balance.building.stackReachM) + 2f; // the eyes, the piece's size and latency
                if ((position - transform.position).sqrMagnitude > reach * reach) return false;
                p = new Placement(kind, position, Mathf.Repeat(yawDeg, 360f));
                result = PlacementSolver.Check(_balance, p, MyTeam, ProtectedPoints());
            }
            if (result != PlacementResult.Ok)
            {
                holder.OnRefused(PlacementSolver.ReasonKey(result));
                return false;
            }
            if (!catalog.TryGet(id, out ItemCatalog.Entry entry) || entry.structure == null)
            {
                Debug.LogError($"PlayerBuilder: no piece prefab for '{id}' in the catalog.", this);
                return false;
            }
            inv.Select(slot);
            inv.TakeOneFromSelected();
            Structure piece = Net.Spawn(entry.structure, p.Position, p.Rotation);
            if (piece != null)
            {
                piece.AuthoritySetTeam(MyTeam);
                piece.AnnouncePlaced();
            }
            if (_vitals != null) _vitals.AuthorityNotifyAction(); // building ends the spawn invulnerability
            Match.MatchStats.PiecePlaced(_vitals);
            holder.OnContentsChanged(-1);
            if (Net.IsOnline && _actions != null)
            {
                _actions.SendInventoryToOwner();
                _actions.AnnounceGesture();
            }
            return true;
        }

        // ---- Preview (local player only) ----

        private GameObject Ghost(StructureKind kind)
        {
            if (_ghosts.TryGetValue(kind, out GameObject ghost)) return ghost;
            ghost = new GameObject($"Preview_{kind}");
            var bounds = new Bounds();
            bool first = true;
            foreach (PieceBox box in PieceShapes.Boxes(_balance, kind))
            {
                var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(part.GetComponent<Collider>());
                part.transform.SetParent(ghost.transform, false);
                part.transform.localPosition = box.Center;
                part.transform.localRotation = box.Rotation;
                part.transform.localScale = box.Size + Vector3.one * 0.02f;
                var r = part.GetComponent<Renderer>();
                if (ghostMaterial != null) r.sharedMaterial = ghostMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var extent = new Bounds(box.Center, box.Rotation * box.Size);
                extent.extents = new Vector3(Mathf.Abs(extent.extents.x), Mathf.Abs(extent.extents.y), Mathf.Abs(extent.extents.z));
                if (first) bounds = extent; else bounds.Encapsulate(extent);
                first = false;
            }
            if (PreviewArrow.Needed(kind))
            {
                PreviewArrow.Build(ghost.transform, kind, bounds, _balance.defenses, arrowLengthM, arrowWidthM);
                if (ghostMaterial != null)
                    foreach (Renderer r in ghost.GetComponentsInChildren<Renderer>())
                        if (r.name == PreviewArrow.PartName) r.sharedMaterial = ghostMaterial;
            }
            ghost.SetActive(false);
            _ghosts[kind] = ghost;
            return ghost;
        }

        private void Show(GameObject ghost, bool ok)
        {
            if (_shown != ghost)
            {
                if (_shown != null) _shown.SetActive(false);
                _shown = ghost;
                if (_shown != null) _shown.SetActive(true);
            }
            if (_shown == null) return;
            Color color = ok ? okColor : refusedColor;
            _block.SetColor("_BaseColor", color);
            color.a = arrowAlpha; // the arrow stands out from the see-through piece
            _arrowBlock.SetColor("_BaseColor", color);
            foreach (Renderer r in _shown.GetComponentsInChildren<Renderer>())
                r.SetPropertyBlock(r.name == PreviewArrow.PartName ? _arrowBlock : _block);
        }

        private void OnDestroy()
        {
            foreach (GameObject g in _ghosts.Values) if (g != null) Destroy(g);
        }
    }
}

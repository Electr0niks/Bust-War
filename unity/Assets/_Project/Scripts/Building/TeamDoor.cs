using BustWars.Core.Building;
using BustWars.Core.Config;
using BustWars.Game.Audio;
using BustWars.Game.Config;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.Building
{
    /// <summary>
    /// M4: a team door (GDD section 9). Its leaf only stops the other team: on every machine, the leaf's
    /// collider ignores the bodies of its own team. The leaf rolls up when a teammate comes near (visual only).
    /// </summary>
    [RequireComponent(typeof(Structure))]
    public sealed class TeamDoor : MonoBehaviour
    {
        private const float RollSpeed = 4f;   // share of the leaf per second
        private const float RolledScale = 0.12f;

        private Structure _piece;
        private float _openDistance = 2f;
        private float _open;      // 0 closed .. 1 rolled up
        private bool _wasOpening;
        private Vector3 _leafPos;
        private Vector3 _leafScale;

        private void Start()
        {
            _piece = GetComponent<Structure>();
            BalanceConfig cfg = BalanceLoader.Current;
            if (cfg != null) _openDistance = cfg.defenses.doorOpenDistanceM;
            if (_piece.DoorPanelVisual != null)
            {
                _leafPos = _piece.DoorPanelVisual.transform.localPosition;
                _leafScale = _piece.DoorPanelVisual.transform.localScale;
            }
        }

        private void Update()
        {
            Collider leaf = _piece != null ? _piece.DoorPanel : null;
            if (leaf == null || !leaf.enabled || !leaf.gameObject.activeInHierarchy) return; // broken
            bool teammateNear = false;
            var players = PlayerMotor.All;
            for (int i = 0; i < players.Count; i++)
            {
                PlayerMotor p = players[i];
                if (p.Controller == null || !p.Controller.enabled) continue; // dead: no body to let through
                bool blocked = DefenseRules.ActsOn(StructureKind.TeamDoor, _piece.Team, p.Team);
                Physics.IgnoreCollision(leaf, p.Controller, !blocked);
                if (!blocked && (p.transform.position - transform.position).sqrMagnitude < _openDistance * _openDistance)
                    teammateNear = true;
            }
            Roll(teammateNear);
        }

        private void Roll(bool opening)
        {
            if (opening && !_wasOpening) SfxPlayer.PlayAt(Sfx.DoorRoll, transform.position + Vector3.up, 0.6f);
            _wasOpening = opening;
            float target = opening ? 1f : 0f;
            if (Mathf.Approximately(_open, target) || _piece.DoorPanelVisual == null) return;
            _open = Mathf.MoveTowards(_open, target, RollSpeed * Time.deltaTime);
            // The leaf shrinks up into the lintel.
            float k = Mathf.Lerp(1f, RolledScale, _open);
            Transform t = _piece.DoorPanelVisual.transform;
            t.localScale = new Vector3(_leafScale.x, _leafScale.y * k, _leafScale.z);
            t.localPosition = new Vector3(_leafPos.x, _leafPos.y + _leafScale.y * (1f - k) * 0.5f, _leafPos.z);
        }
    }
}

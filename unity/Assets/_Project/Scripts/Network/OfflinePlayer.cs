using UnityEngine;

namespace BustWars.Game.Network
{
    /// <summary>Scenes without network (Movement_Test): the player placed in the scene is the local one.</summary>
    [RequireComponent(typeof(PlayerRigToggle))]
    [DefaultExecutionOrder(-500)]
    public sealed class OfflinePlayer : MonoBehaviour
    {
        private void Awake() => GetComponent<PlayerRigToggle>().SetLocal(true);
    }
}

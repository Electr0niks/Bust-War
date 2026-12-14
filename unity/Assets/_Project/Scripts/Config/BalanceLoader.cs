using BustWars.Core.Config;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.Config
{
    /// <summary>
    /// Reads balance.json once at startup (GDD section 0: one config file, no values in code).
    /// Put it in the scene and drag balance.json into the field.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    [NoAutoStaticsCleanup] // Current is reset by ResetStatics below.
    public sealed class BalanceLoader : MonoBehaviour
    {
        [SerializeField] private TextAsset balanceJson;

        public static BalanceConfig Current { get; private set; }

        // Reset between play sessions when domain reload is disabled.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        private void Awake() => Load();

        public void Load()
        {
            if (balanceJson == null)
            {
                Debug.LogError("BalanceLoader: drag balance.json into the 'Balance Json' field.", this);
                return;
            }
            Current = JsonUtility.FromJson<BalanceConfig>(balanceJson.text);
            Debug.Log("Balance loaded");
        }
    }
}

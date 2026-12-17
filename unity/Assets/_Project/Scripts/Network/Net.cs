using FishNet.Managing;
using UnityEngine;

namespace BustWars.Game.Network
{
    /// <summary>
    /// One question asked everywhere in the gameplay code: does this machine decide what happens?
    /// True offline (solo scenes) and on the host; false on a client, which only asks the host and shows.
    /// </summary>
    public static class Net
    {
        // Looked up quietly: InstanceFinder logs a message on every call when a scene has no NetworkManager
        // (offline scenes such as Movement_Test call this every frame).
        private static NetworkManager Manager =>
            NetworkManager.Instances.Count > 0 ? NetworkManager.Instances[0] : null;

        private static bool IsServerStarted => Manager is NetworkManager m && m.IsServerStarted;

        /// <summary>A FishNet session is running on this machine (as server, client or both).</summary>
        public static bool IsOnline => Manager is NetworkManager m && (m.IsServerStarted || m.IsClientStarted);

        /// <summary>This machine runs the rules: offline, or the host.</summary>
        public static bool HasAuthority => !IsOnline || IsServerStarted;

        /// <summary>Creates an object for everyone (spawned to all clients when online).</summary>
        public static T Spawn<T>(T prefab, Vector3 position, Quaternion rotation) where T : Component
        {
            T instance = Object.Instantiate(prefab, position, rotation);
            if (IsServerStarted) Manager.ServerManager.Spawn(instance.gameObject);
            return instance;
        }

        /// <summary>
        /// Client: an object moved by the host. Its own physics must not touch it: with interpolation on, the local
        /// physics and the network pulled it back and forth every frame.
        /// </summary>
        public static void FollowHost(Rigidbody body)
        {
            body.interpolation = RigidbodyInterpolation.None;
            body.isKinematic = true;
            if (body.TryGetComponent(out FishNet.Component.Transforming.NetworkTransform moved) && Config.BalanceLoader.Current != null)
                moved.SetInterpolation((ushort)Config.BalanceLoader.Current.network.itemBufferTicks);
        }

        /// <summary>Removes an object for everyone.</summary>
        public static void Despawn(GameObject go)
        {
            if (IsServerStarted && go.TryGetComponent(out FishNet.Object.NetworkObject nob) && nob.IsSpawned)
                Manager.ServerManager.Despawn(go);
            else
                Object.Destroy(go);
        }
    }
}

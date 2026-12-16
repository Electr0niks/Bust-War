using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BustWars.Game.Ambient
{
    /// <summary>The camera that shows the game now: the player's, or the one of the main menu.</summary>
    [NoAutoStaticsCleanup] // Reset by ResetStatics below.
    public static class Viewpoint
    {
        private static Camera _camera;
        private static readonly Camera[] Found = new Camera[4];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _camera = null;

        /// <summary>Null when nothing is shown.</summary>
        public static Transform Current
        {
            get
            {
                if (_camera == null || !_camera.isActiveAndEnabled)
                {
                    _camera = Camera.main;
                    if (_camera == null && Camera.allCamerasCount <= Found.Length && Camera.GetAllCameras(Found) > 0) _camera = Found[0];
                }
                return _camera != null ? _camera.transform : null;
            }
        }
    }
}

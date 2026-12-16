using System;
using System.Collections.Generic;
using BustWars.Core.Match;
using BustWars.Game.Bust;
using UnityEngine;

namespace BustWars.Game.Match
{
    /// <summary>
    /// M5: the slow-motion replay of the bust's fall (GDD sections 3 and 11.2), the only replay the game makes.
    /// Every machine records where the busts were over the last seconds; once the fall is over, a copy of the
    /// fallen bust plays it again slowly in front of a camera turning around it. Nothing goes over the network.
    /// </summary>
    public sealed class FallReplay : MonoBehaviour
    {
        [Tooltip("Recorded before the bust tips over.")]
        [SerializeField] private float beforeSec = 0.4f;
        [Tooltip("Recorded after it tips over (the replay starts once this is over).")]
        [SerializeField] private float afterSec = 1.6f;
        [Tooltip("Length of the replay on screen (GDD: 3 s).")]
        [SerializeField] private float replaySec = 3f;
        [SerializeField] private float cameraDistanceM = 9f;
        [SerializeField] private float cameraHeightM = 3.5f;
        [SerializeField] private float orbitDeg = 50f;

        private struct Pose
        {
            public float Time;
            public Vector3 Position;
            public Quaternion Rotation;
        }

        private readonly Dictionary<BustController, List<Pose>> _history = new Dictionary<BustController, List<Pose>>();
        private readonly Dictionary<BustController, float> _fellAt = new Dictionary<BustController, float>();
        private MatchDirector _director;
        private enum State { Idle, Waiting, Playing, Done }

        private BustController _fallen;
        private State _state;
        private float _endedAt;
        private float _replayStart;
        private GameObject _copy;
        private Camera _camera;
        private Renderer[] _hidden;

        /// <summary>The replay is on screen.</summary>
        public bool Playing => _camera != null;

        /// <summary>The replay is over (or there was none) for the match that just ended.</summary>
        public bool Done => _state == State.Done;

        /// <summary>The replay is over (or there was none): the results can show. Every machine.</summary>
        public event Action Finished;

        private void Start()
        {
            _director = GetComponent<MatchDirector>();
            if (_director == null) { enabled = false; return; }
            _director.Ended += OnEnded;
            _director.Restarted += OnRestarted;
        }

        private void OnDestroy()
        {
            if (_director != null)
            {
                _director.Ended -= OnEnded;
                _director.Restarted -= OnRestarted;
            }
            Stop();
        }

        private void LateUpdate()
        {
            float now = Time.time;
            var busts = BustController.All;
            for (int i = 0; i < busts.Count; i++) // a foreach on the interface would allocate every frame
            {
                BustController bust = busts[i];
                if (!_history.TryGetValue(bust, out List<Pose> poses)) _history[bust] = poses = new List<Pose>(256);
                poses.Add(new Pose { Time = now, Position = bust.transform.position, Rotation = bust.transform.rotation });
                // Keep a little more than one replay's worth, except what the replay still needs.
                float keep = now - (beforeSec + afterSec + replaySec + 1f);
                int old = 0;
                while (old < poses.Count && poses[old].Time < keep) old++;
                if (old > 0 && (bust != _fallen || _state == State.Idle || _state == State.Done)) poses.RemoveRange(0, old);
                if (bust.HasFallen && !_fellAt.ContainsKey(bust)) _fellAt[bust] = now;
                if (!bust.HasFallen) _fellAt.Remove(bust);
            }

            if (_state == State.Waiting)
            {
                if (_fellAt.TryGetValue(_fallen, out float fell))
                {
                    // Joined after the fall: nothing recorded to replay.
                    if (_history[_fallen][0].Time > fell - 0.1f) Finish();
                    else if (now >= fell + afterSec) Begin();
                }
                else if (now - _endedAt > 3f) Finish(); // the fall never showed up here
            }
            else if (_state == State.Playing) Play(now);
        }

        // A match ended: replay the fall of the loser's bust (a late joiner sees no replay).
        private void OnEnded(Team winner)
        {
            Team loser = winner == Team.Blue ? Team.Orange : Team.Blue;
            _fallen = BustController.Of(loser);
            _endedAt = Time.time;
            _state = State.Waiting;
            if (_fallen == null || !_history.ContainsKey(_fallen)) Finish();
        }

        private void OnRestarted()
        {
            Stop();
            _state = State.Idle;
            _fallen = null;
        }

        private void Begin()
        {
            _state = State.Playing;
            _replayStart = Time.time;
            if (_fallen.TryGetComponent(out BustusShatter shatter)) shatter.ShowForReplay(true);
            _copy = CopyLook(_fallen.gameObject);
            _hidden = _fallen.GetComponentsInChildren<Renderer>();
            foreach (Renderer r in _hidden) r.enabled = false;
            var go = new GameObject("FallReplayCamera");
            _camera = go.AddComponent<Camera>();
            _camera.depth = 50f; // over the player's camera
            _camera.fieldOfView = 50f;
            _camera.cullingMask = ~LayerMask.GetMask(Combat.FirstPersonHands.Layer);
        }

        private void Play(float now)
        {
            float t = Mathf.Clamp01((now - _replayStart) / replaySec);
            float fell = _fellAt.TryGetValue(_fallen, out float f) ? f : now;
            float at = Mathf.Lerp(fell - beforeSec, fell + afterSec, t);
            Pose pose = PoseAt(_history[_fallen], at);
            _copy.transform.SetPositionAndRotation(pose.Position, pose.Rotation);

            // Turn slowly around the bust, from the side the map's middle is on.
            Vector3 home = _fallen.PedestalBase;
            Vector3 inward = -_fallen.Outward;
            Vector3 side = Quaternion.Euler(0f, Mathf.Lerp(-orbitDeg, orbitDeg, t) * 0.5f + 35f, 0f) * inward;
            _camera.transform.position = home + side * cameraDistanceM + Vector3.up * cameraHeightM;
            _camera.transform.LookAt(Vector3.Lerp(home + Vector3.up * 2f, pose.Position, 0.5f));
            if (t >= 1f) Finish();
        }

        private static Pose PoseAt(List<Pose> poses, float time)
        {
            if (poses.Count == 0) return default;
            if (time <= poses[0].Time) return poses[0];
            for (int i = 1; i < poses.Count; i++)
            {
                if (poses[i].Time < time) continue;
                Pose a = poses[i - 1], b = poses[i];
                float k = b.Time > a.Time ? (time - a.Time) / (b.Time - a.Time) : 1f;
                return new Pose { Time = time, Position = Vector3.Lerp(a.Position, b.Position, k), Rotation = Quaternion.Slerp(a.Rotation, b.Rotation, k) };
            }
            return poses[poses.Count - 1];
        }

        // Only the look: meshes and materials, no colliders, scripts or network.
        private static GameObject CopyLook(GameObject source)
        {
            var root = new GameObject("FallReplayBust");
            root.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            foreach (MeshRenderer mr in source.GetComponentsInChildren<MeshRenderer>())
            {
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var part = new GameObject(mr.name);
                part.transform.SetParent(root.transform, false);
                part.transform.localPosition = source.transform.InverseTransformPoint(mr.transform.position);
                part.transform.localRotation = Quaternion.Inverse(source.transform.rotation) * mr.transform.rotation;
                part.transform.localScale = mr.transform.lossyScale;
                part.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                part.AddComponent<MeshRenderer>().sharedMaterials = mr.sharedMaterials;
            }
            return root;
        }

        private void Finish()
        {
            Stop();
            _state = State.Done;
            Finished?.Invoke();
        }

        private void Stop()
        {
            if (_camera != null) Destroy(_camera.gameObject);
            if (_copy != null) Destroy(_copy);
            if (_hidden != null)
            {
                foreach (Renderer r in _hidden)
                    if (r != null) r.enabled = true;
                if (_fallen != null && _fallen.TryGetComponent(out BustusShatter shatter)) shatter.ShowForReplay(false);
            }
            _camera = null;
            _copy = null;
            _hidden = null;
        }
    }
}

using BustWars.Core.Match;
using UnityEngine;

namespace BustWars.Game.Match
{
    /// <summary>
    /// M6: in the sudden death, small bits of cliff come off under the islands and fall into the void (GDD
    /// section 11). Only for show, on each machine: no collider, nothing sent.
    /// </summary>
    public sealed class CliffCrumble : MonoBehaviour
    {
        [SerializeField] private Mesh mesh;
        [SerializeField] private Material material;
        [SerializeField] private int poolSize = 10;
        [SerializeField] private Vector2 everySec = new Vector2(0.4f, 1.4f);
        [SerializeField] private Vector2 sizeM = new Vector2(0.4f, 1.3f);
        [SerializeField] private float gravity = 9f;
        [SerializeField] private float goneBelowY = -90f;
        [Tooltip("Where chunks come off: island middle (x, height) and half width.")]
        [SerializeField] private Vector3[] cliffs = { new Vector3(-50f, -4f, 10f), new Vector3(50f, -4f, 10f), new Vector3(0f, -2f, 9f) };

        private Transform[] _chunks;
        private float[] _fall;
        private Vector3[] _spin;
        private float _next;

        private void Start()
        {
            _chunks = new Transform[poolSize];
            _fall = new float[poolSize];
            _spin = new Vector3[poolSize];
            for (int i = 0; i < poolSize; i++)
            {
                var go = new GameObject("CliffChunk_" + i);
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = material;
                go.SetActive(false);
                _chunks[i] = go.transform;
            }
        }

        private void Update()
        {
            bool crumbling = MatchDirector.PhaseNow == MatchPhase.SuddenDeath;
            bool drop = crumbling && Time.time >= _next;
            for (int i = 0; i < _chunks.Length; i++)
            {
                Transform c = _chunks[i];
                if (!c.gameObject.activeSelf)
                {
                    if (drop) { drop = false; Drop(i); }
                    continue;
                }
                _fall[i] += gravity * Time.deltaTime;
                c.position += Vector3.down * (_fall[i] * Time.deltaTime);
                c.Rotate(_spin[i] * Time.deltaTime, Space.World);
                if (c.position.y < goneBelowY) c.gameObject.SetActive(false);
            }
        }

        private void Drop(int i)
        {
            _next = Time.time + Random.Range(everySec.x, everySec.y);
            Vector3 cliff = cliffs[Random.Range(0, cliffs.Length)];
            float a = Random.value * Mathf.PI * 2f;
            _chunks[i].position = new Vector3(cliff.x + Mathf.Cos(a) * cliff.z, cliff.y, Mathf.Sin(a) * cliff.z);
            _chunks[i].localScale = Vector3.one * Random.Range(sizeM.x, sizeM.y);
            _fall[i] = 0f;
            _spin[i] = Random.insideUnitSphere * 120f;
            _chunks[i].gameObject.SetActive(true);
        }
    }
}

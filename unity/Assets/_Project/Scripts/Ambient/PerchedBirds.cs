using BustWars.Game.Audio;
using BustWars.Game.Match;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.Ambient
{
    /// <summary>
    /// Birds standing on the columns and the gates: they look around, fly away when a player comes close or when the
    /// storm breaks, and come back once it is quiet. Only for show, on each machine.
    /// </summary>
    public sealed class PerchedBirds : MonoBehaviour
    {
        [SerializeField] private Bird birdTemplate;
        [SerializeField] private Vector3[] perches = new Vector3[0];
        [SerializeField] private float scareDistanceM = 6f;
        [SerializeField] private float returnDistanceM = 11f;
        [SerializeField] private float fleeSec = 7f;
        [SerializeField] private float flightSpeed = 10f;
        [SerializeField] private float returnSec = 5f;
        [SerializeField] private Vector2 awaySec = new Vector2(10f, 28f);
        [SerializeField] private Vector2 chirpEverySec = new Vector2(12f, 35f);
        [SerializeField] private float birdScale = 1.15f;

        private enum State { Perched, Fleeing, Away, Returning }

        private sealed class Guest
        {
            public Bird Bird;
            public Vector3 Perch, From, Velocity;
            public State State;
            public float Since, Until, Phase, NextHop, NextChirp, Yaw;
        }

        private Guest[] _guests;
        private float _nextCheck;

        private void Start()
        {
            _guests = new Guest[perches.Length];
            for (int i = 0; i < perches.Length; i++)
            {
                var g = new Guest { Bird = Instantiate(birdTemplate, transform), Perch = perches[i], Phase = i * 0.37f };
                g.Bird.transform.localScale = Vector3.one * birdScale;
                g.Bird.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                g.Bird.gameObject.SetActive(true);
                g.NextChirp = Time.time + Random.Range(2f, chirpEverySec.y);
                Land(g);
                _guests[i] = g;
            }
        }

        private void Update()
        {
            bool check = Time.time >= _nextCheck;
            if (check) _nextCheck = Time.time + 0.15f;
            bool storm = PhaseAmbience.MoodNow > 1.2f;
            foreach (Guest g in _guests)
            {
                switch (g.State)
                {
                    case State.Perched: Stand(g, check, storm); break;
                    case State.Fleeing: Flee(g); break;
                    case State.Returning: Return(g, check); break;
                    default:
                        if (Time.time < g.Until || storm) break;
                        if (TryFindPlayer(g.Perch, returnDistanceM, out _)) g.Until = Time.time + 2f;
                        else ComeBack(g);
                        break;
                }
            }
        }

        private void Stand(Guest g, bool check, bool storm)
        {
            if (check)
            {
                if (TryFindPlayer(g.Perch, scareDistanceM, out Vector3 scare)) { TakeOff(g, g.Perch - scare); return; }
                if (storm) { TakeOff(g, Random.insideUnitSphere); return; }
            }
            if (Time.time >= g.NextHop)
            {
                g.NextHop = Time.time + Random.Range(0.6f, 4f);
                g.Since = Time.time;
                g.Yaw += Random.Range(-70f, 70f);
            }
            // A little hop while it turns, and it pecks now and then.
            float hop = Mathf.Clamp01((Time.time - g.Since) / 0.22f);
            float peck = Mathf.Max(0f, Mathf.Sin(Time.time * 1.3f + g.Phase * 20f) - 0.8f) * 5f * Mathf.Abs(Mathf.Sin(Time.time * 11f));
            Transform t = g.Bird.transform;
            t.position = g.Perch + Vector3.up * (Mathf.Sin(hop * Mathf.PI) * 0.08f);
            t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(peck * 28f, g.Yaw, 0f), 1f - Mathf.Exp(-Time.deltaTime * 16f));
            if (Time.time < g.NextChirp) return;
            g.NextChirp = Time.time + Random.Range(chirpEverySec.x, chirpEverySec.y);
            SfxPlayer.PlayAt(Sfx.BirdChirp, g.Perch, 0.35f);
        }

        private static void TakeOff(Guest g, Vector3 away)
        {
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
            g.State = State.Fleeing;
            g.Since = Time.time;
            g.Velocity = Quaternion.Euler(0f, Random.Range(-35f, 35f), 0f) * away.normalized * 3f + Vector3.up * 4.5f;
            SfxPlayer.PlayAt(Sfx.WingFlap, g.Perch, 0.6f);
        }

        private void Flee(Guest g)
        {
            Vector3 flat = new Vector3(g.Velocity.x, 0f, g.Velocity.z).normalized;
            g.Velocity = Vector3.MoveTowards(g.Velocity, flat * flightSpeed + Vector3.up * 3.2f, Time.deltaTime * 7f);
            Advance(g, g.Bird.transform.position + g.Velocity * Time.deltaTime, 5.5f);
            if (Time.time < g.Since + fleeSec) return;
            g.State = State.Away;
            g.Until = Time.time + Random.Range(awaySec.x, awaySec.y);
            g.Bird.gameObject.SetActive(false);
        }

        private static void ComeBack(Guest g)
        {
            Vector3 dir = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            g.From = g.Perch + dir * 45f + Vector3.up * 18f;
            g.Bird.transform.SetPositionAndRotation(g.From, Quaternion.LookRotation(-dir));
            g.Bird.gameObject.SetActive(true);
            g.State = State.Returning;
            g.Since = Time.time;
        }

        private void Return(Guest g, bool check)
        {
            float k = Mathf.Clamp01((Time.time - g.Since) / returnSec);
            if (check && k > 0.5f && TryFindPlayer(g.Perch, scareDistanceM, out Vector3 scare)) { TakeOff(g, g.Perch - scare); return; }
            float ease = 1f - (1f - k) * (1f - k);
            Vector3 to = Vector3.Lerp(g.From, g.Perch, ease);
            Advance(g, to, Mathf.Lerp(3f, 6f, k));
            if (k >= 1f) Land(g);
        }

        private static void Advance(Guest g, Vector3 to, float beatsPerSec)
        {
            Transform t = g.Bird.transform;
            Vector3 step = to - t.position;
            if (step.sqrMagnitude > 1e-8f) t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(step), 1f - Mathf.Exp(-Time.deltaTime * 10f));
            t.position = to;
            g.Phase += Time.deltaTime * beatsPerSec;
            g.Bird.Flap(g.Phase, 1f);
        }

        private static void Land(Guest g)
        {
            g.State = State.Perched;
            g.NextHop = Time.time + 0.5f;
            g.Yaw = g.Bird.transform.eulerAngles.y;
            g.Bird.transform.SetPositionAndRotation(g.Perch, Quaternion.Euler(0f, g.Yaw, 0f));
            g.Bird.Fold();
        }

        private static bool TryFindPlayer(Vector3 around, float distance, out Vector3 at)
        {
            var players = PlayerMotor.All;
            for (int i = 0; i < players.Count; i++)
            {
                at = players[i].transform.position;
                if ((at - around).sqrMagnitude < distance * distance) return true;
            }
            at = default;
            return false;
        }
    }
}

using BustWars.Core.Building;
using BustWars.Core.Bust;
using BustWars.Core.Config;
using BustWars.Core.Match;
using BustWars.Game.Ambient;
using BustWars.Game.Audio;
using BustWars.Game.Building;
using BustWars.Game.Config;
using BustWars.Game.Match;
using BustWars.Game.Network;
using BustWars.Game.Player;
using UnityEngine;

namespace BustWars.Game.Bust
{
    /// <summary>
    /// M6: Bustus is a character (GDD section 11.1). His face follows the tilt every machine already knows
    /// (no extra sync), his eyes follow the nearest opponent, and he reacts to hits, to the safety net, to the
    /// glass bell, to being straightened and to the end of the match. Purely visual and audible.
    /// </summary>
    [RequireComponent(typeof(BustController))]
    public sealed class BustusFace : MonoBehaviour
    {
        [SerializeField] private Transform head;
        [SerializeField] private Transform nose;
        [SerializeField] private Transform mouth;
        [SerializeField] private Transform chin;
        [SerializeField] private Transform[] eyes = new Transform[0];  // left, right
        [SerializeField] private Transform[] lids = new Transform[0];
        [SerializeField] private Transform[] brows = new Transform[0];
        [SerializeField] private Transform[] sweat = new Transform[0];
        [SerializeField] private GameObject cracks;
        [Header("Feel")]
        [SerializeField] private float blendSpeed = 12f;
        [SerializeField] private float grimaceSec = 0.5f;
        [SerializeField] private float netReactionSec = 2.4f;
        [SerializeField] private float reliefSec = 1.6f;
        [SerializeField] private float noticeDistanceM = 9f;
        [SerializeField] private float noticeEverySec = 14f;
        [SerializeField] private float complainEverySec = 6f;
        [SerializeField] private float maxEyeYawDeg = 38f;
        [SerializeField] private float maxEyePitchDeg = 25f;

        [Header("When nobody comes")]
        [SerializeField] private Vector2 blinkEverySec = new Vector2(1.8f, 5.5f);
        [SerializeField] private float blinkSec = 0.16f;
        [SerializeField] private Vector2 yawnEverySec = new Vector2(30f, 75f);
        [SerializeField] private float yawnSec = 2.1f;
        [SerializeField] private float aloneDistanceM = 16f;
        [SerializeField] private float birdDistanceM = 75f;
        [SerializeField] private float birdEyePitchDeg = 38f;

        private enum Reaction { None, Grimace, Incredulous, Relief, Yawn }

        // One expression. Brow tilt: negative frowns, positive looks scared. Lid: 0 open, 1 closed.
        private struct Expression
        {
            public float BrowTilt, BrowLift, Lid, MouthWidth, MouthHeight, MouthTilt, Shake;

            public Expression(float browTilt, float browLift, float lid, float mouthWidth, float mouthHeight, float mouthTilt, float shake)
            {
                BrowTilt = browTilt; BrowLift = browLift; Lid = lid;
                MouthWidth = mouthWidth; MouthHeight = mouthHeight; MouthTilt = mouthTilt; Shake = shake;
            }

            public static Expression Blend(in Expression a, in Expression b, float t) => new Expression(
                Mathf.Lerp(a.BrowTilt, b.BrowTilt, t), Mathf.Lerp(a.BrowLift, b.BrowLift, t), Mathf.Lerp(a.Lid, b.Lid, t),
                Mathf.Lerp(a.MouthWidth, b.MouthWidth, t), Mathf.Lerp(a.MouthHeight, b.MouthHeight, t),
                Mathf.Lerp(a.MouthTilt, b.MouthTilt, t), Mathf.Lerp(a.Shake, b.Shake, t));
        }

        private BustController _bust;
        private BalanceConfig _balance;
        private MatchDirector _director;
        private Expression _shown;
        private Reaction _reaction;
        private float _reactionUntil;
        private bool _laughed;
        private bool _won;
        private BustMood _mood;
        private float _nextComplaint, _nextNotice, _lastHitAt = -10f, _nextLook;
        private bool _underBell;
        private PlayerMotor _watched;
        private Transform _bird; // in the sky, when there is nothing better to look at
        private float _nextBlink, _nextYawn;
        private Quaternion _headRest;
        private Vector3 _headPos, _chinPos;
        private readonly Vector3[] _browPos = new Vector3[2];
        private Vector3[] _sweatPos;

        public BustMood Mood => _mood;

        private void Awake()
        {
            _bust = GetComponent<BustController>();
            _balance = BalanceLoader.Current;
            if (_balance == null || head == null) { enabled = false; return; }
            RememberRest();
            _shown = ForMood(BustMood.Haughty);
            _nextBlink = Time.time + Random.Range(0f, blinkEverySec.y);
            _nextYawn = Time.time + Random.Range(yawnEverySec.x * 0.5f, yawnEverySec.y);
        }

        private void RememberRest()
        {
            _headRest = head.localRotation;
            _headPos = head.localPosition;
            _chinPos = chin.localPosition;
            for (int i = 0; i < 2; i++) _browPos[i] = brows[i].localPosition;
            _sweatPos = new Vector3[sweat.Length];
            for (int i = 0; i < sweat.Length; i++) _sweatPos[i] = sweat[i].localPosition;
        }

#if UNITY_EDITOR
        /// <summary>Holds one expression, for the portraits of the interface (taken outside Play mode).</summary>
        public void PoseForPicture(BustMood mood)
        {
            RememberRest();
            Expression e = ForMood(mood);
            e.Shake = 0f;
            Show(e);
            bool sweats = mood == BustMood.Panicked || mood == BustMood.Terrified;
            foreach (Transform drop in sweat)
            {
                drop.gameObject.SetActive(sweats);
                drop.localScale = Vector3.one * 2f; // still visible in a small portrait
            }
        }
#endif

        private void OnEnable()
        {
            if (_bust == null) return;
            _bust.Hit += OnHit;
            _bust.Fallen += OnFallen;
            _bust.WasReset += OnReset;
        }

        private void OnDisable()
        {
            if (_bust == null) return;
            _bust.Hit -= OnHit;
            _bust.Fallen -= OnFallen;
            _bust.WasReset -= OnReset;
        }

        private void Start()
        {
            _director = MatchDirector.Current;
            if (_director == null) return;
            _director.Ended += OnEnded;
            _director.Restarted += OnReset;
        }

        private void OnDestroy()
        {
            if (_director == null) return;
            _director.Ended -= OnEnded;
            _director.Restarted -= OnReset;
        }

        private void OnHit(BustHitResult result, Vector3 point)
        {
            _lastHitAt = Time.time;
            if (result == BustHitResult.SafetyNetTriggered) React(Reaction.Incredulous, netReactionSec);
            else if (result != BustHitResult.Fallen)
            {
                React(Reaction.Grimace, grimaceSec);
                SfxPlayer.PlayAt(Sfx.BustGrunt, head.position, 0.8f);
            }
        }

        private void OnFallen() => SfxPlayer.PlayAt(Sfx.BustScream, head.position);

        private void OnReset()
        {
            _won = false;
            _reaction = Reaction.None;
        }

        private void OnEnded(Team winner)
        {
            _won = winner == _bust.Team;
            if (_won) SfxPlayer.PlayAt(Sfx.BustSnicker, head.position);
        }

        private void React(Reaction reaction, float seconds)
        {
            _reaction = reaction;
            _reactionUntil = Time.time + seconds;
            _laughed = false;
        }

        private void Update()
        {
            BustMood mood = BustMoodRules.FromAngle(_balance.bust, _bust.Angle, _bust.HasFallen);
            if (mood != _mood) ChangeMood(mood);
            Speak();
            if (Time.time >= _nextLook)
            {
                _nextLook = Time.time + 0.25f;
                LookAround();
            }

            if (_reaction != Reaction.None && Time.time >= _reactionUntil) _reaction = Reaction.None;
            _shown = Expression.Blend(_shown, Current(), 1f - Mathf.Exp(-Time.deltaTime * blendSpeed));
            Expression face = _shown;
            face.Lid = Mathf.Max(face.Lid, Blink());
            Show(face);
            AimEyes();
            ShowSweat();
            bool cracked = MatchDirector.PhaseNow == MatchPhase.SuddenDeath;
            if (cracks != null && cracks.activeSelf != cracked) cracks.SetActive(cracked);
        }

        // How closed the lids are by a blink now, 0 to 1.
        private float Blink()
        {
            if (_mood == BustMood.Fallen) return 0f;
            float k = (Time.time - _nextBlink) / blinkSec;
            if (k < 0f) return 0f;
            if (k >= 1f) _nextBlink = Time.time + Random.Range(blinkEverySec.x, blinkEverySec.y) * (_mood == BustMood.Haughty ? 1f : 0.5f);
            return Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * 1.6f);
        }

        private void ChangeMood(BustMood mood)
        {
            // Straightened by a teammate (or slowly on his own): what a relief.
            if (mood < _mood && mood != BustMood.Fallen && _mood != BustMood.Fallen && Time.time > _lastHitAt + 1f)
            {
                React(Reaction.Relief, reliefSec);
                SfxPlayer.PlayAt(Sfx.BustSigh, head.position, 0.8f);
                _nextComplaint = Time.time + complainEverySec;
            }
            else if (mood > _mood) _nextComplaint = Time.time + 0.35f; // after the "bonk"
            _mood = mood;
        }

        private void Speak()
        {
            float now = Time.time;
            if (_reaction == Reaction.Incredulous && !_laughed && now > _reactionUntil - netReactionSec * 0.6f)
            {
                _laughed = true; // speechless first, then the nervous laugh
                SfxPlayer.PlayAt(Sfx.BustLaugh, head.position);
            }
            if (now < _nextComplaint || _mood == BustMood.Haughty || _mood == BustMood.Fallen || _won) return;
            _nextComplaint = now + complainEverySec * Random.Range(0.8f, 1.3f);
            switch (_mood)
            {
                case BustMood.Worried: SfxPlayer.PlayAt(Sfx.BustMumble, head.position, 0.6f); break;
                case BustMood.Panicked: SfxPlayer.PlayAt(Sfx.BustMoan, head.position, 0.8f); break;
                case BustMood.Terrified:
                    SfxPlayer.PlayAt(Sfx.BustAlarm, head.position);
                    // The alarm warns his defenders, wherever they are.
                    PlayerMotor local = LocalPlayer.Root != null ? LocalPlayer.Root.GetComponent<PlayerMotor>() : null;
                    if (local != null && local.Team == _bust.Team) SfxPlayer.Play2D(Sfx.BustAlarm, 0.45f);
                    break;
            }
        }

        // Nearest opponent, and whether a glass bell covers him: a few times per second is enough.
        private void LookAround()
        {
            _watched = null;
            float best = float.MaxValue;
            var players = PlayerMotor.All;
            for (int i = 0; i < players.Count; i++)
            {
                if (players[i].Team == _bust.Team) continue;
                float d = (players[i].transform.position - head.position).sqrMagnitude;
                if (d < best) { best = d; _watched = players[i]; }
            }
            if (_mood == BustMood.Haughty && best < noticeDistanceM * noticeDistanceM && Time.time >= _nextNotice)
            {
                _nextNotice = Time.time + noticeEverySec;
                SfxPlayer.PlayAt(Sfx.BustHmpf, head.position, 0.8f);
            }

            bool alone = best > aloneDistanceM * aloneDistanceM;
            _bird = alone ? Bird.NearestFlying(head.position, birdDistanceM) : null;
            if (Time.time >= _nextYawn)
            {
                _nextYawn = Time.time + Random.Range(yawnEverySec.x, yawnEverySec.y);
                if (alone && _mood == BustMood.Haughty && _reaction == Reaction.None && !_won && Time.time > _lastHitAt + 10f)
                {
                    React(Reaction.Yawn, yawnSec);
                    SfxPlayer.PlayAt(Sfx.BustYawn, head.position, 0.6f);
                }
            }

            _underBell = false;
            var all = Structure.Active;
            for (int i = 0; i < all.Count; i++)
                if (all[i].Kind == StructureKind.GlassBell
                    && (all[i].transform.position - _bust.PedestalBase).magnitude <= _balance.building.bustPieceAttachM) _underBell = true;
        }

        private static Expression ForMood(BustMood mood)
        {
            switch (mood)
            {
                case BustMood.Haughty: return new Expression(-14f, 0f, 0.45f, 0.55f, 0.07f, 7f, 0f);
                case BustMood.Worried: return new Expression(18f, 0.1f, 0.1f, 0.4f, 0.09f, -4f, 0f);
                case BustMood.Panicked: return new Expression(28f, 0.14f, 0f, 0.6f, 0.17f, 0f, 0.4f);
                case BustMood.Terrified: return new Expression(34f, 0.2f, 0f, 0.62f, 0.42f, 0f, 1f);
                default: return new Expression(36f, 0.22f, 0f, 0.6f, 0.5f, 0f, 0f);
            }
        }

        private Expression Current()
        {
            if (_mood == BustMood.Fallen) return ForMood(_mood);
            if (_won) return new Expression(-20f, 0.02f, 0.5f, 0.85f, 0.14f, 12f, 0f); // the winner sneers
            switch (_reaction)
            {
                case Reaction.Grimace: return new Expression(-30f, -0.06f, 0.8f, 0.85f, 0.15f, 0f, 1.6f);
                case Reaction.Incredulous:
                    return _laughed ? new Expression(22f, 0.12f, 0.35f, 0.85f, 0.26f, 0f, 1f) : new Expression(0f, 0.24f, 0f, 0.28f, 0.2f, 0f, 0f);
                case Reaction.Yawn: return new Expression(10f, 0.2f, 0.9f, 0.42f, 0.52f, 0f, 0f);
                case Reaction.Relief: return new Expression(12f, 0.06f, 0.95f, 0.5f, 0.13f, 0f, 0f);
            }
            return ForMood(_mood);
        }

        private void Show(in Expression e)
        {
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                brows[i].localRotation = Quaternion.Euler(0f, 0f, -side * e.BrowTilt);
                brows[i].localPosition = _browPos[i] + Vector3.up * e.BrowLift;
                lids[i].localScale = new Vector3(1f, Mathf.Max(0.02f, e.Lid * 0.4f), 1f);
            }
            mouth.localScale = new Vector3(e.MouthWidth, e.MouthHeight, 1f);
            mouth.localRotation = Quaternion.Euler(0f, 0f, e.MouthTilt);
            chin.localPosition = _chinPos + Vector3.down * Mathf.Max(0f, e.MouthHeight - 0.2f);

            // Nose flattened against the glass.
            nose.localScale = Vector3.MoveTowards(nose.localScale, _underBell ? new Vector3(1.6f, 1.25f, 0.35f) : Vector3.one, Time.deltaTime * 4f);

            float t = Time.time * 38f;
            Quaternion shake = Quaternion.Euler(Mathf.Sin(t) * e.Shake, Mathf.Sin(t * 1.31f) * e.Shake, Mathf.Sin(t * 0.83f) * e.Shake);
            head.localRotation = _headRest * shake;
            head.localPosition = _headPos;
        }

        private void AimEyes()
        {
            Quaternion aim = Quaternion.identity;
            if (_mood == BustMood.Fallen || _reaction == Reaction.Grimace) aim = Quaternion.Euler(-10f, 0f, 0f);
            else if (_bird != null || _watched != null)
            {
                Vector3 to = head.InverseTransformPoint(_bird != null ? _bird.position : _watched.transform.position + Vector3.up * 1.4f);
                float maxPitch = _bird != null ? birdEyePitchDeg : maxEyePitchDeg;
                float yaw = Mathf.Clamp(Mathf.Atan2(to.x, Mathf.Max(0.1f, to.z)) * Mathf.Rad2Deg, -maxEyeYawDeg, maxEyeYawDeg);
                float flat = new Vector2(to.x, to.z).magnitude;
                float pitch = Mathf.Clamp(-Mathf.Atan2(to.y, flat) * Mathf.Rad2Deg, -maxPitch, maxPitch);
                aim = Quaternion.Euler(pitch, yaw, 0f);
            }
            for (int i = 0; i < eyes.Length; i++)
                eyes[i].localRotation = Quaternion.Slerp(eyes[i].localRotation, aim, 1f - Mathf.Exp(-Time.deltaTime * 10f));
        }

        // Drops run down his face from 20 degrees on, and all the time in sudden death.
        private void ShowSweat()
        {
            bool sweats = _mood == BustMood.Panicked || _mood == BustMood.Terrified
                || (MatchDirector.PhaseNow == MatchPhase.SuddenDeath && _mood != BustMood.Fallen);
            for (int i = 0; i < sweat.Length; i++)
            {
                if (sweat[i].gameObject.activeSelf != sweats) sweat[i].gameObject.SetActive(sweats);
                if (!sweats) continue;
                float k = Mathf.Repeat(Time.time * 0.7f + i * 0.37f, 1f);
                sweat[i].localPosition = _sweatPos[i] + Vector3.down * (k * k * 0.8f);
                sweat[i].localScale = Vector3.one * Mathf.Clamp01(Mathf.Min(k, 1f - k) * 6f);
            }
        }
    }
}

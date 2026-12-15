using BustWars.Core.Match;
using BustWars.Game.Match;
using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.UI
{
    /// <summary>
    /// M6: a short tip above the hotbar while waiting in the lobby and during the preparation (GDD section 13),
    /// changed every few seconds. Not in training (no preparation there) nor once the fighting starts.
    /// </summary>
    public sealed class TipView : MonoBehaviour
    {
        [SerializeField] private float fadeSec = 0.3f;

        private Text _text;
        private CanvasGroup _group;
        private float _nextAt;
        private float _alpha;

        private void Start()
        {
            Canvas canvas = UiFactory.CreateCanvas(transform, "TipCanvas", 16);
            _group = canvas.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.alpha = 0f;
            Image back = UiFactory.Image(canvas.transform, "TipBack", new Vector2(0.5f, 0f), new Vector2(0f, 195f), new Vector2(1240f, 46f),
                new Color(0f, 0f, 0f, 0.45f));
            _text = UiFactory.Text(back.transform, "Tip", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200f, 46f), 22);
            _text.horizontalOverflow = HorizontalWrapMode.Wrap;
            _text.resizeTextForBestFit = true; // long French tips shrink a little instead of overflowing
            _text.resizeTextMinSize = 16;
            _text.resizeTextMaxSize = 22;
        }

        private void Update()
        {
            MatchDirector director = MatchDirector.Current;
            bool show = director != null
                && (director.InLobby || (!director.IsTrainingMode && MatchDirector.PhaseNow == MatchPhase.Preparation));
            if (show && Time.unscaledTime >= _nextAt)
            {
                _text.text = TipFeed.Next();
                _nextAt = Time.unscaledTime + TipFeed.EverySec;
                _alpha = 0f; // each new tip fades in
            }
            if (!show) _nextAt = 0f; // the next time tips show, a fresh one comes at once
            float target = show && _text.text.Length > 0 ? 1f : 0f;
            _alpha = Mathf.MoveTowards(_alpha, target, Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeSec));
            _group.alpha = _alpha;
        }
    }
}

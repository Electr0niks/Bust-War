using BustWars.Game.Audio;
using BustWars.Game.Network;
using BustWars.Game.Player;
using FishNet.Managing;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace BustWars.Game.UI
{
    /// <summary>
    /// Escape during a game (docs/UI.md, "Pause"): Resume, Settings, Leave the game. The game goes on behind
    /// (it is online); the local player only stands still. Leaving stops the connection, which brings the
    /// main menu back. The shop and the settings panel use Escape first.
    /// </summary>
    [NoAutoStaticsCleanup] // Exists is reset by ResetStatics below.
    public sealed class PauseView : MonoBehaviour
    {
        [SerializeField] private NetworkManager network;

        private GameObject _root;
        private PlayerInputReader _input;

        /// <summary>A scene with a pause menu: Escape no longer just frees the mouse.</summary>
        public static bool Exists { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Exists = false;

        public bool IsOpen => _root != null && _root.activeSelf;

        private void Awake()
        {
            Exists = true;
            Build();
            _root.SetActive(false);
        }

        private void OnDestroy() => Exists = false;

        private void Update()
        {
            _input = LocalPlayer.Root != null ? LocalPlayer.Root.GetComponent<PlayerInputReader>() : null;
            if (_input == null)
            {
                if (IsOpen) SetOpen(false); // the game ended (disconnection): the main menu takes over
                return;
            }
            if (IsOpen) KeepCursorFree(); // even behind the settings: the lobby locks the mouse when the match starts
            if (SettingsView.IsOpen) return;
            if (_input.MenuOpen) return; // the shop closes itself with Escape
            if (Time.frameCount == SettingsView.EscapeHandledFrame) return;
            if (_input.ConsumeCancel()) SetOpen(!IsOpen);
        }

        private void SetOpen(bool open)
        {
            _root.SetActive(open);
            if (_input != null) _input.Paused = open;
            SfxPlayer.Play2D(open ? Sfx.ShopOpen : Sfx.ShopClose, 0.5f);
            if (open) KeepCursorFree();
            else if (_input != null && !_input.Locked && !_input.MenuOpen) PlayerLook.LockCursor(true);
        }

        private void Leave()
        {
            SetOpen(false);
            if (network == null) return;
            if (network.ClientManager.Started) network.ClientManager.StopConnection();
            if (network.ServerManager.Started) network.ServerManager.StopConnection(true);
        }

        private static void KeepCursorFree()
        {
            if (Cursor.lockState == CursorLockMode.None && Cursor.visible) return;
            PlayerLook.LockCursor(false);
        }

        private void Build()
        {
            Canvas canvas = UiFactory.CreateCanvas(transform, "PauseCanvas", 50);
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            _root = canvas.gameObject;
            var center = new Vector2(0.5f, 0.5f);
            Image backdrop = UiFactory.Image(canvas.transform, "Backdrop", center, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.45f));
            backdrop.rectTransform.anchorMin = Vector2.zero;
            backdrop.rectTransform.anchorMax = Vector2.one;
            backdrop.raycastTarget = true;
            Image panel = UiFactory.Image(canvas.transform, "Panel", center, Vector2.zero, new Vector2(460f, 340f), new Color(0f, 0f, 0f, 0.75f));

            Text title = UiFactory.Text(panel.transform, "Title", center, new Vector2(0f, 120f), new Vector2(420f, 50f), 34);
            title.text = Localizer.Get("pause.title");
            Button resume = UiFactory.Button(panel.transform, "Resume", center, new Vector2(0f, 45f), new Vector2(320f, 50f),
                Localizer.Get("pause.resume"));
            resume.onClick.AddListener(() => SetOpen(false));
            Button settings = UiFactory.Button(panel.transform, "Settings", center, new Vector2(0f, -20f), new Vector2(320f, 50f),
                Localizer.Get("menu.settings"));
            settings.onClick.AddListener(() => { if (SettingsView.Instance != null) SettingsView.Instance.Open(); });
            Button leave = UiFactory.Button(panel.transform, "Leave", center, new Vector2(0f, -85f), new Vector2(320f, 50f),
                Localizer.Get("pause.leaveMatch"));
            leave.onClick.AddListener(Leave);
        }
    }
}
